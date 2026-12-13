using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Procedural mesh, texture, and material generator for Implementation 07.43A (Revision):
    ///   - Organic, asymmetrical, gnawed/clawed horizontal breaches through concrete walls
    ///     (M-P1, F-P1, F-P2, F-P3) with visible spalled wall thickness and matching MeshColliders.
    ///   - Organic asymmetrical slab breaches (lower ceiling &amp; upper floor) and rough
    ///     excavated inter-slab shaft + full 3.60 m Linen-to-Room-201 clawed climbing geometry for F-R1.
    /// </summary>
    public static class RemanenciaFaunaBreachMeshGenerator
    {
        public const string MeshDirAssetPath = "Assets/Meshes/Remanencia/Fauna";
        public const string FracturedConcreteMatPath = "Assets/Settings/Remanencia_FaunaFracturedConcrete.mat";
        public const string FracturedConcreteAlbedoPath = "Assets/Textures/Environment/T_Remanencia_FracturedConcrete_Albedo.png";
        public const string FracturedConcreteNormalPath = "Assets/Textures/Environment/T_Remanencia_FracturedConcrete_Normal.png";

        public static Material GetOrCreateFracturedConcreteMaterial()
        {
            Texture2D albedo = EnsureFracturedConcreteAlbedo();
            Texture2D normal = EnsureFracturedConcreteNormal();

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(FracturedConcreteMatPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                EnsureParentDir(FracturedConcreteMatPath);
                AssetDatabase.CreateAsset(mat, FracturedConcreteMatPath);
            }

            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static Texture2D EnsureFracturedConcreteAlbedo()
        {
            const int size = 512;
            string fullPath = ToFullPath(FracturedConcreteAlbedoPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color baseConcrete = new Color(0.38f, 0.36f, 0.34f);
            Color darkAggregate = new Color(0.21f, 0.20f, 0.19f);
            Color paleAggregate = new Color(0.54f, 0.52f, 0.49f);
            Color clawScuff = new Color(0.15f, 0.14f, 0.13f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float coarse = Mathf.PerlinNoise(nx * 9.5f + 1.3f, ny * 9.5f + 2.7f);
                    float pebble = Mathf.PerlinNoise(nx * 29.0f + 5.1f, ny * 29.0f + 8.4f);
                    float fine = (Hash01(x, y, 71) - 0.5f) * 0.09f;

                    Color c = Color.Lerp(darkAggregate, baseConcrete, Mathf.Clamp01(coarse * 1.15f));
                    if (pebble > 0.66f)
                    {
                        float specT = (pebble - 0.66f) / 0.34f;
                        c = Color.Lerp(c, paleAggregate, specT * 0.65f);
                    }

                    // Diagonal claw / tooth gouge striations
                    float streakA = Mathf.Sin((nx * 24f + ny * 6f) * Mathf.PI + Mathf.PerlinNoise(nx * 8f, ny * 8f) * 2.2f);
                    float streakMask = Mathf.PerlinNoise(nx * 4.5f + 11f, ny * 4.5f + 3f);
                    if (streakA > 0.84f && streakMask > 0.45f)
                    {
                        c = Color.Lerp(c, clawScuff, 0.45f * streakMask);
                    }

                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + fine),
                        Mathf.Clamp01(c.g + fine),
                        Mathf.Clamp01(c.b + fine)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(FracturedConcreteAlbedoPath) is TextureImporter imp)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(FracturedConcreteAlbedoPath);
        }

        private static Texture2D EnsureFracturedConcreteNormal()
        {
            const int size = 512;
            string fullPath = ToFullPath(FracturedConcreteNormalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float chip = Mathf.PerlinNoise(nx * 14f + 3f, ny * 14f + 7f) * 0.55f;
                    float grit = Mathf.PerlinNoise(nx * 38f + 1f, ny * 38f + 4f) * 0.35f;
                    float gouge = Mathf.Clamp01(Mathf.Sin((nx * 24f + ny * 6f) * Mathf.PI) - 0.72f) * -1.4f;
                    float grain = (Hash01(x, y, 93) - 0.5f) * 0.20f;
                    heights[y * size + x] = chip + grit + gouge + grain;
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = heights[y * size + xp] - heights[y * size + xm];
                    float dy = heights[yp * size + x] - heights[ym * size + x];
                    Vector3 n = new Vector3(-dx * 0.85f, -dy * 0.85f, 1.0f).normalized;
                    tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(FracturedConcreteNormalPath) is TextureImporter imp)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(FracturedConcreteNormalPath);
        }

        public static Mesh GetOrCreateUvMatchedBoxMesh(
            string assetName,
            Vector3 boxSize,
            Vector3 boxWorldMin,
            Vector3 origWorldMin,
            Vector3 origWorldSize)
        {
            Mesh mesh = BuildUvMatchedBoxMesh(assetName, boxSize, boxWorldMin, origWorldMin, origWorldSize);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        public static Mesh GetOrCreateHorizontalWallBreachMesh(
            string assetName,
            bool wallAlongX,
            float patchWidthU,
            float patchHeightY,
            float wallThickness,
            float clearWidth,
            float clearHeight,
            int seed,
            float patchOriginU,
            float patchOriginY,
            float origMinU,
            float origLenU,
            float origMinY,
            float origLenY)
        {
            Mesh mesh = BuildHorizontalWallBreachMesh(
                assetName, wallAlongX, patchWidthU, patchHeightY, wallThickness,
                clearWidth, clearHeight, seed,
                patchOriginU, patchOriginY, origMinU, origLenU, origMinY, origLenY);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        public static Mesh GetOrCreateSlabBreachMesh(
            string assetName,
            float patchSizeX,
            float patchSizeZ,
            float slabThicknessY,
            float clearRadius,
            int seed,
            float patchCenterX,
            float patchCenterZ,
            float origMinX,
            float origLenX,
            float origMinZ,
            float origLenZ)
        {
            Mesh mesh = BuildSlabBreachMesh(
                assetName, patchSizeX, patchSizeZ, slabThicknessY, clearRadius, seed,
                patchCenterX, patchCenterZ, origMinX, origLenX, origMinZ, origLenZ);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        public static Mesh GetOrCreateRoughShaftMesh(
            string assetName,
            float heightY,
            float innerClearRadius,
            float outerRadius,
            int seed)
        {
            Mesh mesh = BuildRoughShaftLinerMesh(assetName, heightY, innerClearRadius, outerRadius, seed);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        public static Mesh GetOrCreateClawedClimbColumnMesh(
            string assetName,
            float heightY,
            float widthZ,
            float depthX,
            int seed)
        {
            Mesh mesh = BuildClawedClimbColumnMesh(assetName, heightY, widthZ, depthX, seed);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        public static Mesh GetOrCreateOrganicFootholdMesh(
            string assetName,
            float width,
            float height,
            float depth,
            int seed)
        {
            Mesh mesh = BuildOrganicFootholdMesh(assetName, width, height, depth, seed);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        public static Mesh GetOrCreateRubbleChunkMesh(string assetName, float size, int seed)
        {
            Mesh mesh = BuildRubbleChunkMesh(assetName, size, seed);
            return PersistMeshAsset($"{MeshDirAssetPath}/{assetName}.asset", mesh);
        }

        private struct CubeFaceUvMap
        {
            public Vector3 Normal;
            public int UAxis;
            public int USign; // +1 => coord, -1 => 1 - coord
            public int VAxis;
            public int VSign;
        }

        private static CubeFaceUvMap[] s_cubeFaceMaps;

        private static CubeFaceUvMap[] GetCubeFaceUvMaps()
        {
            if (s_cubeFaceMaps != null) return s_cubeFaceMaps;

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                Mesh cube = tmp.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] cv = cube.vertices;
                Vector3[] cn = cube.normals;
                Vector2[] cuv = cube.uv;

                Vector3[] cardNormals =
                {
                    Vector3.right, Vector3.left,
                    Vector3.up, Vector3.down,
                    Vector3.forward, Vector3.back
                };

                var maps = new CubeFaceUvMap[6];
                for (int f = 0; f < 6; f++)
                {
                    Vector3 nTarget = cardNormals[f];
                    var indices = new List<int>(4);
                    for (int i = 0; i < cv.Length; i++)
                    {
                        if (Vector3.Dot(cn[i], nTarget) > 0.9f) indices.Add(i);
                    }

                    int fixedAxis = Mathf.Abs(nTarget.x) > 0.5f ? 0 : (Mathf.Abs(nTarget.y) > 0.5f ? 1 : 2);
                    int a1 = (fixedAxis + 1) % 3;
                    int a2 = (fixedAxis + 2) % 3;

                    float Du(int axis, int uvComp)
                    {
                        float sumPos = 0f, sumNeg = 0f;
                        int cntPos = 0, cntNeg = 0;
                        foreach (int idx in indices)
                        {
                            float coord = cv[idx][axis];
                            float val = cuv[idx][uvComp];
                            if (coord > 0f) { sumPos += val; cntPos++; }
                            else { sumNeg += val; cntNeg++; }
                        }
                        return (cntPos > 0 && cntNeg > 0) ? (sumPos / cntPos - sumNeg / cntNeg) : 0f;
                    }

                    float du1 = Du(a1, 0), du2 = Du(a2, 0);
                    float dv1 = Du(a1, 1), dv2 = Du(a2, 1);

                    int uAxis = Mathf.Abs(du1) >= Mathf.Abs(du2) ? a1 : a2;
                    int uSign = (uAxis == a1 ? du1 : du2) >= 0f ? 1 : -1;
                    int vAxis = Mathf.Abs(dv1) >= Mathf.Abs(dv2) ? a1 : a2;
                    int vSign = (vAxis == a1 ? dv1 : dv2) >= 0f ? 1 : -1;

                    maps[f] = new CubeFaceUvMap
                    {
                        Normal = nTarget,
                        UAxis = uAxis,
                        USign = uSign,
                        VAxis = vAxis,
                        VSign = vSign
                    };
                }

                s_cubeFaceMaps = maps;
                return s_cubeFaceMaps;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tmp);
            }
        }

        private static Vector2 EvalCubeMatchedUv(Vector3 worldPos, Vector3 faceNormal, Vector3 origWorldMin, Vector3 origWorldSize)
        {
            CubeFaceUvMap[] maps = GetCubeFaceUvMaps();
            int faceIdx = 0;
            float bestDot = -2f;
            for (int i = 0; i < maps.Length; i++)
            {
                float d = Vector3.Dot(faceNormal, maps[i].Normal);
                if (d > bestDot) { bestDot = d; faceIdx = i; }
            }

            CubeFaceUvMap m = maps[faceIdx];
            Vector3 norm = new Vector3(
                origWorldSize.x > 1e-5f ? (worldPos.x - origWorldMin.x) / origWorldSize.x : 0f,
                origWorldSize.y > 1e-5f ? (worldPos.y - origWorldMin.y) / origWorldSize.y : 0f,
                origWorldSize.z > 1e-5f ? (worldPos.z - origWorldMin.z) / origWorldSize.z : 0f);

            float cu = norm[m.UAxis];
            float cv = norm[m.VAxis];
            float u = m.USign > 0 ? cu : (1f - cu);
            float v = m.VSign > 0 ? cv : (1f - cv);
            return new Vector2(u, v);
        }

        public static Mesh BuildUvMatchedBoxMesh(
            string meshName,
            Vector3 boxSize,
            Vector3 boxWorldMin,
            Vector3 origWorldMin,
            Vector3 origWorldSize)
        {
            var verts = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            Vector3 half = boxSize * 0.5f;
            Vector3 center = boxWorldMin + half;

            void AddFace(Vector3 normal, Vector3 localA, Vector3 localB, Vector3 localC, Vector3 localD)
            {
                int start = verts.Count;
                Vector3[] corners = { localA, localB, localC, localD };
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(corners[i]);
                    uvs.Add(EvalCubeMatchedUv(center + corners[i], normal, origWorldMin, origWorldSize));
                }
                AddQuadOriented(tris, verts, start, start + 1, start + 2, start + 3, normal);
            }

            float hx = half.x, hy = half.y, hz = half.z;
            AddFace(Vector3.forward, new Vector3(-hx, -hy, hz), new Vector3(hx, -hy, hz), new Vector3(hx, hy, hz), new Vector3(-hx, hy, hz));
            AddFace(Vector3.back,    new Vector3(-hx, -hy, -hz), new Vector3(hx, -hy, -hz), new Vector3(hx, hy, -hz), new Vector3(-hx, hy, -hz));
            AddFace(Vector3.right,   new Vector3(hx, -hy, -hz), new Vector3(hx, -hy, hz), new Vector3(hx, hy, hz), new Vector3(hx, hy, -hz));
            AddFace(Vector3.left,    new Vector3(-hx, -hy, -hz), new Vector3(-hx, -hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, hy, -hz));
            AddFace(Vector3.up,      new Vector3(-hx, hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, hy, hz), new Vector3(-hx, hy, hz));
            AddFace(Vector3.down,    new Vector3(-hx, -hy, -hz), new Vector3(hx, -hy, -hz), new Vector3(hx, -hy, hz), new Vector3(-hx, -hy, hz));

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a two-submesh horizontal wall breach patch centered horizontally at U=0 and bottom Y=0:
        ///   Submesh 0 = surrounding wall concrete face (outer rectangle -> jagged spall boundary),
        ///               UV-matched directly to the intact original wall so panel patterns stay seamless.
        ///   Submesh 1 = chipped spall bevel + rough multi-ring excavated concrete tunnel lining.
        /// Both faces and bore match Unity's MeshCollider cleanly.
        /// </summary>
        public static Mesh BuildHorizontalWallBreachMesh(
            string meshName,
            bool wallAlongX,
            float patchWidthU,
            float patchHeightY,
            float wallThickness,
            float clearWidth,
            float clearHeight,
            int seed,
            float patchOriginU,
            float patchOriginY,
            float origMinU,
            float origLenU,
            float origMinY,
            float origLenY)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var trisWall = new List<int>();
            var trisFracture = new List<int>();

            float halfPatchU = patchWidthU * 0.5f;
            float halfT = wallThickness * 0.5f;
            float clearHalfW = clearWidth * 0.5f;

            // 36 points around an asymmetrical arch anchored at y=0.
            // Indices 0..27 sweep the upper jagged arch from right floor (angle 0) to left floor (angle PI);
            // indices 28..35 return across the uneven floor sill from left back to right.
            const int archCount = 28;
            const int sillCount = 8;
            const int n = archCount + sillCount;

            var innerContour = new Vector2[n];
            var frontSpallContour = new Vector2[n];
            var backSpallContour = new Vector2[n];
            var outerRectPoints = new Vector2[n];

            // Asymmetrical skew offsets unique per seed so no two breaches share an oval silhouette
            float crownSkewU = Mathf.Sin(seed * 1.73f) * clearHalfW * 0.14f;
            float cheekSkewL = 0.015f + 0.025f * Hash01(seed, 1, 3);
            float cheekSkewR = 0.015f + 0.025f * Hash01(seed, 2, 5);

            for (int i = 0; i < archCount; i++)
            {
                float frac = (float)i / (archCount - 1);
                float ang = frac * Mathf.PI; // 0 = right (+U), PI = left (-U)
                float cosA = Mathf.Cos(ang);
                float sinA = Mathf.Sin(ang);

                // Smooth base arch staying outside creature clearance oval, plus localized asymmetrical jag
                float harmonic =
                    0.018f * Mathf.Sin(ang * 3f + seed * 0.9f) +
                    0.014f * Mathf.Cos(ang * 5f + seed * 1.7f) +
                    0.009f * Mathf.Sin(ang * 9f + seed * 2.3f);
                float chip = (Hash01(i, seed, 17) - 0.35f) * 0.022f * Mathf.Clamp01(sinA * 1.6f + 0.2f);
                float extra = Mathf.Max(0f, harmonic + chip); // Only pushes slightly outward -> guarantees clear creature bore

                float sideBias = cosA > 0f ? cheekSkewR : cheekSkewL;
                float safeSinA = Mathf.Max(0f, sinA);
                float u = cosA * (clearHalfW + sideBias + extra * 0.75f) + crownSkewU * Mathf.Pow(safeSinA, 1.5f);
                float y = safeSinA * (clearHeight + 0.014f + extra * 0.90f);
                if (i == 0 || i == archCount - 1) y = 0.000f;

                u = Mathf.Clamp(u, -halfPatchU + 0.11f, halfPatchU - 0.11f);
                y = Mathf.Clamp(y, 0.000f, patchHeightY - 0.11f);

                innerContour[i] = new Vector2(u, y);
                if (i == 0)
                {
                    outerRectPoints[i] = new Vector2(halfPatchU, 0.000f);
                }
                else if (i == archCount - 1)
                {
                    outerRectPoints[i] = new Vector2(-halfPatchU, 0.000f);
                }
                else
                {
                    outerRectPoints[i] = ProjectRayToRectBoundary(new Vector2(0f, 0.001f), innerContour[i], halfPatchU, patchHeightY);
                }
            }

            // Return across floor sill (keep center 60% nearly flush with floor for smooth traversal,
            // nibble irregular small chips near the left/right corners)
            float leftSillU = innerContour[archCount - 1].x;
            float rightSillU = innerContour[0].x;
            for (int j = 0; j < sillCount; j++)
            {
                int idx = archCount + j;
                float tSill = (float)(j + 1) / (sillCount + 1);
                float u = Mathf.Lerp(leftSillU, rightSillU, tSill);
                float edgeFactor = Mathf.Clamp01((Mathf.Abs(tSill - 0.5f) - 0.25f) * 3.5f);
                float y = edgeFactor * (0.006f + 0.014f * Hash01(j, seed, 29));
                innerContour[idx] = new Vector2(u, y);
                outerRectPoints[idx] = new Vector2(u, 0.000f);
            }

            // Spall ring (ragged chipped concrete border between wall plaster/concrete and hole edge)
            Vector2 archCenter = new Vector2(crownSkewU * 0.5f, clearHeight * 0.38f);
            for (int i = 0; i < n; i++)
            {
                bool isBottom = i >= archCount || i == 0 || i == archCount - 1;
                Vector2 dirOut = (innerContour[i] - archCenter);
                if (dirOut.sqrMagnitude < 1e-6f) dirOut = Vector2.up;
                dirOut.Normalize();

                if (isBottom)
                {
                    // Along the floor, keep spall flush at y=0 (slightly wider horizontally at corners only)
                    float sideS = i == 0 ? 1f : (i == archCount - 1 ? -1f : 0f);
                    frontSpallContour[i] = new Vector2(
                        Mathf.Clamp(innerContour[i].x + sideS * (0.038f + 0.032f * Hash01(i, seed, 41)), -halfPatchU + 0.04f, halfPatchU - 0.04f),
                        0.000f);
                    backSpallContour[i] = new Vector2(
                        Mathf.Clamp(innerContour[i].x + sideS * (0.038f + 0.032f * Hash01(i, seed, 53)), -halfPatchU + 0.04f, halfPatchU - 0.04f),
                        0.000f);
                }
                else
                {
                    float spallF = 0.036f + 0.052f * Hash01(i, seed, 41);
                    float spallB = 0.036f + 0.052f * Hash01(i, seed, 53);
                    frontSpallContour[i] = ClampToRectMargin(innerContour[i] + dirOut * spallF, halfPatchU - 0.04f, patchHeightY - 0.04f);
                    backSpallContour[i] = ClampToRectMargin(innerContour[i] + dirOut * spallB, halfPatchU - 0.04f, patchHeightY - 0.04f);
                }
            }

            // Helper converting (u, y, depthW) -> local Vector3 based on wall orientation.
            // If wallAlongX: local X = u, local Y = y, local Z = depthW (+Z face = north, -Z face = south)
            // If !wallAlongX (wall along Z): local Z = u, local Y = y, local X = depthW (+X face = east, -X face = west)
            Vector3 ToVec(float u, float y, float w)
            {
                return wallAlongX ? new Vector3(u, y, w) : new Vector3(w, y, u);
            }

            Vector3 frontOutNormal = wallAlongX ? Vector3.forward : Vector3.right;
            Vector3 backOutNormal = -frontOutNormal;

            // Embed bottom arch anchor slightly below Y=0 (-0.005 m) so floor threshold stays seated cleanly
            // without any hairline gap on ground or upper slabs.
            Vector2 ToOrigWallUv(float u, float y, Vector3 faceNormal)
            {
                Vector3 wp = wallAlongX
                    ? new Vector3(patchOriginU + u, patchOriginY + y, faceNormal.z * 0.5f)
                    : new Vector3(faceNormal.x * 0.5f, patchOriginY + y, patchOriginU + u);
                Vector3 origMin = wallAlongX
                    ? new Vector3(origMinU, origMinY, -0.5f)
                    : new Vector3(-0.5f, origMinY, origMinU);
                Vector3 origSize = wallAlongX
                    ? new Vector3(origLenU, origLenY, 1f)
                    : new Vector3(1f, origLenY, origLenU);
                return EvalCubeMatchedUv(wp, faceNormal, origMin, origSize);
            }

            // --- A. Submesh 0: Front & Back Outer Wall Concrete Faces (outerRect -> spallContour across arch 0..archCount-1) ---
            int frontOuterStart = verts.Count;
            for (int i = 0; i < archCount; i++)
            {
                verts.Add(ToVec(outerRectPoints[i].x, outerRectPoints[i].y, halfT));
                uvs.Add(ToOrigWallUv(outerRectPoints[i].x, outerRectPoints[i].y, frontOutNormal));
            }
            int frontSpallStart = verts.Count;
            for (int i = 0; i < archCount; i++)
            {
                verts.Add(ToVec(frontSpallContour[i].x, frontSpallContour[i].y, halfT));
                uvs.Add(ToOrigWallUv(frontSpallContour[i].x, frontSpallContour[i].y, frontOutNormal));
            }
            int backOuterStart = verts.Count;
            for (int i = 0; i < archCount; i++)
            {
                verts.Add(ToVec(outerRectPoints[i].x, outerRectPoints[i].y, -halfT));
                uvs.Add(ToOrigWallUv(outerRectPoints[i].x, outerRectPoints[i].y, backOutNormal));
            }
            int backSpallStart = verts.Count;
            for (int i = 0; i < archCount; i++)
            {
                verts.Add(ToVec(backSpallContour[i].x, backSpallContour[i].y, -halfT));
                uvs.Add(ToOrigWallUv(backSpallContour[i].x, backSpallContour[i].y, backOutNormal));
            }

            for (int i = 0; i < archCount - 1; i++)
            {
                int next = i + 1;
                Vector2 o0 = outerRectPoints[i];
                Vector2 o1 = outerRectPoints[next];

                // Insert exact rectangle upper corners when transitioning from right edge -> top edge, or top edge -> left edge
                bool crossTR = o0.x >= halfPatchU - 1e-4f && o0.y < patchHeightY - 1e-4f && o1.y >= patchHeightY - 1e-4f && o1.x < halfPatchU - 1e-4f;
                bool crossTL = o0.y >= patchHeightY - 1e-4f && o0.x > -halfPatchU + 1e-4f && o1.x <= -halfPatchU + 1e-4f && o1.y < patchHeightY - 1e-4f;

                if (crossTR || crossTL)
                {
                    Vector2 corner = crossTR ? new Vector2(halfPatchU, patchHeightY) : new Vector2(-halfPatchU, patchHeightY);
                    int fc = verts.Count;
                    verts.Add(ToVec(corner.x, corner.y, halfT));
                    uvs.Add(ToOrigWallUv(corner.x, corner.y, frontOutNormal));
                    int bc = verts.Count;
                    verts.Add(ToVec(corner.x, corner.y, -halfT));
                    uvs.Add(ToOrigWallUv(corner.x, corner.y, backOutNormal));

                    AddTriOriented(trisWall, verts, frontOuterStart + i, fc, frontSpallStart + i, frontOutNormal);
                    AddTriOriented(trisWall, verts, fc, frontSpallStart + next, frontSpallStart + i, frontOutNormal);
                    AddTriOriented(trisWall, verts, fc, frontOuterStart + next, frontSpallStart + next, frontOutNormal);

                    AddTriOriented(trisWall, verts, backOuterStart + i, bc, backSpallStart + i, backOutNormal);
                    AddTriOriented(trisWall, verts, bc, backSpallStart + next, backSpallStart + i, backOutNormal);
                    AddTriOriented(trisWall, verts, bc, backOuterStart + next, backSpallStart + next, backOutNormal);
                }
                else
                {
                    AddQuadOriented(trisWall, verts,
                        frontOuterStart + i, frontOuterStart + next, frontSpallStart + next, frontSpallStart + i,
                        frontOutNormal);
                    AddQuadOriented(trisWall, verts,
                        backOuterStart + i, backOuterStart + next, backSpallStart + next, backSpallStart + i,
                        backOutNormal);
                }
            }

            // --- B. Submesh 1: Beveled Fractured Spall Lip + Multi-Ring Excavated Interior Bore (open at floor sill) ---
            const int rings = 7;
            int[] ringStarts = new int[rings];
            float[] ringDepths =
            {
                halfT,
                halfT - 0.016f,
                halfT * 0.45f,
                0.0f,
                -halfT * 0.45f,
                -halfT + 0.016f,
                -halfT
            };

            for (int r = 0; r < rings; r++)
            {
                ringStarts[r] = verts.Count;
                float w = ringDepths[r];
                float uvV = (float)r / (rings - 1);

                for (int i = 0; i < archCount; i++)
                {
                    Vector2 p2d;
                    if (r == 0) p2d = frontSpallContour[i];
                    else if (r == rings - 1) p2d = backSpallContour[i];
                    else
                    {
                        Vector2 dirOut = (innerContour[i] - archCenter);
                        if (dirOut.sqrMagnitude < 1e-6f) dirOut = Vector2.up;
                        dirOut.Normalize();

                        float rough = (i == 0 || i == archCount - 1)
                            ? 0f
                            : (0.004f + 0.018f * Hash01(i * 13 + r * 7, seed, 61));
                        p2d = innerContour[i] + dirOut * rough;
                        if (i == 0 || i == archCount - 1) p2d.y = -0.006f;
                    }

                    verts.Add(ToVec(p2d.x, p2d.y, w));
                    uvs.Add(new Vector2(((float)i / archCount) * 4.0f, uvV * 0.9f));
                }
            }

            // Connect rings around the jagged arch only (leaving floor threshold completely flat & unobstructed)
            for (int r = 0; r < rings - 1; r++)
            {
                for (int i = 0; i < archCount - 1; i++)
                {
                    int next = i + 1;
                    Vector3 pA = verts[ringStarts[r] + i];
                    Vector3 pB = verts[ringStarts[r] + next];
                    Vector3 mid = 0.5f * (pA + pB);
                    Vector3 core = ToVec(archCenter.x, archCenter.y, ringDepths[r]);
                    Vector3 inwardNormal = (core - mid);
                    if (r == 0) inwardNormal = (inwardNormal * 0.5f + frontOutNormal * 0.5f);
                    else if (r == rings - 2) inwardNormal = (inwardNormal * 0.5f + backOutNormal * 0.5f);
                    if (inwardNormal.sqrMagnitude < 1e-6f) inwardNormal = Vector3.up;

                    AddQuadOriented(trisFracture, verts,
                        ringStarts[r] + i, ringStarts[r] + next, ringStarts[r + 1] + next, ringStarts[r + 1] + i,
                        inwardNormal.normalized);
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.subMeshCount = 2;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(trisWall, 0);
            mesh.SetTriangles(trisFracture, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a two-submesh organic slab breach patch (for F-R1 lower ceiling &amp; upper floor)
        /// spanning [-patchSizeX/2..+patchSizeX/2] x [-patchSizeZ/2..+patchSizeZ/2] in XZ, Y in [-halfT..+halfT].
        ///   Submesh 0 = top &amp; bottom slab faces
        ///   Submesh 1 = chipped spall bevels + rough multi-ring vertical hole wall.
        /// </summary>
        public static Mesh BuildSlabBreachMesh(
            string meshName,
            float patchSizeX,
            float patchSizeZ,
            float slabThicknessY,
            float clearRadius,
            int seed,
            float patchCenterX,
            float patchCenterZ,
            float origMinX,
            float origLenX,
            float origMinZ,
            float origLenZ)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var trisSlab = new List<int>();
            var trisFracture = new List<int>();

            float halfX = patchSizeX * 0.5f;
            float halfZ = patchSizeZ * 0.5f;
            float halfY = slabThicknessY * 0.5f;

            const int n = 36;
            var innerContour = new Vector2[n];
            var topSpall = new Vector2[n];
            var botSpall = new Vector2[n];
            var outerRect = new Vector2[n];

            for (int i = 0; i < n; i++)
            {
                float ang = ((float)i / n) * Mathf.PI * 2f;
                float harmonic =
                    0.014f * Mathf.Sin(ang * 2f + seed * 0.7f) +
                    0.011f * Mathf.Cos(ang * 3f + seed * 1.4f) +
                    0.007f * Mathf.Sin(ang * 7f + seed * 2.1f);
                float chip = Hash01(i, seed, 83) * 0.016f;
                // Keep radius in [clearRadius * 0.96, min(clearRadius + 0.036, 0.258)]:
                // wide clear sightline & female bore (~0.44-0.50m) while strictly blocking 0.56m/0.64m player CC
                float r = Mathf.Clamp(clearRadius + harmonic + chip * 0.6f, clearRadius * 0.96f, Mathf.Min(clearRadius + 0.036f, 0.258f));

                innerContour[i] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
                outerRect[i] = ProjectRayToCenteredRect(innerContour[i], halfX, halfZ);

                Vector2 dir = innerContour[i].normalized;
                topSpall[i] = ClampCenteredRect(innerContour[i] + dir * (0.030f + 0.036f * Hash01(i, seed, 101)), halfX - 0.03f, halfZ - 0.03f);
                botSpall[i] = ClampCenteredRect(innerContour[i] + dir * (0.030f + 0.036f * Hash01(i, seed, 109)), halfX - 0.03f, halfZ - 0.03f);
            }

            Vector2 ToOrigSlabUv(float x, float z, Vector3 faceNormal)
            {
                Vector3 wp = new Vector3(patchCenterX + x, faceNormal.y * 0.5f, patchCenterZ + z);
                Vector3 origMin = new Vector3(origMinX, -0.5f, origMinZ);
                Vector3 origSize = new Vector3(origLenX, 1f, origLenZ);
                return EvalCubeMatchedUv(wp, faceNormal, origMin, origSize);
            }

            // Submesh 0: Top & bottom slab faces
            int topOuterStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(outerRect[i].x, halfY, outerRect[i].y));
                uvs.Add(ToOrigSlabUv(outerRect[i].x, outerRect[i].y, Vector3.up));
            }
            int topSpallStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(topSpall[i].x, halfY, topSpall[i].y));
                uvs.Add(ToOrigSlabUv(topSpall[i].x, topSpall[i].y, Vector3.up));
            }
            int botOuterStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(outerRect[i].x, -halfY, outerRect[i].y));
                uvs.Add(ToOrigSlabUv(outerRect[i].x, outerRect[i].y, Vector3.down));
            }
            int botSpallStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(botSpall[i].x, -halfY, botSpall[i].y));
                uvs.Add(ToOrigSlabUv(botSpall[i].x, botSpall[i].y, Vector3.down));
            }

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector2 o0 = outerRect[i];
                Vector2 o1 = outerRect[next];

                bool diffXEdge = Mathf.Abs(Mathf.Abs(o0.x) - halfX) < 1e-4f && Mathf.Abs(Mathf.Abs(o1.x) - halfX) > 1e-4f && Mathf.Abs(Mathf.Abs(o1.y) - halfZ) < 1e-4f;
                bool diffZEdge = Mathf.Abs(Mathf.Abs(o0.y) - halfZ) < 1e-4f && Mathf.Abs(Mathf.Abs(o1.y) - halfZ) > 1e-4f && Mathf.Abs(Mathf.Abs(o1.x) - halfX) < 1e-4f;

                if (diffXEdge || diffZEdge)
                {
                    Vector2 corner = new Vector2(
                        Mathf.Abs(Mathf.Abs(o0.x) - halfX) < 1e-4f ? o0.x : o1.x,
                        Mathf.Abs(Mathf.Abs(o0.y) - halfZ) < 1e-4f ? o0.y : o1.y);

                    int tc = verts.Count;
                    verts.Add(new Vector3(corner.x, halfY, corner.y));
                    uvs.Add(ToOrigSlabUv(corner.x, corner.y, Vector3.up));
                    int bc = verts.Count;
                    verts.Add(new Vector3(corner.x, -halfY, corner.y));
                    uvs.Add(ToOrigSlabUv(corner.x, corner.y, Vector3.down));

                    AddTriOriented(trisSlab, verts, topOuterStart + i, tc, topSpallStart + i, Vector3.up);
                    AddTriOriented(trisSlab, verts, tc, topSpallStart + next, topSpallStart + i, Vector3.up);
                    AddTriOriented(trisSlab, verts, tc, topOuterStart + next, topSpallStart + next, Vector3.up);

                    AddTriOriented(trisSlab, verts, botOuterStart + i, bc, botSpallStart + i, Vector3.down);
                    AddTriOriented(trisSlab, verts, bc, botSpallStart + next, botSpallStart + i, Vector3.down);
                    AddTriOriented(trisSlab, verts, bc, botOuterStart + next, botSpallStart + next, Vector3.down);
                }
                else
                {
                    AddQuadOriented(trisSlab, verts,
                        topOuterStart + i, topOuterStart + next, topSpallStart + next, topSpallStart + i,
                        Vector3.up);
                    AddQuadOriented(trisSlab, verts,
                        botOuterStart + i, botOuterStart + next, botSpallStart + next, botSpallStart + i,
                        Vector3.down);
                }
            }

            // Submesh 1: Rough vertical concrete breach bore (5 rings from +halfY down to -halfY)
            const int rings = 5;
            int[] ringStarts = new int[rings];
            float[] ringY = { halfY, halfY - 0.015f, 0f, -halfY + 0.015f, -halfY };

            for (int r = 0; r < rings; r++)
            {
                ringStarts[r] = verts.Count;
                float uvV = (float)r / (rings - 1);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p2;
                    if (r == 0) p2 = topSpall[i];
                    else if (r == rings - 1) p2 = botSpall[i];
                    else
                    {
                        Vector2 dir = innerContour[i].normalized;
                        p2 = innerContour[i] + dir * (0.014f * Hash01(i * 11 + r * 5, seed, 127));
                    }
                    verts.Add(new Vector3(p2.x, ringY[r], p2.y));
                    if (r == 0 || r == rings - 1)
                    {
                        uvs.Add(new Vector2(p2.x * 2.4f + 0.5f, p2.y * 2.4f + 0.5f));
                    }
                    else
                    {
                        uvs.Add(new Vector2(((float)i / n) * 3f, uvV * 0.85f));
                    }
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    Vector3 mid = 0.5f * (verts[ringStarts[r] + i] + verts[ringStarts[r] + next]);
                    Vector3 center = new Vector3(0f, ringY[r], 0f);
                    Vector3 inward = (center - mid);
                    if (r == 0) inward = inward * 0.5f + Vector3.up * 0.5f;
                    else if (r == rings - 2) inward = inward * 0.5f + Vector3.down * 0.5f;
                    AddQuadOriented(trisFracture, verts,
                        ringStarts[r] + i, ringStarts[r] + next, ringStarts[r + 1] + next, ringStarts[r + 1] + i,
                        inward.normalized);
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.subMeshCount = 2;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(trisSlab, 0);
            mesh.SetTriangles(trisFracture, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a thick rough tubular concrete shaft liner spanning Y in [0, heightY]
        /// with both inner excavated bore and outer structural wall so non-convex MeshCollider
        /// encloses the creature shaft between slabs without thin zero-thickness edges.
        /// </summary>
        public static Mesh BuildRoughShaftLinerMesh(
            string meshName,
            float heightY,
            float innerClearRadius,
            float outerRadius,
            int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const int segs = 28;
            const int ringsY = 8;

            int[,] innerIdx = new int[ringsY + 1, segs];
            int[,] outerIdx = new int[ringsY + 1, segs];

            for (int r = 0; r <= ringsY; r++)
            {
                float v = (float)r / ringsY;
                float y = v * heightY;
                for (int s = 0; s < segs; s++)
                {
                    float ang = ((float)s / segs) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(ang);
                    float sin = Mathf.Sin(ang);

                    float inRough = innerClearRadius +
                                    0.016f * Mathf.Sin(ang * 3f + v * 4f + seed) +
                                    0.014f * Hash01(s * 7 + r * 3, seed, 149);
                    inRough = Mathf.Clamp(inRough, innerClearRadius, outerRadius - 0.045f);

                    float outRough = outerRadius + 0.012f * (Hash01(s * 5 + r * 11, seed, 163) - 0.5f);

                    innerIdx[r, s] = verts.Count;
                    verts.Add(new Vector3(cos * inRough, y, sin * inRough));
                    uvs.Add(new Vector2(((float)s / segs) * 2.5f, v * 1.5f));

                    outerIdx[r, s] = verts.Count;
                    verts.Add(new Vector3(cos * outRough, y, sin * outRough));
                    uvs.Add(new Vector2(((float)s / segs) * 2.5f, v * 1.5f));
                }
            }

            for (int r = 0; r < ringsY; r++)
            {
                float yMid = ((r + 0.5f) / ringsY) * heightY;
                Vector3 center = new Vector3(0f, yMid, 0f);
                for (int s = 0; s < segs; s++)
                {
                    int ns = (s + 1) % segs;
                    Vector3 inMid = 0.5f * (verts[innerIdx[r, s]] + verts[innerIdx[r, ns]]);
                    AddQuadOriented(tris, verts,
                        innerIdx[r, s], innerIdx[r, ns], innerIdx[r + 1, ns], innerIdx[r + 1, s],
                        (center - inMid).normalized);

                    Vector3 outMid = 0.5f * (verts[outerIdx[r, s]] + verts[outerIdx[r, ns]]);
                    AddQuadOriented(tris, verts,
                        outerIdx[r, s], outerIdx[r, ns], outerIdx[r + 1, ns], outerIdx[r + 1, s],
                        (outMid - center).normalized);
                }
            }

            // Intentionally omit flat top/bottom caps: liner tucks 8 mm inside adjacent concrete slabs
            // so it encloses the plenum without creating coplanar Z-fighting surfaces at Y=-46.40 or -47.148.
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds an organic clawed concrete vertical climbing column / crevice strip anchored against
        /// the Linen Room West wall (back face x = 0 flat against wall, +X front face rough &amp; pocketed).
        /// </summary>
        public static Mesh BuildClawedClimbColumnMesh(
            string meshName,
            float heightY,
            float widthZ,
            float depthX,
            int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const int segsY = 20;
            const int segsZ = 8;
            int[,] frontIdx = new int[segsY + 1, segsZ + 1];
            int[,] backIdx = new int[segsY + 1, segsZ + 1];

            for (int iy = 0; iy <= segsY; iy++)
            {
                float vy = (float)iy / segsY;
                float y = vy * heightY;
                // Subtle organic width taper along height so column never reads as a rigid ruler strip
                float taper = 0.88f + 0.14f * Mathf.Sin(vy * Mathf.PI * 3.5f + seed * 0.4f)
                                    + 0.08f * (Hash01(iy, seed, 199) - 0.5f);
                float localWidthZ = widthZ * Mathf.Clamp(taper, 0.78f, 1.06f);
                for (int iz = 0; iz <= segsZ; iz++)
                {
                    float vz = (float)iz / segsZ;
                    float z = (vz - 0.5f) * localWidthZ;

                    float edgeFade = Mathf.Sin(vz * Mathf.PI);
                    float yWave = 0.025f * Mathf.Sin(vy * Mathf.PI * 5f + vz * 3f + seed);
                    float gouge = (Hash01(iy * 13 + iz, seed, 211) - 0.5f) * 0.036f;
                    // Side wall thickness stays positive (min 0.024 m, max ~depthX)
                    float xFront = Mathf.Max(0.024f, depthX * (0.45f + 0.55f * edgeFade) + yWave + gouge * edgeFade);

                    frontIdx[iy, iz] = verts.Count;
                    verts.Add(new Vector3(xFront, y, z));
                    uvs.Add(new Vector2(vz * 1.4f, vy * 3.5f));

                    backIdx[iy, iz] = verts.Count;
                    verts.Add(new Vector3(0.0f, y, z));
                    uvs.Add(new Vector2(vz * 1.4f, vy * 3.5f));
                }
            }

            // Front (+X) and Back (-X) faces
            for (int iy = 0; iy < segsY; iy++)
            {
                for (int iz = 0; iz < segsZ; iz++)
                {
                    AddQuadOriented(tris, verts,
                        frontIdx[iy, iz], frontIdx[iy, iz + 1], frontIdx[iy + 1, iz + 1], frontIdx[iy + 1, iz],
                        Vector3.right);
                    AddQuadOriented(tris, verts,
                        backIdx[iy, iz], backIdx[iy, iz + 1], backIdx[iy + 1, iz + 1], backIdx[iy + 1, iz],
                        Vector3.left);
                }
            }
            // Side edges (-Z and +Z)
            for (int iy = 0; iy < segsY; iy++)
            {
                AddQuadOriented(tris, verts,
                    backIdx[iy, 0], frontIdx[iy, 0], frontIdx[iy + 1, 0], backIdx[iy + 1, 0], Vector3.back);
                AddQuadOriented(tris, verts,
                    backIdx[iy, segsZ], frontIdx[iy, segsZ], frontIdx[iy + 1, segsZ], backIdx[iy + 1, segsZ], Vector3.forward);
            }
            // Bottom (Y=0) & Top (Y=heightY) caps
            for (int iz = 0; iz < segsZ; iz++)
            {
                AddQuadOriented(tris, verts,
                    backIdx[0, iz], backIdx[0, iz + 1], frontIdx[0, iz + 1], frontIdx[0, iz], Vector3.down);
                AddQuadOriented(tris, verts,
                    backIdx[segsY, iz], backIdx[segsY, iz + 1], frontIdx[segsY, iz + 1], frontIdx[segsY, iz], Vector3.up);
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds an irregular rocky concrete foothold / climbing projection (closed deformed icosa-grid box)
        /// suitable for convex MeshCollider climbing steps.
        /// </summary>
        public static Mesh BuildOrganicFootholdMesh(
            string meshName,
            float width,
            float height,
            float depth,
            int seed)
        {
            return BuildDeformedRockMesh(meshName, new Vector3(width * 0.5f, height * 0.5f, depth * 0.5f), 0.28f, flattenTopForGrip: true, seed: seed);
        }

        public static Mesh BuildRubbleChunkMesh(string meshName, float size, int seed)
        {
            return BuildDeformedRockMesh(meshName, new Vector3(size * 0.65f, size * 0.35f, size * 0.55f), 0.38f, flattenTopForGrip: false, seed: seed);
        }

        private static Mesh BuildDeformedRockMesh(string meshName, Vector3 halfExtents, float irregularity, bool flattenTopForGrip, int seed)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const int rings = 6;
            const int segs = 10;

            int botIdx = verts.Count;
            verts.Add(new Vector3(0f, -halfExtents.y, 0f));
            uvs.Add(new Vector2(0.5f, 0f));

            int[,] grid = new int[rings - 1, segs];
            for (int r = 1; r < rings; r++)
            {
                float v = (float)r / rings;
                float phi = (v - 0.5f) * Mathf.PI;
                float cosP = Mathf.Cos(phi);
                float sinP = Mathf.Sin(phi);
                for (int s = 0; s < segs; s++)
                {
                    float u = (float)s / segs;
                    float theta = u * Mathf.PI * 2f;
                    float jitter = 1f + (Hash01(r * 17 + s * 31, seed, 239) - 0.45f) * irregularity;
                    float x = cosP * Mathf.Cos(theta) * halfExtents.x * jitter;
                    float y = sinP * halfExtents.y * (flattenTopForGrip && sinP > 0.3f ? 0.85f : jitter);
                    float z = cosP * Mathf.Sin(theta) * halfExtents.z * jitter;

                    grid[r - 1, s] = verts.Count;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u * 1.5f, v * 1.5f));
                }
            }

            int topIdx = verts.Count;
            verts.Add(new Vector3(0f, halfExtents.y * (flattenTopForGrip ? 0.90f : 1.0f), 0f));
            uvs.Add(new Vector2(0.5f, 1f));

            for (int s = 0; s < segs; s++)
            {
                int ns = (s + 1) % segs;
                AddTriOriented(tris, verts, botIdx, grid[0, ns], grid[0, s], Vector3.down);
                AddTriOriented(tris, verts, topIdx, grid[rings - 2, s], grid[rings - 2, ns], Vector3.up);
            }

            for (int r = 0; r < rings - 2; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int ns = (s + 1) % segs;
                    Vector3 mid = 0.25f * (verts[grid[r, s]] + verts[grid[r, ns]] + verts[grid[r + 1, s]] + verts[grid[r + 1, ns]]);
                    AddQuadOriented(tris, verts,
                        grid[r, s], grid[r, ns], grid[r + 1, ns], grid[r + 1, s],
                        mid.normalized);
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh PersistMeshAsset(string assetPath, Mesh mesh)
        {
            EnsureParentDir(assetPath);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        private static void EnsureParentDir(string assetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ToFullPath(assetPath)));
        }

        private static string ToFullPath(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        }

        private static Vector2 ProjectRayToRectBoundary(Vector2 origin, Vector2 target, float halfW, float maxY)
        {
            Vector2 d = target - origin;
            if (d.sqrMagnitude < 1e-8f) return new Vector2(0f, maxY);

            float tMin = float.MaxValue;
            if (d.x > 1e-6f) tMin = Mathf.Min(tMin, (halfW - origin.x) / d.x);
            else if (d.x < -1e-6f) tMin = Mathf.Min(tMin, (-halfW - origin.x) / d.x);

            if (d.y > 1e-6f) tMin = Mathf.Min(tMin, (maxY - origin.y) / d.y);
            else if (d.y < -1e-6f) tMin = Mathf.Min(tMin, (0f - origin.y) / d.y);

            Vector2 p = origin + d * tMin;
            return new Vector2(Mathf.Clamp(p.x, -halfW, halfW), Mathf.Clamp(p.y, 0f, maxY));
        }

        private static Vector2 ClampToRectMargin(Vector2 p, float halfW, float maxY)
        {
            return new Vector2(Mathf.Clamp(p.x, -halfW, halfW), Mathf.Clamp(p.y, 0f, maxY));
        }

        private static Vector2 ProjectRayToCenteredRect(Vector2 p, float halfX, float halfZ)
        {
            float sx = Mathf.Abs(p.x) > 1e-6f ? halfX / Mathf.Abs(p.x) : float.MaxValue;
            float sz = Mathf.Abs(p.y) > 1e-6f ? halfZ / Mathf.Abs(p.y) : float.MaxValue;
            float s = Mathf.Min(sx, sz);
            return new Vector2(Mathf.Clamp(p.x * s, -halfX, halfX), Mathf.Clamp(p.y * s, -halfZ, halfZ));
        }

        private static Vector2 ClampCenteredRect(Vector2 p, float halfX, float halfZ)
        {
            return new Vector2(Mathf.Clamp(p.x, -halfX, halfX), Mathf.Clamp(p.y, -halfZ, halfZ));
        }

        private static void AddQuadOriented(List<int> tris, List<Vector3> verts, int a, int b, int c, int d, Vector3 outwardNormal)
        {
            AddTriOriented(tris, verts, a, b, c, outwardNormal);
            AddTriOriented(tris, verts, a, c, d, outwardNormal);
        }

        private static void AddTriOriented(List<int> tris, List<Vector3> verts, int a, int b, int c, Vector3 outwardNormal)
        {
            Vector3 ab = verts[b] - verts[a];
            Vector3 ac = verts[c] - verts[a];
            Vector3 cross = Vector3.Cross(ab, ac);
            if (cross.sqrMagnitude < 1e-12f) return;

            if (Vector3.Dot(cross, outwardNormal) >= 0f)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
            else
            {
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
        }

        private static float Hash01(int a, int b, int c)
        {
            int h = a * 374761393 + b * 668265263 + c * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
