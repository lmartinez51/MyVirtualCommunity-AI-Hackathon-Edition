using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Shared diegetic OS taskbar &amp; critical-low-battery system tray visual helper (07.46).
    /// Renders a single cohesive bar reused across the powered-on desktop screen and the
    /// open Camila terminal overlay without touching real OS or hardware battery APIs.
    /// </summary>
    public static class RemanenciaLaptopTaskbarVisual
    {
        public const float TaskbarHeightFraction = 0.082f;
        private const int TexWidth = 640;
        private const int TexHeight = 36;

        private static Texture2D cachedTaskbarTexture;

        private static readonly string[] Glyph5 =
        {
            "11111",
            "10000",
            "11110",
            "00001",
            "00001",
            "10001",
            "01110"
        };

        private static readonly string[] GlyphPercent =
        {
            "11001",
            "11010",
            "00010",
            "00100",
            "01000",
            "01011",
            "10011"
        };

        public static Texture2D GetOrCreateTaskbarTexture()
        {
            if (cachedTaskbarTexture != null)
            {
                return cachedTaskbarTexture;
            }

            var tex = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, mipChain: false)
            {
                name = "Remanencia_Laptop_OsTaskbar_Runtime",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32 bg = new Color32(13, 18, 25, 240);
            Color32 topBorder = new Color32(42, 56, 74, 255);
            Color32 trayChipBg = new Color32(20, 27, 38, 255);
            Color32 iconNeutral = new Color32(186, 200, 216, 255);
            Color32 batteryFrame = new Color32(212, 222, 234, 255);
            Color32 batteryEmptyWell = new Color32(23, 28, 36, 255);
            Color32 batteryRed = new Color32(229, 57, 53, 255);
            Color32 labelRed = new Color32(244, 102, 96, 255);

            var pixels = new Color32[TexWidth * TexHeight];
            for (int y = 0; y < TexHeight; y++)
            {
                Color32 rowColor = y >= TexHeight - 1 ? topBorder : bg;
                int rowOffset = y * TexWidth;
                for (int x = 0; x < TexWidth; x++)
                {
                    pixels[rowOffset + x] = rowColor;
                }
            }

            // Subtle left-side OS dock hint dots (purely generic monochrome chips)
            FillRect(pixels, 16, 13, 10, 10, new Color32(58, 76, 98, 255));
            FillRect(pixels, 32, 13, 10, 10, new Color32(42, 56, 74, 255));

            // Right-side restrained system tray pill backdrop
            FillRect(pixels, 486, 5, 142, 25, trayChipBg);

            // 1. Generic Wi-Fi arcs + dot (centered at x = 505, y = 11)
            DrawWifiIcon(pixels, 505, 11, iconNeutral);

            // 2. Generic speaker icon + waves (around x = 526..542)
            DrawSpeakerIcon(pixels, 526, 11, iconNeutral);

            // 3. Critically low battery icon (x = 552..582, y = 10..25)
            DrawLowBatteryIcon(pixels, 552, 10, batteryFrame, batteryEmptyWell, batteryRed);

            // 4. Crisp "5%" critical percentage indicator beside battery
            DrawBitmapGlyph2x(pixels, 588, 11, Glyph5, labelRed);
            DrawBitmapGlyph2x(pixels, 602, 11, GlyphPercent, labelRed);

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            cachedTaskbarTexture = tex;
            return cachedTaskbarTexture;
        }

        /// <summary>
        /// Creates or returns the world-space taskbar overlay quad mounted flush on the visual bottom
        /// of <paramref name="screenRenderer"/> without any collider or Unity Light.
        /// </summary>
        public static MeshRenderer EnsureWorldSpaceTaskbarOverlay(
            MeshRenderer screenRenderer,
            out Material overlayMaterial)
        {
            overlayMaterial = null;
            if (screenRenderer == null) return null;

            Transform screenTf = screenRenderer.transform;
            Transform existing = screenTf.Find("Laptop_OsTaskbarOverlay");
            GameObject overlayGo;
            if (existing != null)
            {
                overlayGo = existing.gameObject;
            }
            else
            {
                overlayGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                overlayGo.name = "Laptop_OsTaskbarOverlay";
                overlayGo.transform.SetParent(screenTf, false);
                Collider col = overlayGo.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(col);
                    else UnityEngine.Object.DestroyImmediate(col);
                }
            }

            // Account for DisplayScreen's 180 deg Z roll (local +Y points downward in world space)
            bool isInvertedUp = screenTf.up.y < 0f;
            float centerY = isInvertedUp
                ? (0.5f - TaskbarHeightFraction * 0.5f)
                : (-0.5f + TaskbarHeightFraction * 0.5f);

            overlayGo.transform.localPosition = new Vector3(0f, centerY, -0.56f);
            overlayGo.transform.localRotation = isInvertedUp
                ? Quaternion.Euler(0f, 0f, 180f)
                : Quaternion.identity;
            overlayGo.transform.localScale = new Vector3(1f, TaskbarHeightFraction, 1f);

            var mr = overlayGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent") ?? Shader.Find("Standard");
                overlayMaterial = new Material(unlit)
                {
                    name = "Backrooms_LaptopTaskbar_RuntimeInstance"
                };
                ConfigureTransparentUnlitMaterial(overlayMaterial, GetOrCreateTaskbarTexture(), 1f);
                mr.sharedMaterial = overlayMaterial;
            }

            return mr;
        }

        public static void ApplyOverlayBrightness(Material overlayMaterial, float brightness01)
        {
            if (overlayMaterial == null) return;
            float b = Mathf.Clamp01(brightness01);
            Color c = new Color(b, b, b, b);
            if (overlayMaterial.HasProperty("_BaseColor")) overlayMaterial.SetColor("_BaseColor", c);
            if (overlayMaterial.HasProperty("_Color")) overlayMaterial.SetColor("_Color", c);
        }

        private static void ConfigureTransparentUnlitMaterial(Material mat, Texture2D tex, float brightness01)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            ApplyOverlayBrightness(mat, brightness01);
        }

        private static void SetPixelSafe(Color32[] pixels, int x, int y, Color32 color)
        {
            if (x < 0 || x >= TexWidth || y < 0 || y >= TexHeight) return;
            pixels[y * TexWidth + x] = color;
        }

        private static void FillRect(Color32[] pixels, int x, int y, int width, int height, Color32 color)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    SetPixelSafe(pixels, x + dx, y + dy, color);
                }
            }
        }

        private static void DrawWifiIcon(Color32[] pixels, int cx, int baseY, Color32 color)
        {
            FillRect(pixels, cx - 1, baseY, 3, 2, color);
            for (int dx = -8; dx <= 8; dx++)
            {
                for (int dy = 2; dy <= 12; dy++)
                {
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dy >= Mathf.Abs(dx) * 0.72f)
                    {
                        bool onArc =
                            (dist >= 3.6f && dist <= 5.0f) ||
                            (dist >= 6.8f && dist <= 8.2f) ||
                            (dist >= 10.0f && dist <= 11.4f);
                        if (onArc)
                        {
                            SetPixelSafe(pixels, cx + dx, baseY + dy, color);
                        }
                    }
                }
            }
        }

        private static void DrawSpeakerIcon(Color32[] pixels, int x, int baseY, Color32 color)
        {
            FillRect(pixels, x, baseY + 4, 4, 6, color);
            for (int dx = 0; dx < 5; dx++)
            {
                int halfH = 3 + dx;
                FillRect(pixels, x + 4 + dx, baseY + 7 - halfH, 1, halfH * 2, color);
            }
            // Subtle sound waves
            FillRect(pixels, x + 11, baseY + 4, 2, 6, color);
            FillRect(pixels, x + 14, baseY + 2, 2, 10, color);
        }

        private static void DrawLowBatteryIcon(
            Color32[] pixels,
            int x,
            int y,
            Color32 frameColor,
            Color32 wellColor,
            Color32 criticalRed)
        {
            const int w = 28;
            const int h = 15;
            FillRect(pixels, x, y, w, h, frameColor);
            FillRect(pixels, x + 2, y + 2, w - 4, h - 4, wellColor);
            // Critical 5% red fill bar at left inside well
            FillRect(pixels, x + 3, y + 3, 4, h - 6, criticalRed);
            // Battery positive terminal nub
            FillRect(pixels, x + w, y + 4, 3, 7, frameColor);
        }

        private static void DrawBitmapGlyph2x(Color32[] pixels, int x, int y, string[] rowsTopDown, Color32 color)
        {
            int rowCount = rowsTopDown.Length;
            for (int rowIdx = 0; rowIdx < rowCount; rowIdx++)
            {
                string line = rowsTopDown[rowIdx];
                // Texture2D y=0 is bottom; invert rowIdx so top row renders at top
                int py = y + (rowCount - 1 - rowIdx) * 2;
                for (int colIdx = 0; colIdx < line.Length; colIdx++)
                {
                    if (line[colIdx] == '1')
                    {
                        FillRect(pixels, x + colIdx * 2, py, 2, 2, color);
                    }
                }
            }
        }
    }
}
