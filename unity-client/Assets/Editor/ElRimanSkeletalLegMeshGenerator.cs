using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Generates a sculpted, anatomically proportioned procedural mesh for the partially consumed
    /// DISTAL portion of El Riman's detached skeletal LEFT LEG (distal tibia, distal fibula,
    /// ankle/tarsals, 5 metatarsals, and articulated toe phalanges — zero femur/patella/knee),
    /// calibrated directly from El Riman's NPC geometry in BobbleheadConfig / BobbleheadCharacter / BobbleheadGeometry.
    /// </summary>
    public static class ElRimanSkeletalLegMeshGenerator
    {
        public const string MeshAssetPath = "Assets/Meshes/Remanencia/M_Remanencia_ElRimanSkeletalLeftLeg.asset";
        public const string AlbedoTexPath = "Assets/Textures/Environment/T_Remanencia_RiemannBone_Albedo.png";
        public const string NormalTexPath = "Assets/Textures/Environment/T_Remanencia_RiemannBone_Normal.png";

        // Authoritative NPC calibration constants (from BobbleheadConfig.CreateElRimanConfig,
        // BobbleheadCharacter.BuildLeg Masculine, and BobbleheadGeometry.CreateContouredLimbMesh / CreateStylizedShoe):
        public const float NpcReferenceTotalHeight = 1.73f;
        public const float NpcReferenceCalfHeight = 0.22f;
        public const float NpcReferenceCalfRadTop = 0.078f;
        public const float NpcReferenceCalfRadBot = 0.068f;
        public const float NpcReferenceCalfJointDome = NpcReferenceCalfRadBot * 0.36f; // 0.02448 m
        public const float NpcReferenceShoeWidth = 0.155f;
        public const float NpcReferenceShoeHeight = 0.105f;
        public const float NpcReferenceShoeLength = 0.265f;
        public const float NpcReferenceShoeSoleHeight = 0.034f;

        // Derived distal skeletal remnant targets (~75% of El Riman's ~0.245 m lower-leg bone span + full skeletal foot inside 0.265 m shoe):
        public const float DistalTibiaLength = 0.185f;
        public const float DistalFibulaLength = 0.155f;
        public const float FootTargetLength = 0.222f;
        public const float FootTargetWidth = 0.092f;

        /// <summary>
        /// Localized smoothstep helper mapping [startThreshold..endThreshold] cleanly into [0..1],
        /// avoiding inverted-range pitfalls when sculpting anatomical bone flares and condyles.
        /// </summary>
        public static float LocalizedSmoothStep(float startThreshold, float endThreshold, float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(startThreshold, endThreshold, t));
        }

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
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        public static Texture2D EnsureBoneAlbedoTexture()
        {
            const int size = 512;
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AlbedoTexPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            // Lower V band [0.00..0.14] = exposed dark porous cancellous bone core at jagged proximal fractures
            Color cancellousDark = new Color(0.24f, 0.19f, 0.15f);
            Color cancellousMid = new Color(0.37f, 0.30f, 0.24f);
            // Upper V band [0.14..1.00] = weathered matte ivory/gray-beige cortical bone
            Color ivory = new Color(0.55f, 0.49f, 0.41f);
            Color grime = new Color(0.32f, 0.27f, 0.22f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                bool isMarrowBand = ny < 0.14f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    if (isMarrowBand)
                    {
                        float poreA = Mathf.PerlinNoise(nx * 46f + 2f, ny * 92f + 5f);
                        float poreB = Hash2(x, y);
                        float tMarrow = Mathf.Clamp01(poreA * 0.7f + poreB * 0.35f);
                        Color mc = Color.Lerp(cancellousDark, cancellousMid, tMarrow);
                        tex.SetPixel(x, y, mc);
                    }
                    else
                    {
                        float nyCort = (ny - 0.14f) / 0.86f;
                        // Subtle darker abrasion & gnaw grime toward broken proximal end (nyCort ~ 0) & distal ankle joints
                        float proxStain = Mathf.Pow(Mathf.Clamp01(1f - nyCort * 3.0f), 1.6f) * 0.50f;
                        float distStain = Mathf.Pow(Mathf.Clamp01((nyCort - 0.75f) / 0.25f), 1.5f) * 0.32f;
                        float fiber = Mathf.Sin(nx * 140f + Mathf.Sin(nyCort * 18f) * 2.5f) * 0.025f;
                        float grain = (Hash2(x, y) - 0.5f) * 0.055f;
                        float mottle = Mathf.Sin(nx * 17f) * Mathf.Cos(nyCort * 21f) * 0.06f;
                        float tStain = Mathf.Clamp01(proxStain + distStain + mottle * 0.55f + 0.10f);
                        Color c = Color.Lerp(ivory, grime, tStain);
                        tex.SetPixel(x, y, new Color(
                            Mathf.Clamp01(c.r + fiber + grain),
                            Mathf.Clamp01(c.g + fiber + grain),
                            Mathf.Clamp01(c.b + fiber + grain)));
                    }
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
                bool isMarrowBand = ny < 0.14f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    if (isMarrowBand)
                    {
                        float spongy = Mathf.PerlinNoise(nx * 48f + 1.5f, ny * 96f + 3.2f) * 1.15f;
                        float pit = (Hash2(x, y) - 0.5f) * 0.75f;
                        heights[y * size + x] = spongy + pit;
                    }
                    else
                    {
                        float striation = Mathf.Sin(nx * 120f + Mathf.Sin(ny * 16f) * 2f) * 0.35f;
                        float pore = (Hash2(x, y) - 0.5f) * 0.40f;
                        heights[y * size + x] = striation + pore;
                    }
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
                    Vector3 n = new Vector3(-dx * 0.60f, -dy * 0.40f, 1.0f).normalized;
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

        private static float SmoothCap(float t, float startFade, float endFade, float minCap = 0.06f)
        {
            float c = 1f;
            if (startFade > 0f && t < startFade)
            {
                c *= LocalizedSmoothStep(0f, startFade, t);
            }
            if (endFade > 0f && t > 1f - endFade)
            {
                c *= LocalizedSmoothStep(1f, 1f - endFade, t);
            }
            return Mathf.Max(minCap, c);
        }

        /// <summary>
        /// Builds ONLY the partially consumed distal left lower-leg remnant (distal tibia, distal fibula,
        /// ankle/tarsals, 5 metatarsals, and toe phalanges), with jagged gnawed proximal fractures and
        /// pivot placed cleanly on the proximal broken shaft region for future mouth pickup.
        /// </summary>
        public static Mesh BuildCombinedLeftLegMesh()
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            // Reference calibration from El Riman:
            // Knee-to-ankle bone span ~0.245 m -> retained distal tibia 0.185 m, asymmetrically snapped fibula 0.155 m.
            // Ankle center at Z = +0.185 m; foot rises along dorsal arch toward +Y/+Z within ~0.222 m length x 0.092 m width.
            Vector3 tibiaProx = new Vector3(0.002f, 0.072f, 0.000f);
            Vector3 tibiaDist = new Vector3(0.006f, 0.044f, DistalTibiaLength);

            // 1. DISTAL TIBIA (~0.185 m): jagged oblique proximal fracture with hollow cancellous marrow cavity,
            //    subtle gnaw/tooth gouges on proximal diaphysis, anterior tibial crest, distal medial malleolus (+X).
            AddSculptedFracturedBoneLoft(verts, tris, uvs, 22, 20,
                t => Vector3.Lerp(tibiaProx, tibiaDist, t) + new Vector3(0.002f * Mathf.Sin(t * Mathf.PI), 0.004f * Mathf.Sin(t * Mathf.PI), 0f),
                (t, ang) =>
                {
                    float distFlare = LocalizedSmoothStep(0.76f, 0.96f, t);
                    float endRound = SmoothCap(t, 0.0f, 0.06f);
                    float proxNarrow = Mathf.Lerp(1.04f, 0.96f, t);
                    // Localized tooth bite / gnaw gouges near proximal fracture (t in 0.03..0.28)
                    float gnawZone = LocalizedSmoothStep(0.30f, 0.05f, t);
                    float toothBite = gnawZone * Mathf.Max(0f, Mathf.Sin(ang * 3f + 0.8f) * Mathf.Cos(t * 28f)) * 0.0024f;

                    float shaft = Mathf.Max(0.0065f, 0.0112f * proxNarrow - toothBite);
                    float rx = (shaft + 0.0085f * distFlare) * endRound;
                    float ry = (shaft + 0.0072f * distFlare) * endRound;

                    // Characteristic triangular tibial cross-section + prominent distal medial malleolus (+X)
                    float crest = (1f - distFlare) * 0.0026f * Mathf.Max(0f, Mathf.Sin(ang));
                    float medMal = distFlare * endRound * Mathf.Max(0f, Mathf.Cos(ang)) * 0.0065f;
                    return new Vector2(Mathf.Cos(ang) * rx + medMal, Mathf.Sin(ang) * ry + crest);
                },
                fractureObliqueScale: 0.014f,
                fractureToothFreq: 4.0f,
                fractureSeedOffset: 0.35f,
                marrowRecessDepth: 0.014f);

            // 2. DISTAL FIBULA (~0.155 m, lateral = -X, ~1.7 cm interosseous gap from tibia, snapped lower than tibia)
            Vector3 fibProx = new Vector3(-0.024f, 0.064f, DistalTibiaLength - DistalFibulaLength);
            Vector3 fibDist = new Vector3(-0.022f, 0.036f, DistalTibiaLength + 0.006f);
            AddSculptedFracturedBoneLoft(verts, tris, uvs, 18, 12,
                t => Vector3.Lerp(fibProx, fibDist, t) + new Vector3(-0.002f * Mathf.Sin(t * Mathf.PI), 0f, 0f),
                (t, ang) =>
                {
                    float endRound = SmoothCap(t, 0.0f, 0.08f);
                    float latMal = LocalizedSmoothStep(0.78f, 0.96f, t) * 0.0055f;
                    float gnawZone = LocalizedSmoothStep(0.28f, 0.05f, t);
                    float bite = gnawZone * Mathf.Max(0f, Mathf.Sin(ang * 2f - 0.5f)) * 0.0011f;
                    float r = Mathf.Max(0.0032f, (0.0046f + latMal - bite)) * endRound;
                    return new Vector2(Mathf.Cos(ang) * r * 0.92f, Mathf.Sin(ang) * r * 1.12f);
                },
                fractureObliqueScale: 0.009f,
                fractureToothFreq: 3.0f,
                fractureSeedOffset: 1.75f,
                marrowRecessDepth: 0.009f);

            // 3. ANKLE & TARSALS (~0.222 m total skeletal foot length x ~0.092 m forefoot width):
            //    Sculpted Calcaneus heel prominence + Talus + Compact Midfoot Tarsal Arch
            float ankleZ = DistalTibiaLength + 0.004f; // 0.189 m
            Vector3 heelTip = new Vector3(-0.005f, 0.014f, ankleZ + 0.036f);
            Vector3 ankleBody = new Vector3(-0.004f, 0.044f, ankleZ);
            Vector3 midTarsus = new Vector3(-0.002f, 0.088f, ankleZ + 0.020f);
            Vector3 tarsalFront = new Vector3(-0.001f, 0.126f, ankleZ + 0.017f);
            Vector3[] tarsalPts = { heelTip, ankleBody, midTarsus, tarsalFront };

            AddSculptedLoft(verts, tris, uvs, 18, 16,
                t => EvalSpline(tarsalPts, t),
                (t, ang) =>
                {
                    float endRound = SmoothCap(t, 0.12f, 0.10f);
                    float w = Mathf.Lerp(0.020f, 0.034f, LocalizedSmoothStep(0.20f, 0.90f, t)) * endRound;
                    float h = Mathf.Lerp(0.020f, 0.014f, LocalizedSmoothStep(0.30f, 0.95f, t)) * endRound;
                    return new Vector2(Mathf.Cos(ang) * w, Mathf.Sin(ang) * h);
                });

            // 4. FIVE METATARSALS + CURVING TOE PHALANGES (Left Foot: +X Hallux, -X Pinky; total width ~0.088-0.092 m)
            float forefootHalfSpan = FootTargetWidth * 0.275f; // +/- ~0.0253 m ray centers + outer bone radii = ~0.068..0.092 m span
            for (int i = 0; i < 5; i++)
            {
                float lat = i / 4f;
                float rayX = Mathf.Lerp(forefootHalfSpan * 0.95f, -forefootHalfSpan, lat);
                float baseZ = ankleZ + Mathf.Lerp(0.012f, 0.022f, lat);
                float metaReachY = Mathf.Lerp(0.065f, 0.050f, lat);
                float metaArchZ = -0.008f + lat * 0.006f;
                float rMeta = Mathf.Lerp(0.0066f, 0.0040f, lat);

                Vector3 mBase = new Vector3(rayX * 0.90f, 0.118f, baseZ);
                Vector3 mHead = new Vector3(rayX * 1.04f, 0.118f + metaReachY, baseZ + metaArchZ);

                AddSculptedLoft(verts, tris, uvs, 10, 10,
                    t => Vector3.Lerp(mBase, mHead, t) + new Vector3(0f, 0f, -0.004f * Mathf.Sin(t * Mathf.PI)),
                    (t, ang) =>
                    {
                        float endRound = SmoothCap(t, 0.08f, 0.08f);
                        float proxFlare = LocalizedSmoothStep(0.30f, 0.0f, t);
                        float distHead = LocalizedSmoothStep(0.75f, 0.96f, t);
                        float bulge = 1f + 0.28f * proxFlare + 0.25f * distHead;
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
                            float endRound = SmoothCap(t, 0.14f, 0.14f, minCap: 0.35f);
                            float condyleProfile = LocalizedSmoothStep(0.0f, 0.35f, t) * 0.08f + LocalizedSmoothStep(0.65f, 1.0f, t) * 0.10f;
                            float r = Mathf.Lerp(r0, r1, t) * (1f + condyleProfile) * endRound;
                            return new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.85f);
                        });

                    curPos = nextPos + pDir * 0.0012f;
                    curR = r1;
                }
            }

            // Natural resting lateral roll (-28 deg around Z) + flush floor contact (Y >= +0.002 m),
            // with XZ pivot placed cleanly at proximal broken-shaft grasp region (~0.055 m from proximal tibia break)
            Quaternion restRoll = Quaternion.Euler(0f, 0f, -28f);
            float minY = float.MaxValue;
            Vector3 pivotShift = new Vector3(-0.008f, 0f, 0.055f);

            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = restRoll * (verts[i] - pivotShift);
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

        /// <summary>
        /// Builds a cortical bone shaft loft whose proximal end (t = 0) terminates in an irregular jagged
        /// fracture rim stepping inward into a darkened cancellous marrow cavity (UV V in [0.01..0.11]).
        /// </summary>
        private static void AddSculptedFracturedBoneLoft(
            List<Vector3> verts,
            List<int> tris,
            List<Vector2> uvs,
            int lengthRings,
            int radialSegs,
            Func<float, Vector3> centerEval,
            Func<float, float, Vector2> crossSectionEval,
            float fractureObliqueScale,
            float fractureToothFreq,
            float fractureSeedOffset,
            float marrowRecessDepth)
        {
            int baseIdx = verts.Count;
            Vector3 prevDir = (centerEval(Mathf.Min(1f, 0.02f)) - centerEval(0f));
            if (prevDir.sqrMagnitude < 1e-8f) prevDir = Vector3.forward;
            prevDir.Normalize();

            Vector3 initUp = Mathf.Abs(Vector3.Dot(prevDir, Vector3.up)) > 0.90f ? Vector3.back : Vector3.up;
            Vector3 curRight = Vector3.Cross(initUp, prevDir).normalized;

            Vector3 proxCenter = centerEval(0f);
            Vector3 proxRight = curRight;
            Vector3 proxUp = Vector3.Cross(prevDir, curRight).normalized;

            for (int l = 0; l <= lengthRings; l++)
            {
                float t = (float)l / lengthRings;
                Vector3 c = centerEval(t);
                Vector3 cNext = centerEval(Mathf.Min(1f, t + 0.02f));
                Vector3 cPrev = centerEval(Mathf.Max(0f, t - 0.02f));
                Vector3 dir = (cNext - cPrev);
                if (dir.sqrMagnitude < 1e-8f) dir = prevDir;
                dir.Normalize();

                Vector3 projectedRight = Vector3.ProjectOnPlane(curRight, dir);
                if (projectedRight.sqrMagnitude > 1e-6f) curRight = projectedRight.normalized;
                Vector3 orthoUp = Vector3.Cross(dir, curRight).normalized;
                prevDir = dir;

                if (l == 0)
                {
                    proxRight = curRight;
                    proxUp = orthoUp;
                }

                // Remap cortical UV V into [0.16..0.98] so V < 0.14 stays reserved for cancellous marrow
                float uvV = Mathf.Lerp(0.16f, 0.98f, t);

                for (int s = 0; s <= radialSegs; s++)
                {
                    float u = (float)s / radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    Vector2 xy = crossSectionEval(t, ang);
                    Vector3 pos = c + curRight * xy.x + orthoUp * xy.y;

                    if (l <= 3)
                    {
                        float fade = 1f - (float)l / 3f;
                        float jag = fade * (
                            fractureObliqueScale * Mathf.Cos(ang + fractureSeedOffset) +
                            fractureObliqueScale * 0.55f * Mathf.Sin(ang * fractureToothFreq + 0.4f) +
                            fractureObliqueScale * 0.25f * Mathf.Cos(ang * 7f - 1.1f));
                        pos += dir * jag;
                    }

                    verts.Add(pos);
                    uvs.Add(new Vector2(u, uvV));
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

            // Proximal cortical lip -> inner cancellous marrow ring -> recessed porous marrow bottom (no flat stick cap!)
            int innerLipStart = verts.Count;
            Vector3 proxDir = (centerEval(0.04f) - proxCenter).normalized;
            for (int s = 0; s <= radialSegs; s++)
            {
                float u = (float)s / radialSegs;
                float ang = u * Mathf.PI * 2f;
                Vector2 xy = crossSectionEval(0f, ang) * 0.68f;
                float jag = fractureObliqueScale * Mathf.Cos(ang + fractureSeedOffset) +
                            fractureObliqueScale * 0.45f * Mathf.Sin(ang * fractureToothFreq + 0.4f);
                Vector3 pos = proxCenter + proxRight * xy.x + proxUp * xy.y + proxDir * (jag + marrowRecessDepth * 0.35f);
                verts.Add(pos);
                uvs.Add(new Vector2(u, 0.11f));
            }

            int marrowRimStart = verts.Count;
            for (int s = 0; s <= radialSegs; s++)
            {
                float u = (float)s / radialSegs;
                float ang = u * Mathf.PI * 2f;
                Vector2 xy = crossSectionEval(0f, ang) * 0.42f;
                Vector3 pos = proxCenter + proxRight * xy.x + proxUp * xy.y + proxDir * marrowRecessDepth;
                verts.Add(pos);
                uvs.Add(new Vector2(u, 0.05f));
            }

            for (int s = 0; s < radialSegs; s++)
            {
                int o0 = baseIdx + s;
                int o1 = baseIdx + s + 1;
                int i0 = innerLipStart + s;
                int i1 = innerLipStart + s + 1;
                int m0 = marrowRimStart + s;
                int m1 = marrowRimStart + s + 1;

                // Connect cortical edge -> inner lip -> recessed marrow ring with outward normal toward -proxDir
                tris.Add(o0); tris.Add(o1); tris.Add(i0);
                tris.Add(o1); tris.Add(i1); tris.Add(i0);
                tris.Add(i0); tris.Add(i1); tris.Add(m0);
                tris.Add(i1); tris.Add(m1); tris.Add(m0);
            }

            AddCap(verts, tris, uvs, proxCenter + proxDir * (marrowRecessDepth + 0.002f), marrowRimStart, radialSegs, flip: true, capUvV: 0.02f);
            AddCap(verts, tris, uvs, centerEval(1f), baseIdx + lengthRings * stride, radialSegs, flip: false, capUvV: 0.96f);
        }

        private static void AddSculptedLoft(
            List<Vector3> verts,
            List<int> tris,
            List<Vector2> uvs,
            int lengthRings,
            int radialSegs,
            Func<float, Vector3> centerEval,
            Func<float, float, Vector2> crossSectionEval)
        {
            int baseIdx = verts.Count;
            Vector3 prevDir = (centerEval(Mathf.Min(1f, 0.02f)) - centerEval(0f));
            if (prevDir.sqrMagnitude < 1e-8f) prevDir = Vector3.forward;
            prevDir.Normalize();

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

                float uvV = Mathf.Lerp(0.18f, 0.98f, t);

                for (int s = 0; s <= radialSegs; s++)
                {
                    float u = (float)s / radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    Vector2 xy = crossSectionEval(t, ang);
                    verts.Add(c + curRight * xy.x + orthoUp * xy.y);
                    uvs.Add(new Vector2(u, uvV));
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

            AddCap(verts, tris, uvs, centerEval(0f), baseIdx, radialSegs, flip: true, capUvV: 0.22f);
            AddCap(verts, tris, uvs, centerEval(1f), baseIdx + lengthRings * stride, radialSegs, flip: false, capUvV: 0.96f);
        }

        private static void AddCap(List<Vector3> verts, List<int> tris, List<Vector2> uvs, Vector3 center, int ringStart, int radialSegs, bool flip, float capUvV)
        {
            int centerIdx = verts.Count;
            verts.Add(center);
            uvs.Add(new Vector2(0.5f, capUvV));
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
