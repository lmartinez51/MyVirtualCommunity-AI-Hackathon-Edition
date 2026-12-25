#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using MyVirtualCommunity.Client.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UColor = UnityEngine.Color;
using GColor = System.Drawing.Color;
using GFont = System.Drawing.Font;
using GFontStyle = System.Drawing.FontStyle;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Builds the iconic 16-sign illuminated wooden directional totem on the West sidewalk
    /// of Av. Benito Juarez in front of Mexico Magico & La Esquina de Chihuas.
    /// </summary>
    public static class JuarezDirectionalTotemBuilder
    {
        private const string ScenePath = "Assets/Scenes/BorderCorridorScene.unity";
        private const string RootName = "Juarez_DirectionalTotem_Root";
        private const string TextureFolder = "Assets/Textures/Environment/JuarezTotem";
        private const string MaterialFolder = "Assets/Settings/JuarezTotem";
        private const string MeshFolder = "Assets/Settings/JuarezTotem/Meshes";

        // Outer West sidewalk edge in front of Mexico Magico (-13.5..-15.0) & La Esquina de Chihuas (-15.1..-17.8),
        // north of the Av. Juarez Arch West column (-3.15, 0.20, -23.50).
        public static readonly Vector3 TotemWorldPosition = new Vector3(-3.85f, 0.20f, -15.60f);

        private enum SignShape
        {
            RoundedRect,
            SimpleArrowRight,
            SimpleArrowLeft,
            SwallowtailArrowRight,
            SwallowtailArrowLeft,
            ClassicWideArrowRight,
            ClassicWideSwallowtailRight,
            TallPentagonRight,
            RoundedRightPlank,
            HorizontalOval,
            RusticRect
        }

        private struct SignSpec
        {
            public string id;
            public string line1;
            public string line2;
            public SignShape shape;
            public string hexWood;
            public string hexInk;
            public string hexGlow;
            public string fontFamily;
            public GFontStyle fontStyle;
            public float width;
            public float height;
            public float yawDeg; // 0 = along Z (facing West/East); +90 = along X
            public bool isLaX;
        }

        private static readonly SignSpec[] SignsTopToBottom = new SignSpec[]
        {
            new SignSpec { id="01_ChihuasTop",       line1="LA ESQUINA DE", line2="CHIHUAS",   shape=SignShape.RoundedRect,                 hexWood="#C7A47C", hexInk="#1A1512", hexGlow="#FFF3D6", fontFamily="Impact",       fontStyle=GFontStyle.Bold,   width=0.50f, height=0.22f, yawDeg=  6f },
            new SignSpec { id="02_Presidencia",      line1="PRESIDENCIA",   line2="MUNICIPAL", shape=SignShape.SimpleArrowRight,            hexWood="#8E1B24", hexInk="#180A0C", hexGlow="#FFFFFF", fontFamily="Arial",        fontStyle=GFontStyle.Bold,   width=0.64f, height=0.16f, yawDeg=-90f },
            new SignSpec { id="03_ElChuco",          line1="El Chuco",      line2="",          shape=SignShape.SwallowtailArrowLeft,        hexWood="#BA1F1C", hexInk="#1A0908", hexGlow="#FFE8DF", fontFamily="Georgia",      fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.58f, height=0.15f, yawDeg=  0f },
            new SignSpec { id="04_Gardie",           line1="Gardie",        line2="",          shape=SignShape.SwallowtailArrowRight,       hexWood="#6E7376", hexInk="#141618", hexGlow="#F5F8FF", fontFamily="Georgia",      fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.44f, height=0.115f, yawDeg=-12f },
            new SignSpec { id="05_AvJuarez",         line1="Av. Juárez",    line2="",          shape=SignShape.RoundedRightPlank,           hexWood="#BC6E34", hexInk="#1B1008", hexGlow="#FFE7BF", fontFamily="Georgia",      fontStyle=GFontStyle.Bold,   width=0.60f, height=0.14f, yawDeg=  0f },
            new SignSpec { id="06_CasaDeJuanga",     line1="Casa de Juanga",line2="",          shape=SignShape.SwallowtailArrowRight,       hexWood="#B81D74", hexInk="#1C0612", hexGlow="#FFE359", fontFamily="Georgia",      fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.76f, height=0.16f, yawDeg=-10f },
            new SignSpec { id="07_LaX",              line1="La",            line2="X",         shape=SignShape.TallPentagonRight,           hexWood="#E5E4DF", hexInk="#191919", hexGlow="#FF2A24", fontFamily="Georgia",      fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.50f, height=0.25f, yawDeg=-45f, isLaX=true },
            new SignSpec { id="08_Samalayuca",       line1="Samalayuca",    line2="",          shape=SignShape.ClassicWideArrowRight,       hexWood="#B5571E", hexInk="#1B0E06", hexGlow="#FFD394", fontFamily="Georgia",      fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.72f, height=0.17f, yawDeg=-16f },
            new SignSpec { id="09_CasasGrandes",     line1="CASAS GRANDES", line2="",          shape=SignShape.SimpleArrowLeft,             hexWood="#5E3C32", hexInk="#160E0B", hexGlow="#FFF0C8", fontFamily="Impact",       fontStyle=GFontStyle.Bold,   width=0.70f, height=0.16f, yawDeg=160f },
            new SignSpec { id="10_ChihuasOval",      line1="LA ESQUINA DE", line2="CHIHUAS",   shape=SignShape.HorizontalOval,              hexWood="#CC1A18", hexInk="#1C0505", hexGlow="#FFE4D6", fontFamily="Impact",       fontStyle=GFontStyle.Bold,   width=0.50f, height=0.24f, yawDeg=  6f },
            new SignSpec { id="11_MexicoMagico",     line1="México Mágico", line2="EXPRESS-O", shape=SignShape.RusticRect,                  hexWood="#E0CAA8", hexInk="#191410", hexGlow="#FFF4DF", fontFamily="Georgia",      fontStyle=GFontStyle.Bold,   width=0.48f, height=0.15f, yawDeg= 86f },
            new SignSpec { id="12_Parral",           line1="PARRAL",        line2="",          shape=SignShape.SimpleArrowRight,            hexWood="#1678C2", hexInk="#E8B820", hexGlow="#FFE040", fontFamily="Arial",        fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.60f, height=0.16f, yawDeg= -6f },
            new SignSpec { id="13_SanLorenzo",       line1="SAN LORENZO",   line2="",          shape=SignShape.SimpleArrowRight,            hexWood="#E0636E", hexInk="#1A0B0D", hexGlow="#FFF0F2", fontFamily="Trebuchet MS", fontStyle=GFontStyle.Bold,   width=0.48f, height=0.125f, yawDeg=-45f },
            new SignSpec { id="14_ChihuahuaCapital", line1="CHIHUAHUA",     line2="CAPITAL",   shape=SignShape.SimpleArrowRight,            hexWood="#B87E4E", hexInk="#1B120A", hexGlow="#FFEBC9", fontFamily="Georgia",      fontStyle=GFontStyle.Bold,   width=0.68f, height=0.145f, yawDeg= -2f },
            new SignSpec { id="15_LaMariscal",       line1="La Mariscal",   line2="",          shape=SignShape.SimpleArrowLeft,             hexWood="#9C1F1F", hexInk="#F2C82E", hexGlow="#FFE13B", fontFamily="Georgia",      fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.54f, height=0.14f, yawDeg=-90f },
            new SignSpec { id="16_Burritos",         line1="BURRITOS",      line2="",          shape=SignShape.ClassicWideSwallowtailRight, hexWood="#E5C619", hexInk="#1C1804", hexGlow="#FFF79A", fontFamily="Arial",        fontStyle=GFontStyle.Bold | GFontStyle.Italic, width=0.64f, height=0.17f, yawDeg=  0f }
        };

        [MenuItem("MyVirtualCommunity/Build Juárez Directional Totem")]
        public static void BuildAndSave()
        {
            EnsureFolders();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[JuarezTotem] Failed to open BorderCorridorScene.unity");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            GameObject existing = GameObject.Find(RootName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            GameObject root = new GameObject(RootName);
            root.transform.position = TotemWorldPosition;
            root.transform.rotation = Quaternion.identity;

            Material blackSteelMat = CreateOrUpdateMat($"{MaterialFolder}/M_Totem_BlackSteel.mat", new UColor(0.08f, 0.085f, 0.09f), 0.35f, 0.45f, null, null);
            Material plinthMat = CreateOrUpdateMat($"{MaterialFolder}/M_Totem_PlinthConcrete.mat", new UColor(0.28f, 0.29f, 0.31f), 0.15f, 0.05f, null, null);
            Material edgeBlackMat = CreateOrUpdateMat($"{MaterialFolder}/M_Totem_WoodEdgeBlack.mat", new UColor(0.06f, 0.06f, 0.065f), 0.18f, 0.0f, null, null);

            // Base pedestal (0.46 x 0.26 x 0.46 m) + steel collar + central black square steel post (0.10 x 2.88 x 0.10 m)
            CreatePrimitiveBox("Totem_BasePlinth", root.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.46f, 0.26f, 0.46f), plinthMat, addCollider: true);
            CreatePrimitiveBox("Totem_BaseCollar", root.transform, new Vector3(0f, 0.275f, 0f), new Vector3(0.22f, 0.03f, 0.22f), blackSteelMat, addCollider: false);
            CreatePrimitiveBox("Totem_CenterPost", root.transform, new Vector3(0f, 1.70f, 0f), new Vector3(0.10f, 2.88f, 0.10f), blackSteelMat, addCollider: true);

            // Stack 16 signs from bottom (#16) to top (#1)
            float curY = 0.31f;
            const float verticalGap = 0.012f;
            const float boardThickness = 0.030f;
            const float postHalfOffset = 0.052f; // mounts flush on opposite sides of 0.10m central post
            var signRenderers = new List<Renderer>(SignsTopToBottom.Length * 2);

            for (int i = SignsTopToBottom.Length - 1; i >= 0; i--)
            {
                SignSpec spec = SignsTopToBottom[i];
                float centerY = curY + spec.height * 0.5f;
                curY += spec.height + verticalGap;

                string albedoAsset = $"{TextureFolder}/T_Totem_{spec.id}_Albedo.png";
                string emissionAsset = $"{TextureFolder}/T_Totem_{spec.id}_Emission.png";
                GenerateSignTextures(spec, albedoAsset, emissionAsset);

                AssetDatabase.ImportAsset(albedoAsset, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(emissionAsset, ImportAssetOptions.ForceUpdate);
                ConfigureTextureImporter(albedoAsset);
                ConfigureTextureImporter(emissionAsset);

                Texture2D albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoAsset);
                Texture2D emissionTex = AssetDatabase.LoadAssetAtPath<Texture2D>(emissionAsset);
                Material faceMat = CreateOrUpdateMat($"{MaterialFolder}/M_Totem_{spec.id}.mat", UColor.white, 0.22f, 0.0f, albedoTex, emissionTex);

                // Two distinct meshes so both sides share the exact same world arrow silhouette (same pointing direction)
                // while reading left-to-right from both West (-X) and East (+X) viewpoints.
                Mesh meshW = CreateOrSaveShapedPlaqueMesh($"{MeshFolder}/Mesh_Totem_{spec.id}_W.asset", spec.shape, spec.width, spec.height, boardThickness, faceEast: false);
                Mesh meshE = CreateOrSaveShapedPlaqueMesh($"{MeshFolder}/Mesh_Totem_{spec.id}_E.asset", spec.shape, spec.width, spec.height, boardThickness, faceEast: true);

                GameObject pairRoot = new GameObject($"Sign_{spec.id}");
                pairRoot.transform.SetParent(root.transform, false);
                pairRoot.transform.localPosition = new Vector3(0f, centerY, 0f);
                pairRoot.transform.localRotation = Quaternion.Euler(0f, spec.yawDeg, 0f);

                GameObject faceA = BuildPlaqueChild($"{spec.id}_SideW", pairRoot.transform, new Vector3(-(postHalfOffset + boardThickness * 0.5f), 0f, 0f), Quaternion.identity, meshW, faceMat, edgeBlackMat);
                GameObject faceB = BuildPlaqueChild($"{spec.id}_SideE", pairRoot.transform, new Vector3(+(postHalfOffset + boardThickness * 0.5f), 0f, 0f), Quaternion.identity, meshE, faceMat, edgeBlackMat);

                signRenderers.Add(faceA.GetComponent<Renderer>());
                signRenderers.Add(faceB.GetComponent<Renderer>());
            }

            // Subtle warm point light for night/dusk ambiance around the backlit totem
            GameObject lightGo = new GameObject("Totem_NightGlowLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(-0.35f, 1.75f, 0f);
            Light nightLight = lightGo.AddComponent<Light>();
            nightLight.type = LightType.Point;
            nightLight.color = new UColor(1.0f, 0.86f, 0.62f);
            nightLight.range = 4.2f;
            nightLight.intensity = 1.4f;
            nightLight.shadows = LightShadows.None;
            nightLight.enabled = false;

            var glowCtrl = root.AddComponent<JuarezTotemGlowController>();
            glowCtrl.ConfigureRuntimeReferences(signRenderers.ToArray(), nightLight);

            EditorUtility.SetDirty(root);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[JuarezTotem] Built 16-sign illuminated wooden totem at {TotemWorldPosition} (total height ~{curY:F2}m).");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static GameObject BuildPlaqueChild(string name, Transform parent, Vector3 localPos, Quaternion localRot, Mesh mesh, Material faceMat, Material edgeMat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new Material[] { faceMat, edgeMat };
            return go;
        }

        private static void CreatePrimitiveBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!addCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
        }

        private static Mesh CreateOrSaveShapedPlaqueMesh(string assetPath, SignShape shape, float width, float height, float thickness, bool faceEast)
        {
            List<Vector2> poly = BuildShapePolygon2D(shape, width, height);
            int n = poly.Count;
            float halfT = thickness * 0.5f;

            // Both SideW and SideE share the exact same world silhouette: z = -poly.x, y = poly.y.
            // That way asymmetric arrows point in the exact same physical direction on both sides.
            // SideW textured face sits at x = -halfT (normal -X, u left-to-right from -X).
            // SideE textured face sits at x = +halfT (normal +X, u mirrored so text reads left-to-right from +X).
            float frontX = faceEast ? +halfT : -halfT;
            float backX = faceEast ? -halfT : +halfT;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faceTris = new List<int>();
            var edgeTris = new List<int>();

            float minX = -width * 0.5f, minY = -height * 0.5f;

            // Textured front face
            int frontCenterIdx = verts.Count;
            verts.Add(new Vector3(frontX, 0f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int frontRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                float uRaw = (poly[i].x - minX) / width;
                float u = faceEast ? (1f - uRaw) : uRaw;
                float v = (poly[i].y - minY) / height;
                verts.Add(new Vector3(frontX, poly[i].y, -poly[i].x));
                uvs.Add(new Vector2(u, v));
            }
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                faceTris.Add(frontCenterIdx);
                if (faceEast)
                {
                    faceTris.Add(frontRingStart + i);
                    faceTris.Add(frontRingStart + next);
                }
                else
                {
                    faceTris.Add(frontRingStart + next);
                    faceTris.Add(frontRingStart + i);
                }
            }

            // Painted black back face
            int backCenterIdx = verts.Count;
            verts.Add(new Vector3(backX, 0f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int backRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(backX, poly[i].y, -poly[i].x));
                uvs.Add(new Vector2(0.5f, 0.5f));
            }
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                edgeTris.Add(backCenterIdx);
                if (faceEast)
                {
                    edgeTris.Add(backRingStart + next);
                    edgeTris.Add(backRingStart + i);
                }
                else
                {
                    edgeTris.Add(backRingStart + i);
                    edgeTris.Add(backRingStart + next);
                }
            }

            // Painted black side edge strip (outward normals)
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int s = verts.Count;
                verts.Add(new Vector3(-halfT, poly[i].y, -poly[i].x));
                verts.Add(new Vector3(-halfT, poly[next].y, -poly[next].x));
                verts.Add(new Vector3(+halfT, poly[next].y, -poly[next].x));
                verts.Add(new Vector3(+halfT, poly[i].y, -poly[i].x));
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                edgeTris.Add(s); edgeTris.Add(s + 1); edgeTris.Add(s + 2);
                edgeTris.Add(s); edgeTris.Add(s + 2); edgeTris.Add(s + 3);
            }

            Mesh mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(faceTris, 0);
            mesh.SetTriangles(edgeTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existingMesh != null)
            {
                EditorUtility.CopySerialized(mesh, existingMesh);
                EditorUtility.SetDirty(existingMesh);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existingMesh;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static List<Vector2> BuildShapePolygon2D(SignShape shape, float w, float h)
        {
            float hw = w * 0.5f, hh = h * 0.5f;
            var pts = new List<Vector2>();
            switch (shape)
            {
                case SignShape.HorizontalOval:
                    for (int i = 0; i < 28; i++)
                    {
                        float a = (i / 28f) * Mathf.PI * 2f;
                        pts.Add(new Vector2(Mathf.Cos(a) * hw, Mathf.Sin(a) * hh));
                    }
                    break;
                case SignShape.RoundedRect:
                case SignShape.RusticRect:
                    float r = shape == SignShape.RoundedRect ? Mathf.Min(hw, hh) * 0.22f : 0.01f;
                    AddRoundedRect(pts, hw, hh, r);
                    break;
                case SignShape.RoundedRightPlank:
                    pts.Add(new Vector2(-hw, -hh));
                    pts.Add(new Vector2(hw - hh * 0.45f, -hh));
                    pts.Add(new Vector2(hw, -hh * 0.55f));
                    pts.Add(new Vector2(hw, hh * 0.55f));
                    pts.Add(new Vector2(hw - hh * 0.45f, hh));
                    pts.Add(new Vector2(-hw, hh));
                    break;
                case SignShape.SimpleArrowRight:
                case SignShape.TallPentagonRight:
                    float tip = shape == SignShape.TallPentagonRight ? w * 0.24f : w * 0.17f;
                    pts.Add(new Vector2(-hw, -hh));
                    pts.Add(new Vector2(hw - tip, -hh));
                    pts.Add(new Vector2(hw, 0f));
                    pts.Add(new Vector2(hw - tip, hh));
                    pts.Add(new Vector2(-hw, hh));
                    break;
                case SignShape.SimpleArrowLeft:
                    float tipL = w * 0.17f;
                    pts.Add(new Vector2(-hw, 0f));
                    pts.Add(new Vector2(-hw + tipL, -hh));
                    pts.Add(new Vector2(hw, -hh));
                    pts.Add(new Vector2(hw, hh));
                    pts.Add(new Vector2(-hw + tipL, hh));
                    break;
                case SignShape.SwallowtailArrowRight:
                    float tipS = w * 0.16f, notchS = w * 0.10f;
                    pts.Add(new Vector2(-hw, -hh));
                    pts.Add(new Vector2(hw - tipS, -hh));
                    pts.Add(new Vector2(hw, 0f));
                    pts.Add(new Vector2(hw - tipS, hh));
                    pts.Add(new Vector2(-hw, hh));
                    pts.Add(new Vector2(-hw + notchS, 0f));
                    break;
                case SignShape.SwallowtailArrowLeft:
                    float tipSL = w * 0.16f, notchSL = w * 0.10f;
                    pts.Add(new Vector2(-hw, 0f));
                    pts.Add(new Vector2(-hw + tipSL, -hh));
                    pts.Add(new Vector2(hw, -hh));
                    pts.Add(new Vector2(hw - notchSL, 0f));
                    pts.Add(new Vector2(hw, hh));
                    pts.Add(new Vector2(-hw + tipSL, hh));
                    break;
                case SignShape.ClassicWideArrowRight:
                case SignShape.ClassicWideSwallowtailRight:
                    float headLen = w * 0.26f;
                    float shaftH = hh * 0.72f;
                    pts.Add(new Vector2(-hw, -shaftH));
                    pts.Add(new Vector2(hw - headLen, -shaftH));
                    pts.Add(new Vector2(hw - headLen, -hh));
                    pts.Add(new Vector2(hw, 0f));
                    pts.Add(new Vector2(hw - headLen, hh));
                    pts.Add(new Vector2(hw - headLen, shaftH));
                    pts.Add(new Vector2(-hw, shaftH));
                    if (shape == SignShape.ClassicWideSwallowtailRight)
                        pts.Add(new Vector2(-hw + w * 0.09f, 0f));
                    break;
            }
            return pts;
        }

        private static void AddRoundedRect(List<Vector2> pts, float hw, float hh, float r)
        {
            Vector2[] centers = {
                new Vector2(hw - r, -hh + r),
                new Vector2(hw - r, hh - r),
                new Vector2(-hw + r, hh - r),
                new Vector2(-hw + r, -hh + r)
            };
            float[] startDeg = { -90f, 0f, 90f, 180f };
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= 4; s++)
                {
                    float rad = (startDeg[c] + s * 22.5f) * Mathf.Deg2Rad;
                    pts.Add(centers[c] + new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r));
                }
            }
        }

        private static void GenerateSignTextures(SignSpec spec, string albedoAsset, string emissionAsset)
        {
            const int tw = 512;
            const int th = 224;
            GColor woodCol = ColorTranslator.FromHtml(spec.hexWood);
            GColor inkCol = ColorTranslator.FromHtml(spec.hexInk);
            GColor glowCol = ColorTranslator.FromHtml(spec.hexGlow);

            string albedoFull = Path.GetFullPath(Path.Combine(Application.dataPath, "..", albedoAsset));
            string emissionFull = Path.GetFullPath(Path.Combine(Application.dataPath, "..", emissionAsset));

            using (Bitmap bmpAlb = new Bitmap(tw, th, PixelFormat.Format24bppRgb))
            using (Bitmap bmpEm = new Bitmap(tw, th, PixelFormat.Format24bppRgb))
            using (System.Drawing.Graphics gAlb = System.Drawing.Graphics.FromImage(bmpAlb))
            using (System.Drawing.Graphics gEm = System.Drawing.Graphics.FromImage(bmpEm))
            {
                gAlb.SmoothingMode = SmoothingMode.AntiAlias;
                gAlb.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                gEm.SmoothingMode = SmoothingMode.AntiAlias;
                gEm.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                // Wood grain background on Albedo; pure black on Emission
                gAlb.Clear(woodCol);
                gEm.Clear(GColor.Black);

                var rng = new System.Random(spec.id.GetHashCode());
                for (int y = 0; y < th; y += 2)
                {
                    int delta = rng.Next(-14, 15);
                    int r = Mathf.Clamp(woodCol.R + delta, 0, 255);
                    int g = Mathf.Clamp(woodCol.G + delta, 0, 255);
                    int b = Mathf.Clamp(woodCol.B + delta, 0, 255);
                    using (var pen = new Pen(GColor.FromArgb(r, g, b), 2f))
                    {
                        gAlb.DrawLine(pen, 0, y, tw, y);
                    }
                }
                // Subtle weathered edge darkening
                using (var borderPen = new Pen(GColor.FromArgb(55, 0, 0, 0), 8f))
                {
                    gAlb.DrawRectangle(borderPen, 4, 4, tw - 8, th - 8);
                }

                // Symmetric horizontal padding so a single texture pair works cleanly on both SideW and mirrored-UV SideE.
                float padX = (spec.shape == SignShape.RoundedRect || spec.shape == SignShape.RusticRect || spec.shape == SignShape.HorizontalOval)
                    ? 42f
                    : 76f;
                RectangleF textRect = new RectangleF(padX, 22f, tw - padX * 2f, th - 44f);

                if (spec.isLaX)
                {
                    // Iconic "La X" monument plaque centered symmetrically for double-sided rendering
                    using (var fLa = new GFont("Georgia", 46f, GFontStyle.Bold | GFontStyle.Italic, GraphicsUnit.Pixel))
                    using (var fX = new GFont("Arial", 148f, GFontStyle.Bold, GraphicsUnit.Pixel))
                    using (var brLa = new SolidBrush(GColor.FromArgb(24, 24, 26)))
                    using (var brX = new SolidBrush(GColor.FromArgb(196, 22, 26)))
                    using (var brEmLa = new SolidBrush(GColor.FromArgb(180, 225, 225, 230)))
                    using (var brEmX = new SolidBrush(glowCol))
                    {
                        gAlb.DrawString("La", fLa, brLa, new PointF(146f, 76f));
                        gAlb.DrawString("X", fX, brX, new PointF(222f, 24f));
                        gEm.DrawString("La", fLa, brEmLa, new PointF(146f, 76f));
                        gEm.DrawString("X", fX, brEmX, new PointF(222f, 24f));
                    }
                }
                else if (string.IsNullOrEmpty(spec.line2))
                {
                    DrawFittedText(gAlb, gEm, spec.line1, spec.fontFamily, spec.fontStyle, textRect, inkCol, glowCol, maxSize: 82f);
                }
                else
                {
                    float topSplit = spec.line1.Length > spec.line2.Length ? 0.50f : 0.40f;
                    RectangleF r1 = new RectangleF(textRect.X, textRect.Y, textRect.Width, textRect.Height * topSplit);
                    RectangleF r2 = new RectangleF(textRect.X, textRect.Y + textRect.Height * topSplit, textRect.Width, textRect.Height * (1f - topSplit));
                    DrawFittedText(gAlb, gEm, spec.line1, spec.fontFamily, spec.fontStyle, r1, inkCol, glowCol, maxSize: 54f);
                    DrawFittedText(gAlb, gEm, spec.line2, spec.fontFamily, spec.fontStyle, r2, inkCol, glowCol, maxSize: 72f);
                }

                bmpAlb.Save(albedoFull, ImageFormat.Png);
                bmpEm.Save(emissionFull, ImageFormat.Png);
            }
        }

        private static void DrawFittedText(
            System.Drawing.Graphics gAlb,
            System.Drawing.Graphics gEm,
            string text,
            string family,
            GFontStyle style,
            RectangleF rect,
            GColor inkCol,
            GColor glowCol,
            float maxSize)
        {
            float size = maxSize;
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                while (size >= 12f)
                {
                    using (var testFont = new GFont(family, size, style, GraphicsUnit.Pixel))
                    {
                        SizeF measured = gAlb.MeasureString(text, testFont, 10000, fmt);
                        if (measured.Width <= rect.Width * 0.88f && measured.Height <= rect.Height * 0.92f)
                        {
                            using (var brShadow = new SolidBrush(GColor.FromArgb(140, 0, 0, 0)))
                            using (var brInk = new SolidBrush(inkCol))
                            using (var brGlow = new SolidBrush(glowCol))
                            {
                                RectangleF shadowRect = new RectangleF(rect.X + 2f, rect.Y + 2f, rect.Width, rect.Height);
                                gAlb.DrawString(text, testFont, brShadow, shadowRect, fmt);
                                gAlb.DrawString(text, testFont, brInk, rect, fmt);
                                gEm.DrawString(text, testFont, brGlow, rect, fmt);
                            }
                            return;
                        }
                    }
                    size -= 2f;
                }
            }
        }

        private static void ConfigureTextureImporter(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }

        private static Material CreateOrUpdateMat(string assetPath, UColor baseColor, float smoothness, float metallic, Texture2D albedo, Texture2D emission)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            mat.shader = urpLit;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (emission != null)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emission);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new UColor(0.55f, 0.55f, 0.55f, 1f));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolders()
        {
            string[] dirs = { TextureFolder, MaterialFolder, MeshFolder };
            foreach (string d in dirs)
            {
                string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", d));
                Directory.CreateDirectory(full);
            }
            AssetDatabase.Refresh();
        }
    }
}
#endif
