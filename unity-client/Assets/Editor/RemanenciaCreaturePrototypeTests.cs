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
    public class RemanenciaCreaturePrototypeTests
    {
        private static readonly string[] ExpectedMeshNames =
        {
            "Remanencia_BaseCreature_Body",
            "Remanencia_BaseCreature_Claws",
            "Remanencia_BaseCreature_Eyes",
            "Remanencia_BaseCreature_LowerJaw",
            "Remanencia_BaseCreature_UpperOral",
            "Remanencia_BaseCreature_UpperTeeth",
            "Remanencia_BaseCreature_LowerOral",
            "Remanencia_BaseCreature_LowerTeeth",
            "Remanencia_BaseCreature_Tongue",
        };

        private static Dictionary<string, string> BuildExpectedDeformBoneParents()
        {
            var map = new Dictionary<string, string>
            {
                { "Root", null },
                { "Pelvis", "Root" },
                { "Spine_01", "Pelvis" },
                { "Spine_02", "Spine_01" },
                { "Spine_03", "Spine_02" },
                { "Neck_01", "Spine_03" },
                { "Neck_02", "Neck_01" },
                { "Head", "Neck_02" },
                { "Jaw", "Head" },
                { "Tongue_01", "Jaw" },
                { "Tongue_02", "Tongue_01" },
                { "Eye_L", "Head" },
                { "Eye_R", "Head" },
            };

            for (int ti = 1; ti <= 11; ti++)
            {
                map[$"Tail_{ti:D2}"] = ti == 1 ? "Pelvis" : $"Tail_{ti - 1:D2}";
            }

            foreach (string side in new[] { "L", "R" })
            {
                map[$"Scapula_{side}"] = "Spine_03";
                map[$"UpperArm_{side}"] = $"Scapula_{side}";
                map[$"Forearm_{side}"] = $"UpperArm_{side}";
                map[$"Wrist_{side}"] = $"Forearm_{side}";
                map[$"ForePalm_{side}"] = $"Wrist_{side}";

                map[$"Hip_{side}"] = "Pelvis";
                map[$"Thigh_{side}"] = $"Hip_{side}";
                map[$"Shin_{side}"] = $"Thigh_{side}";
                map[$"Hock_{side}"] = $"Shin_{side}";
                map[$"HindFoot_{side}"] = $"Hock_{side}";

                for (int d = 1; d <= 5; d++)
                {
                    map[$"ForeDigit{d:D2}_Prox_{side}"] = $"ForePalm_{side}";
                    map[$"ForeDigit{d:D2}_Mid_{side}"] = $"ForeDigit{d:D2}_Prox_{side}";
                    map[$"ForeDigit{d:D2}_Dist_{side}"] = $"ForeDigit{d:D2}_Mid_{side}";

                    map[$"HindDigit{d:D2}_Prox_{side}"] = $"HindFoot_{side}";
                    map[$"HindDigit{d:D2}_Mid_{side}"] = $"HindDigit{d:D2}_Prox_{side}";
                    map[$"HindDigit{d:D2}_Dist_{side}"] = $"HindDigit{d:D2}_Mid_{side}";
                }
            }

            return map;
        }

        [Test]
        public void NativeBlendSource_ExportedFbx_TexturesAndMaterials_AllExistAndLoad()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string blendPath = Path.Combine(projectRoot, "art-source", "remanencia", "fauna", "Remanencia_BaseCreature_Prototype.blend");
            Assert.IsTrue(File.Exists(blendPath), $"Native editable .blend missing at '{blendPath}'.");
            Assert.Greater(new FileInfo(blendPath).Length, 100_000, "Native .blend file appears unexpectedly empty.");

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.FbxAssetPath);
            Assert.IsNotNull(fbx, "Exported FBX missing.");

            var fbxImporter = AssetImporter.GetAtPath(RemanenciaCreatureModelLabBuilder.FbxAssetPath) as ModelImporter;
            Assert.IsNotNull(fbxImporter, "FBX ModelImporter missing.");
            Assert.AreEqual(ModelImporterAnimationType.Generic, fbxImporter.animationType, "Creature FBX must use Unity Generic rig, NOT Humanoid or None.");
            Assert.AreEqual(ModelImporterAvatarSetup.CreateFromThisModel, fbxImporter.avatarSetup);
            Assert.IsFalse(fbxImporter.importAnimation, "07.45A must NOT import final animation clips.");
            Assert.AreEqual(ModelImporterSkinWeights.Standard, fbxImporter.skinWeights, "Expected 4-bone skinning compatibility.");
            Assert.IsFalse(fbxImporter.optimizeGameObjects, "Rig bone transforms must remain exposed for procedural & validation articulation.");

            foreach (UnityEngine.Object subAsset in AssetDatabase.LoadAllAssetsAtPath(RemanenciaCreatureModelLabBuilder.FbxAssetPath))
            {
                if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    Assert.Fail($"07.45A FBX must contain zero exported AnimationClips, found '{clip.name}'.");
                }
            }

            foreach (Transform t in fbx.GetComponentsInChildren<Transform>(true))
            {
                Assert.IsFalse(t.name.StartsWith("CTRL_", StringComparison.OrdinalIgnoreCase), $"Blender-only control '{t.name}' leaked into FBX.");
                Assert.IsFalse(t.name.StartsWith("MCH_", StringComparison.OrdinalIgnoreCase), $"Blender-only helper '{t.name}' leaked into FBX.");
            }

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.SkinAlbedoPath), "Skin Albedo texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.SkinNormalPath), "Skin Normal texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.SkinMaskPath), "Skin Mask texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.JawAlbedoPath), "LowerJaw Albedo texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.JawNormalPath), "LowerJaw Normal texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.JawMaskPath), "LowerJaw Mask texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.EyeAlbedoPath), "Eye Albedo texture missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(RemanenciaCreatureModelLabBuilder.EyeEmissionPath), "Eye Emission texture missing.");

            foreach (string normalPath in new[] { RemanenciaCreatureModelLabBuilder.SkinNormalPath, RemanenciaCreatureModelLabBuilder.JawNormalPath })
            {
                var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                Assert.IsNotNull(normalImporter);
                Assert.AreEqual(TextureImporterType.NormalMap, normalImporter.textureType, $"'{normalPath}' must be imported as NormalMap.");
            }

            foreach (string maskPath in new[] { RemanenciaCreatureModelLabBuilder.SkinMaskPath, RemanenciaCreatureModelLabBuilder.JawMaskPath })
            {
                var maskImporter = AssetImporter.GetAtPath(maskPath) as TextureImporter;
                Assert.IsNotNull(maskImporter);
                Assert.IsFalse(maskImporter.sRGBTexture, $"'{maskPath}' MetallicSmoothness mask must be linear.");
            }

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.SkinMatPath), "Skin URP material missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.JawSkinMatPath), "LowerJaw Skin URP material missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.ClawsMatPath), "Claws URP material missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.EyesMatPath), "Eyes URP material missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.OralMatPath), "Oral cavity URP material missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.TongueMatPath), "Tongue URP material missing.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(RemanenciaCreatureModelLabBuilder.TeethMatPath), "Teeth URP material missing.");
        }

        [Test]
        public void RiggedPrefab_HasValidGenericDeformSkeleton_UniqueNames_AndCompleteHierarchy()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(prefab, $"Prefab missing at '{RemanenciaCreatureModelLabBuilder.PrefabAssetPath}'.");

            Dictionary<string, string> expectedParents = BuildExpectedDeformBoneParents();
            Assert.AreEqual(104, expectedParents.Count);

            Transform rigRoot = FindChildRecursive(prefab.transform, "Root");
            Assert.IsNotNull(rigRoot, "Root deform bone missing in creature prefab.");

            Transform[] boneTransforms = rigRoot.GetComponentsInChildren<Transform>(true);
            var seenNames = new HashSet<string>();
            var byName = new Dictionary<string, Transform>();

            foreach (Transform bt in boneTransforms)
            {
                Assert.IsTrue(seenNames.Add(bt.name), $"Duplicate deform bone name detected: '{bt.name}'.");
                Assert.IsFalse(bt.name.StartsWith("CTRL_", StringComparison.OrdinalIgnoreCase), $"Control bone '{bt.name}' must NOT be exported to Unity.");
                Assert.IsFalse(bt.name.StartsWith("MCH_", StringComparison.OrdinalIgnoreCase), $"Helper bone '{bt.name}' must NOT be exported to Unity.");
                byName[bt.name] = bt;
            }

            Assert.AreEqual(expectedParents.Count, boneTransforms.Length,
                $"Expected exact {expectedParents.Count} deform bones under Root, found {boneTransforms.Length}.");

            foreach (var kv in expectedParents)
            {
                Assert.IsTrue(byName.TryGetValue(kv.Key, out Transform boneTr), $"Missing expected deform bone '{kv.Key}'.");
                if (kv.Value != null)
                {
                    Assert.IsNotNull(boneTr.parent, $"Bone '{kv.Key}' has null parent.");
                    Assert.AreEqual(kv.Value, boneTr.parent.name, $"Bone '{kv.Key}' parent mismatch.");
                }
            }
        }

        [Test]
        public void RiggedPrefab_SkinnedMeshes_Weights_Claws_Jaw_AndBounds_AreValid()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemanenciaCreatureModelLabBuilder.PrefabAssetPath);
            Assert.IsNotNull(prefab, $"Prefab missing at '{RemanenciaCreatureModelLabBuilder.PrefabAssetPath}'.");

            // Scope exclusions: NO Animator, NO physics/AI/locomotion scripts in 07.45A
            Assert.AreEqual(0, prefab.GetComponentsInChildren<Animator>(true).Length, "07.45A rigged prefab must NOT yet attach an Animator.");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<Rigidbody>(true).Length, "07.45A rigged prefab must NOT attach Rigidbody.");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<NavMeshAgent>(true).Length, "07.45A rigged prefab must NOT attach NavMeshAgent.");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<MonoBehaviour>(true).Length, "07.45A rigged prefab must NOT attach gameplay MonoBehaviours.");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<MeshFilter>(true).Length, "All creature meshes should use SkinnedMeshRenderer.");

            SkinnedMeshRenderer[] renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(ExpectedMeshNames.Length, renderers.Length, "Expected 9 SkinnedMeshRenderers.");

            var byName = new Dictionary<string, SkinnedMeshRenderer>();
            int totalVerts = 0;
            int totalTris = 0;
            var clawDistalBonesSeen = new HashSet<string>();

            foreach (SkinnedMeshRenderer smr in renderers)
            {
                byName[smr.gameObject.name] = smr;
                Mesh m = smr.sharedMesh;
                Assert.IsNotNull(m, $"SharedMesh missing on '{smr.gameObject.name}'.");
                Assert.IsNotNull(smr.rootBone, $"rootBone missing on '{smr.gameObject.name}'.");
                Assert.IsNotNull(smr.sharedMaterial, $"Assigned URP material missing on '{smr.gameObject.name}'.");
                Assert.Greater(smr.bones.Length, 0, $"Empty bones array on '{smr.gameObject.name}'.");
                for (int bi = 0; bi < smr.bones.Length; bi++)
                {
                    Assert.IsNotNull(smr.bones[bi], $"Null bone entry at index {bi} on '{smr.gameObject.name}'.");
                }

                Assert.Greater(m.vertexCount, 20, $"Unexpectedly low vertex count on '{smr.gameObject.name}'.");
                Assert.AreEqual(m.vertexCount, m.normals.Length, $"Normals missing on '{smr.gameObject.name}'.");
                Assert.AreEqual(m.vertexCount, m.tangents.Length, $"Tangents missing on '{smr.gameObject.name}' (indicates n-gon or invalid MikkTSpace export).");
                Assert.AreEqual(m.vertexCount, m.uv.Length, $"UVs missing on '{smr.gameObject.name}'.");
                Assert.Greater(m.bounds.size.sqrMagnitude, 1e-8f, $"Invalid zero bounds on '{smr.gameObject.name}'.");

                foreach (Vector3 v in m.vertices)
                {
                    Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                                   float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z),
                        $"Non-finite vertex in '{smr.gameObject.name}'.");
                }

                // Verify skin weights per vertex
                var bonesPerVertex = m.GetBonesPerVertex();
                var allWeights = m.GetAllBoneWeights();
                Assert.AreEqual(m.vertexCount, bonesPerVertex.Length, $"BonesPerVertex count mismatch on '{smr.gameObject.name}'.");

                var weightedBoneSet = new HashSet<string>();
                int weightOffset = 0;
                for (int vi = 0; vi < m.vertexCount; vi++)
                {
                    int infCount = bonesPerVertex[vi];
                    Assert.Greater(infCount, 0, $"Zero-weight vertex {vi} found on '{smr.gameObject.name}'.");
                    Assert.LessOrEqual(infCount, 4, $"Vertex {vi} on '{smr.gameObject.name}' exceeds 4 influences ({infCount}).");

                    float sumW = 0f;
                    for (int k = 0; k < infCount; k++)
                    {
                        BoneWeight1 bw = allWeights[weightOffset + k];
                        Assert.GreaterOrEqual(bw.boneIndex, 0);
                        Assert.Less(bw.boneIndex, smr.bones.Length);
                        string bname = smr.bones[bw.boneIndex].name;
                        if (bw.weight > 1e-4f) weightedBoneSet.Add(bname);
                        sumW += bw.weight;

                        if (smr.gameObject.name == "Remanencia_BaseCreature_Claws")
                        {
                            Assert.IsTrue(bname.Contains("Digit") && bname.Contains("_Dist_"),
                                $"Claw vertex {vi} bound to unexpected bone '{bname}'.");
                            Assert.GreaterOrEqual(bw.weight, 0.999f, $"Claw vertex {vi} must follow distal digit bone rigidly (w={bw.weight}).");
                            clawDistalBonesSeen.Add(bname);
                        }
                        else if (smr.gameObject.name is "Remanencia_BaseCreature_LowerJaw" or "Remanencia_BaseCreature_LowerOral" or "Remanencia_BaseCreature_LowerTeeth")
                        {
                            Assert.AreEqual("Jaw", bname, $"'{smr.gameObject.name}' vertex {vi} must bind strictly to Jaw.");
                            Assert.GreaterOrEqual(bw.weight, 0.999f);
                        }
                        else if (smr.gameObject.name is "Remanencia_BaseCreature_UpperOral" or "Remanencia_BaseCreature_UpperTeeth")
                        {
                            Assert.AreEqual("Head", bname, $"'{smr.gameObject.name}' vertex {vi} must bind strictly to Head.");
                            Assert.GreaterOrEqual(bw.weight, 0.999f);
                        }
                        else if (smr.gameObject.name == "Remanencia_BaseCreature_Tongue")
                        {
                            Assert.IsTrue(bname == "Tongue_01" || bname == "Tongue_02", $"Tongue vertex {vi} bound to '{bname}'.");
                        }
                        else if (smr.gameObject.name == "Remanencia_BaseCreature_Eyes")
                        {
                            Assert.IsTrue(bname == "Eye_L" || bname == "Eye_R", $"Eyes vertex {vi} bound to '{bname}'.");
                        }
                    }
                    weightOffset += infCount;
                    Assert.AreEqual(1.0f, sumW, 1e-3f, $"Unnormalized skin weights on '{smr.gameObject.name}' vertex {vi} (sum={sumW}).");
                }

                if (smr.gameObject.name == "Remanencia_BaseCreature_Body")
                {
                    Assert.Greater(weightedBoneSet.Count, 85, "Body mesh must deform across spine, neck, head, tail, limbs, and digits.");
                }
                else if (smr.gameObject.name == "Remanencia_BaseCreature_Eyes")
                {
                    Assert.IsTrue(weightedBoneSet.Contains("Eye_L") && weightedBoneSet.Contains("Eye_R"), "Eyes must bind to both Eye_L and Eye_R.");
                }

                totalVerts += m.vertexCount;
                totalTris += m.triangles.Length / 3;
            }

            foreach (string expectedName in ExpectedMeshNames)
            {
                Assert.IsTrue(byName.ContainsKey(expectedName), $"Expected creature SkinnedMeshRenderer '{expectedName}' is missing.");
            }
            Assert.AreEqual(20, clawDistalBonesSeen.Count, "Claws must bind individually to all 20 distal digit bones (10 fore + 10 hind).");

            Assert.Greater(totalVerts, 10_000, "Rigged prototype must retain high-resolution organic topology.");
            Assert.Greater(totalTris, 15_000);

            // Instantiate briefly to validate neutral bounds, expanded culling localBounds, jaw TMJ articulation, and digit-claw binding
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                Bounds combined = RemanenciaCreatureModelLabBuilder.ComputeCombinedBounds(instance);
                Assert.GreaterOrEqual(combined.size.z, 1.50f, "Total length (body + tail) is shorter than expected.");
                Assert.LessOrEqual(combined.size.z, 1.95f, "Total length (body + tail) exceeds expected range.");
                Assert.GreaterOrEqual(combined.size.y, 0.24f, "Stance height is lower than expected.");
                Assert.LessOrEqual(combined.size.y, 0.42f, "Stance height exceeds expected range.");
                Assert.GreaterOrEqual(combined.size.x, 0.16f, "Lateral width is narrower than expected.");
                Assert.LessOrEqual(combined.size.x, 0.36f, "Lateral width exceeds expected range.");

                SkinnedMeshRenderer bodySmr = FindChildRecursive(instance.transform, "Remanencia_BaseCreature_Body").GetComponent<SkinnedMeshRenderer>();
                SkinnedMeshRenderer clawsSmr = FindChildRecursive(instance.transform, "Remanencia_BaseCreature_Claws").GetComponent<SkinnedMeshRenderer>();
                SkinnedMeshRenderer lowerJawSmr = FindChildRecursive(instance.transform, "Remanencia_BaseCreature_LowerJaw").GetComponent<SkinnedMeshRenderer>();
                SkinnedMeshRenderer lowerTeethSmr = FindChildRecursive(instance.transform, "Remanencia_BaseCreature_LowerTeeth").GetComponent<SkinnedMeshRenderer>();
                SkinnedMeshRenderer upperTeethSmr = FindChildRecursive(instance.transform, "Remanencia_BaseCreature_UpperTeeth").GetComponent<SkinnedMeshRenderer>();

                Assert.Greater(bodySmr.localBounds.size.magnitude, 2.2f, "Body localBounds must cover full tail & deformation envelope without culling.");
                Assert.Greater(clawsSmr.localBounds.size.magnitude, 2.2f, "Claws localBounds must cover full limb/climb deformation envelope without culling.");

                Transform jawBone = FindChildRecursive(instance.transform, "Jaw");
                Transform headBone = FindChildRecursive(instance.transform, "Head");
                Transform digitBone = FindChildRecursive(instance.transform, "ForeDigit03_Dist_L");
                Assert.IsNotNull(jawBone);
                Assert.IsNotNull(headBone);
                Assert.IsNotNull(digitBone);
                Assert.IsTrue(jawBone.IsChildOf(headBone), "Jaw must be a child of Head.");
                Assert.AreEqual(0.244f, Mathf.Abs(jawBone.position.z), 0.01f, "Jaw hinge must sit at posterior TMJ (~0.244 m from origin).");
                Assert.AreEqual(0.203f, jawBone.position.y, 0.01f, "Jaw hinge Y elevation mismatch.");

                float BakedCenterY(SkinnedMeshRenderer s)
                {
                    Mesh tmp = new Mesh();
                    try
                    {
                        s.BakeMesh(tmp);
                        Vector3[] vs = tmp.vertices;
                        float sum = 0f;
                        foreach (Vector3 v in vs) sum += s.transform.TransformPoint(v).y;
                        return sum / vs.Length;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(tmp); }
                }

                float BakedMinY(SkinnedMeshRenderer s)
                {
                    Mesh tmp = new Mesh();
                    try
                    {
                        s.BakeMesh(tmp);
                        float minY = float.MaxValue;
                        foreach (Vector3 v in tmp.vertices) minY = Mathf.Min(minY, s.transform.TransformPoint(v).y);
                        return minY;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(tmp); }
                }

                float closedChinY = BakedMinY(lowerJawSmr);
                float closedLowerTeethY = BakedCenterY(lowerTeethSmr);
                float closedUpperTeethY = BakedCenterY(upperTeethSmr);

                Quaternion origJaw = jawBone.localRotation;
                jawBone.localRotation = origJaw; jawBone.Rotate(instance.transform.right, 34f, Space.World);
                float teethPosY = BakedCenterY(lowerTeethSmr);
                jawBone.localRotation = origJaw; jawBone.Rotate(instance.transform.right, -34f, Space.World);
                float teethNegY = BakedCenterY(lowerTeethSmr);
                float openDeg = teethPosY < teethNegY ? 34f : -34f;
                jawBone.localRotation = origJaw; jawBone.Rotate(instance.transform.right, openDeg, Space.World);

                float openChinY = BakedMinY(lowerJawSmr);
                float openLowerTeethY = BakedCenterY(lowerTeethSmr);
                float openUpperTeethY = BakedCenterY(upperTeethSmr);

                Assert.Less(openChinY, closedChinY - 0.025f, "Rotating Jaw bone must swing chin visibly downward.");
                Assert.Less(openLowerTeethY, closedLowerTeethY - 0.020f, "Rotating Jaw bone must carry LowerTeeth downward cleanly.");
                Assert.AreEqual(closedUpperTeethY, openUpperTeethY, 1e-4f, "UpperTeeth must stay anchored to Head when Jaw opens.");
                jawBone.localRotation = origJaw;

                // Test distal digit articulation displaces claws cleanly without detaching Head
                Vector3 ClawsChecksum()
                {
                    Mesh tmp = new Mesh();
                    try
                    {
                        clawsSmr.BakeMesh(tmp);
                        Vector3 acc = Vector3.zero;
                        foreach (Vector3 v in tmp.vertices) acc += clawsSmr.transform.TransformPoint(v);
                        return acc / tmp.vertexCount;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(tmp); }
                }
                Vector3 clawsBefore = ClawsChecksum();
                Quaternion origDigit = digitBone.localRotation;
                digitBone.Rotate(instance.transform.right, -40f, Space.World);
                Vector3 clawsAfter = ClawsChecksum();
                Assert.Greater(Vector3.Distance(clawsBefore, clawsAfter), 0.0001f, "Rotating ForeDigit03_Dist_L must move its claw.");
                Assert.AreEqual(closedUpperTeethY, BakedCenterY(upperTeethSmr), 1e-4f);
                digitBone.localRotation = origDigit;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void IsolatedModelLabScene_IsValid_ContainsPrototype_AndIsExcludedFromBuildSettings()
        {
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                Assert.IsFalse(
                    string.Equals(buildScene.path, RemanenciaCreatureModelLabBuilder.LabScenePath, StringComparison.OrdinalIgnoreCase),
                    "Dev scene RemanenciaCreatureModelLab.unity must NEVER be added to EditorBuildSettings.scenes.");
            }

            Scene scene = EditorSceneManager.OpenScene(RemanenciaCreatureModelLabBuilder.LabScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "Failed to open RemanenciaCreatureModelLab.unity.");

            GameObject instance = GameObject.Find("Remanencia_BaseCreature_Prototype");
            Assert.IsNotNull(instance, "Remanencia_BaseCreature_Prototype instance missing in Model Lab scene.");
            Assert.IsNotNull(GameObject.Find("ModelLab_MetricFloor"), "Metric studio floor missing.");
            Assert.IsNotNull(GameObject.Find("ModelLab_StudioLights"), "Studio lights missing.");
            Assert.AreEqual(3, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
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
    }
}
