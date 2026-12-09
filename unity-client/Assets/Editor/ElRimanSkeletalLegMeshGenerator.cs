using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Generates a sculpted, anatomically proportioned procedural mesh for El Riman's
    /// detached skeletal LEFT LEG (scaled to BobbleheadConfig.CreateElRimanConfig().totalHeight = 1.73 m),
    /// with organic rounded epiphyseal condyles, slim slender diaphyses with interosseous gap,
    /// compact arched tarsals, and matte weathered ivory/beige bone textures.
    /// </summary>
    public static class ElRimanSkeletalLegMeshGenerator
    {
        public const string MeshAssetPath = "Assets/Meshes/Remanencia/M_Remanencia_ElRimanSkeletalLeftLeg.asset";
        public const string AlbedoTexPath = "Assets/Textures/Environment/T_Remanencia_RiemannBone_Albedo.png";
        public const string NormalTexPath = "Assets/Textures/Environment/T_Remanencia_RiemannBone_Normal.png";

        public static Mesh GetOrCreateLegMeshAsset()
        {
            Mesh mesh = BuildCombinedLeftLegMesh();
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", MeshAssetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshAssetPath);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, MeshAssetPath);
            return mesh;
        }

        public static Texture2D EnsureBoneAlbedoTexture()
        {
            const int size = 512;
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AlbedoTexPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            // Restrained matte weathered bone (never blown-out white under flashlight)
            Color ivory = new Color(0.60f, 0.54f, 0.45f);
            Color grime = new Color(0.35f, 0.30f, 0.24f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                float endStain = Mathf.Pow(Mathf.Abs(ny - 0.5f) * 2f, 1.8f) * 0.48f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float fiber = Mathf.Sin(nx * 140f + Mathf.Sin(ny * 18f) * 2.5f) * 0.025f;
                    float grain = (Hash2(x, y) - 0.5f) * 0.055f;
                    float mottle = Mathf.Sin(nx * 17f) * Mathf.Cos(ny * 21f) * 0.06f;
                    float tStain = Mathf.Clamp01(endStain + mottle * 0.6f + 0.10f);
                    Color c = Color.Lerp(ivory, grime, tStain);
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + fiber + grain),
                        Mathf.Clamp01(c.g + fiber + grain),
                        Mathf.Clamp01(c.b + fiber + grain)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(AlbedoTexPath) is TextureImporter imp)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoTexPath);
        }

        public static Texture2D EnsureBoneNormalTexture()
        {
            const int size = 512;
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", NormalTexPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float striation = Mathf.Sin(nx * 120f + Mathf.Sin(ny * 16f) * 2f) * 0.35f;
                    float pore = (Hash2(x, y) - 0.5f) * 0.42f;
                    heights[y * size + x] = striation + pore;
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
                    Vector3 n = new Vector3(-dx * 0.55f, -dy * 0.35f, 1.0f).normalized;
                    tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(NormalTexPath) is TextureImporter imp)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(NormalTexPath);
        }

        private static float Hash2(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
        }

        private static float SmoothCap(float t, float startFade, float endFade)
        {
            float c = 1f;
            if (startFade > 0f && t < startFade)
            {
                float u = Mathf.Clamp01(t / startFade);
                c *= Mathf.Sin(u * Mathf.PI * 0.5f);
            }
            if (endFade > 0f && t > 1f - endFade)
            {
                float u = Mathf.Clamp01((1f - t) / endFade);
                c *= Mathf.Sin(u * Mathf.PI * 0.5f);
            }
            return Mathf.Max(0.06f, c);
        }

        public static Mesh BuildCombinedLeftLegMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            // Natural resting pose (scale from El Riman 1.73m -> leg ~0.88m):
            // Broken upper femur at Z=-0.41, flexed knee at Z=-0.01 (condyles articulate cleanly against tibia plateau),
            // slender tibia + parallel fibula with real interosseous gap to ankle Z=+0.39, arched left foot to Z=+0.49.
            Vector3 femurProx = new Vector3(-0.008f, 0.042f, -0.41f);
            Vector3 femurDist = new Vector3(0.000f, 0.132f, -0.006f);

            // 1. FEMUR (~0.41 m): bowed diaphysis, organic jagged oblique fracture at t=0, wide rounded condyles at t=1
            AddSculptedLoft(verts, tris, uvs, 30, 20,
                t => Vector3.Lerp(femurProx, femurDist, t) + new Vector3(0.004f * Mathf.Sin(t * Mathf.PI), 0.016f * Mathf.Sin(t * Mathf.PI), 0f),
                (t, ang) =>
                {
                    float shaft = Mathf.Lerp(0.0145f, 0.0135f, t) * (1f - 0.12f * Mathf.Sin(t * Mathf.PI));
                    float condyle = Mathf.SmoothStep(0.74f, 0.96f, t);
                    float endRound = SmoothCap(t, 0.02f, 0.03f);

                    float rx = (shaft + 0.018f * condyle) * endRound;
                    float ry = (shaft + 0.011f * condyle) * endRound;

                    float lobe = 1f + condyle * (0.20f * Mathf.Cos(2f * ang));
                    float linea = (1f - condyle) * 0.0022f * Mathf.Max(0f, -Mathf.Sin(ang));
                    return new Vector2(Mathf.Cos(ang) * rx * lobe, Mathf.Sin(ang) * (ry * lobe + linea));
                },
                obliqueFractureStart: true);

            // 2. PATELLA: sculpted rounded kneecap seated cleanly over anterior trochlea
            Vector3 patellaPos = new Vector3(0.000f, 0.156f, 0.000f);
            AddSculptedLoft(verts, tris, uvs, 10, 14,
                t => patellaPos + new Vector3(0f, -0.003f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(-0.017f, 0.016f, t)),
                (t, ang) =>
                {
                    float p = Mathf.Max(0.08f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                    float w = Mathf.Lerp(1.12f, 0.78f, t);
                    return new Vector2(Mathf.Cos(ang) * 0.019f * p * w, Mathf.Sin(ang) * 0.0095f * p);
                });

            // 3. TIBIA (~0.39 m): wide rounded tibial plateau meeting femur condyles seamlessly, slim shaft, medial malleolus
            Vector3 tibiaProx = new Vector3(0.002f, 0.130f, -0.006f);
            Vector3 tibiaDist = new Vector3(0.007f, 0.044f, 0.392f);
            AddSculptedLoft(verts, tris, uvs, 30, 20,
                t => Vector3.Lerp(tibiaProx, tibiaDist, t) + new Vector3(0.003f * Mathf.Sin(t * Mathf.PI), 0.006f * Mathf.Sin(t * Mathf.PI), 0f),
                (t, ang) =>
                {
                    float proxFlare = Mathf.SmoothStep(0.18f, 0.02f, t);
                    float distFlare = Mathf.SmoothStep(0.84f, 0.97f, t);
                    float endRound = SmoothCap(t, 0.03f, 0.03f);

                    float shaft = Mathf.Lerp(0.0125f, 0.0102f, t) * (1f - 0.10f * Mathf.Sin(t * Mathf.PI));
                    float rx = (shaft + 0.018f * proxFlare + 0.008f * distFlare) * endRound;
                    float ry = (shaft + 0.012f * proxFlare + 0.007f * distFlare) * endRound;

                    float crest = (1f - proxFlare) * (1f - distFlare) * 0.0028f * Mathf.Max(0f, Mathf.Sin(ang));
                    float medMal = distFlare * endRound * Mathf.Max(0f, Mathf.Cos(ang)) * 0.006f;
                    return new Vector2(Mathf.Cos(ang) * rx + medMal, Mathf.Sin(ang) * ry + crest);
                });

            // 4. FIBULA (lateral = -X, clear ~1.8 cm interosseous gap from tibia, slender 5mm shaft)
            Vector3 fibProx = new Vector3(-0.026f, 0.114f, 0.024f);
            Vector3 fibDist = new Vector3(-0.023f, 0.038f, 0.400f);
            AddSculptedLoft(verts, tris, uvs, 20, 12,
                t => Vector3.Lerp(fibProx, fibDist, t) + new Vector3(-0.0025f * Mathf.Sin(t * Mathf.PI), 0f, 0f),
                (t, ang) =>
                {
                    float endRound = SmoothCap(t, 0.06f, 0.06f);
                    float head = Mathf.SmoothStep(0.12f, 0.02f, t) * 0.0045f;
                    float latMal = Mathf.SmoothStep(0.86f, 0.96f, t) * 0.0055f;
                    float r = (0.0048f + head + latMal) * endRound;
                    return new Vector2(Mathf.Cos(ang) * r * 0.92f, Mathf.Sin(ang) * r * 1.12f);
                });

            // 5. ANATOMICAL LEFT FOOT (~0.23 m): Smooth Calcaneus + Talus + Compact Midfoot Tarsal Arch + 5 Metatarsals + Curved Toes
            Vector3 heelTip = new Vector3(-0.006f, 0.016f, 0.434f);
            Vector3 ankleBody = new Vector3(-0.005f, 0.044f, 0.398f);
            Vector3 midTarsus = new Vector3(-0.003f, 0.088f, 0.418f);
            Vector3 tarsalFront = new Vector3(-0.002f, 0.126f, 0.415f);
            Vector3[] tarsalPts = { heelTip, ankleBody, midTarsus, tarsalFront };

            AddSculptedLoft(verts, tris, uvs, 20, 16,
                t => EvalSpline(tarsalPts, t),
                (t, ang) =>
                {
                    float endRound = SmoothCap(t, 0.12f, 0.10f);
                    float w = Mathf.Lerp(0.021f, 0.035f, Mathf.SmoothStep(0.20f, 0.90f, t)) * endRound;
                    float h = Mathf.Lerp(0.021f, 0.015f, Mathf.SmoothStep(0.30f, 0.95f, t)) * endRound;
                    return new Vector2(Mathf.Cos(ang) * w, Mathf.Sin(ang) * h);
                });

            // 5b. Five Metatarsals + Articulated Curving Toe Phalanges (Left foot: +X Hallux, -X Pinky)
            for (int i = 0; i < 5; i++)
            {
                float lat = i / 4f;
                float rayX = Mathf.Lerp(0.023f, -0.025f, lat);
                float baseZ = Mathf.Lerp(0.410f, 0.420f, lat);
                float metaReachY = Mathf.Lerp(0.066f, 0.052f, lat);
                float metaArchZ = -0.008f + lat * 0.006f;
                float rMeta = Mathf.Lerp(0.0068f, 0.0040f, lat);

                Vector3 mBase = new Vector3(rayX * 0.92f, 0.118f, baseZ);
                Vector3 mHead = new Vector3(rayX * 1.04f, 0.118f + metaReachY, baseZ + metaArchZ);

                AddSculptedLoft(verts, tris, uvs, 10, 10,
                    t => Vector3.Lerp(mBase, mHead, t) + new Vector3(0f, 0f, -0.004f * Mathf.Sin(t * Mathf.PI)),
                    (t, ang) =>
                    {
                        float endRound = SmoothCap(t, 0.08f, 0.08f);
                        float bulge = 1f + 0.28f * Mathf.SmoothStep(0.30f, 0f, t) + 0.25f * Mathf.SmoothStep(0.75f, 0.96f, t);
                        float pinch = 1f - 0.22f * Mathf.Sin(t * Mathf.PI);
                        float r = rMeta * bulge * pinch * endRound;
                        return new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.92f);
                    });

                int phalanxCount = i == 0 ? 2 : 3;
                Vector3 curPos = mHead;
                float totalToeLen = i == 0 ? 0.044f : Mathf.Lerp(0.040f, 0.022f, (lat - 0.25f) / 0.75f);
                float segLen = totalToeLen / phalanxCount;
                float curR = rMeta * 0.85f;

                for (int p = 0; p < phalanxCount; p++)
                {
                    float curl = (p + 1) * 0.30f;
                    Vector3 pDir = new Vector3(0f, Mathf.Cos(curl), Mathf.Sin(curl) * 0.65f).normalized;
                    Vector3 nextPos = curPos + pDir * segLen;
                    float r0 = curR;
                    float r1 = curR * (p == phalanxCount - 1 ? 0.68f : 0.84f);

                    AddSculptedLoft(verts, tris, uvs, 6, 8,
                        t => Vector3.Lerp(curPos, nextPos, t),
                        (t, ang) =>
                        {
                            float endRound = SmoothCap(t, 0.12f, 0.14f);
                            float r = Mathf.Lerp(r0, r1, t) * (1f + 0.12f * Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 2f)) * endRound;
                            return new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.85f);
                        });

                    curPos = nextPos + pDir * 0.0012f;
                    curR = r1;
                }
            }

            // Natural resting lateral roll (-26 deg around Z) + flush ground contact at Y=0.002 m
            Quaternion restRoll = Quaternion.Euler(0f, 0f, -26f);
            float minY = float.MaxValue;
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = restRoll * verts[i];
                verts[i] = v;
                if (v.y < minY) minY = v.y;
            }
            for (int i = 0; i < verts.Count; i++)
            {
                verts[i] = new Vector3(verts[i].x, verts[i].y - minY + 0.002f, verts[i].z);
            }

            var mesh = new Mesh
            {
                name = "M_Remanencia_ElRimanSkeletalLeftLeg"
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 EvalSpline(Vector3[] pts, float t)
        {
            float scaled = Mathf.Clamp01(t) * (pts.Length - 1);
            int idx = Mathf.Min(pts.Length - 2, Mathf.FloorToInt(scaled));
            return Vector3.Lerp(pts[idx], pts[idx + 1], scaled - idx);
        }

        private static void AddSculptedLoft(
            List<Vector3> verts,
            List<int> tris,
            List<Vector2> uvs,
            int lengthRings,
            int radialSegs,
            Func<float, Vector3> centerEval,
            Func<float, float, Vector2> crossSectionEval,
            bool obliqueFractureStart = false)
        {
            int baseIdx = verts.Count;
            Vector3 prevDir = (centerEval(Mathf.Min(1f, 0.02f)) - centerEval(0f));
            if (prevDir.sqrMagnitude < 1e-8f) prevDir = Vector3.forward;
            prevDir.Normalize();

            // Continuous Parallel Transport Frame (eliminates 90-deg twist & starbursts on vertical foot splines)
            Vector3 initUp = Mathf.Abs(Vector3.Dot(prevDir, Vector3.up)) > 0.90f ? Vector3.back : Vector3.up;
            Vector3 curRight = Vector3.Cross(initUp, prevDir).normalized;

            for (int l = 0; l <= lengthRings; l++)
            {
                float t = (float)l / lengthRings;
                Vector3 c = centerEval(t);
                Vector3 cNext = centerEval(Mathf.Min(1f, t + 0.02f));
                Vector3 cPrev = centerEval(Mathf.Max(0f, t - 0.02f));
                Vector3 dir = cNext - cPrev;
                if (dir.sqrMagnitude < 1e-8f) dir = prevDir;
                dir.Normalize();

                Vector3 projectedRight = Vector3.ProjectOnPlane(curRight, dir);
                if (projectedRight.sqrMagnitude > 1e-6f) curRight = projectedRight.normalized;
                Vector3 orthoUp = Vector3.Cross(dir, curRight).normalized;
                prevDir = dir;

                for (int s = 0; s <= radialSegs; s++)
                {
                    float u = (float)s / radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    Vector2 xy = crossSectionEval(t, ang);
                    Vector3 pos = c + curRight * xy.x + orthoUp * xy.y;

                    if (obliqueFractureStart && l <= 2)
                    {
                        float fade = (2 - l) * 0.5f;
                        // Credible jagged oblique bone break without self-intersecting cavity
                        float jag = fade * (0.012f * Mathf.Cos(ang) + 0.007f * Mathf.Sin(ang * 3f + 0.4f));
                        pos += dir * jag;
                    }

                    verts.Add(pos);
                    uvs.Add(new Vector2(u, t));
                }
            }

            int stride = radialSegs + 1;
            for (int l = 0; l < lengthRings; l++)
            {
                for (int s = 0; s < radialSegs; s++)
                {
                    int a = baseIdx + l * stride + s;
                    int b = a + stride;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            }

            // Cleanly collapse end rings (outer radius already smoothly tapered via SmoothCap) without pinching artifacts
            AddCap(verts, tris, uvs, centerEval(0f), baseIdx, radialSegs, flip: true);
            AddCap(verts, tris, uvs, centerEval(1f), baseIdx + lengthRings * stride, radialSegs, flip: false);
        }

        private static void AddCap(List<Vector3> verts, List<int> tris, List<Vector2> uvs, Vector3 center, int ringStart, int radialSegs, bool flip)
        {
            int centerIdx = verts.Count;
            verts.Add(center);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < radialSegs; s++)
            {
                if (flip)
                {
                    tris.Add(centerIdx); tris.Add(ringStart + s); tris.Add(ringStart + s + 1);
                }
                else
                {
                    tris.Add(centerIdx); tris.Add(ringStart + s + 1); tris.Add(ringStart + s);
                }
            }
        }
    }
}
