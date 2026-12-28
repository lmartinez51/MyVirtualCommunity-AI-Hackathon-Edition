using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Semantic comic-book speech bubble style for NPC world bubbles and floating dialogue:
    /// - <see cref="Speech"/>: Rounded comic speech capsule with pointed tail ("pico").
    /// - <see cref="Thought"/>: Rounded comic bubble with 3 escalating thought circles (thinking or mute/inner-thought NPCs).
    /// - <see cref="Shout"/>: Spiky starburst comic burst with integrated pointed tail (shouting NPCs such as El Yuri).
    /// </summary>
    public enum NpcBubbleStyle
    {
        Speech = 0,
        Thought = 1,
        Shout = 2
    }

    /// <summary>
    /// Shared procedural comic-book shout starburst renderer (Day &amp; Night palettes) using an
    /// exact 2D closed-polygon signed distance field (SDF) so spikes, ink outline, drop shadow,
    /// and the integrated speaker tail render razor-sharp at any scale.
    /// </summary>
    public static class NpcComicBubbleRenderer
    {
        public const int ShoutTextureWidth = 384;
        public const int ShoutTextureHeight = 176;

        private static Texture2D _shoutDayTex;
        private static Texture2D _shoutNightTex;
        private static GUIStyle _shoutTitleDayStyle;
        private static GUIStyle _shoutTitleNightStyle;
        private static GUIStyle _shoutBodyDayStyle;
        private static GUIStyle _shoutBodyNightStyle;

        public static Texture2D GetShoutBurstTexture(bool isNight)
        {
            if (isNight)
            {
                if (_shoutNightTex == null) _shoutNightTex = BuildShoutBurstTexture(isNight: true);
                return _shoutNightTex;
            }
            if (_shoutDayTex == null) _shoutDayTex = BuildShoutBurstTexture(isNight: false);
            return _shoutDayTex;
        }

        public static void ClearCache()
        {
            if (_shoutDayTex != null)
            {
                Object.DestroyImmediate(_shoutDayTex);
                _shoutDayTex = null;
            }
            if (_shoutNightTex != null)
            {
                Object.DestroyImmediate(_shoutNightTex);
                _shoutNightTex = null;
            }
            _shoutTitleDayStyle = null;
            _shoutTitleNightStyle = null;
            _shoutBodyDayStyle = null;
            _shoutBodyNightStyle = null;
        }

        /// <summary>
        /// Draws a world-anchored spiky comic shout bubble whose bottom tail points at <paramref name="anchorScreenPos"/>
        /// (in Unity IMGUI coordinates: origin top-left, Y downward).
        /// </summary>
        public static void DrawWorldShoutBurstBubble(
            Vector2 anchorScreenPos,
            string speakerName,
            string shoutText,
            bool isNight,
            float bobOffsetPx = 0f)
        {
            const float bw = 310f;
            const float bh = 142f;

            // Tail tip inside texture sits at u ≈ 182/384 (0.474), v ≈ 10/176 (bottom)
            float tailOffsetX = bw * (182f / ShoutTextureWidth);
            float bx = Mathf.Clamp(anchorScreenPos.x - tailOffsetX, 12f, Screen.width - bw - 12f);
            float by = Mathf.Clamp(anchorScreenPos.y - bh + 2f + bobOffsetPx, 48f, Screen.height - bh - 36f);

            Texture2D burstTex = GetShoutBurstTexture(isNight);
            GUI.DrawTexture(new Rect(bx, by, bw, bh), burstTex, ScaleMode.StretchToFill, true);

            // Safe inner ellipse rect (centered around cy=102 in Y-up texture -> 74/176 from top in Y-down GUI)
            float innerX = bx + bw * 0.21f;
            float innerW = bw * 0.58f;
            float innerCenterY = by + bh * ((ShoutTextureHeight - 102f) / ShoutTextureHeight);

            GUIStyle titleSt = GetTitleStyle(isNight);
            GUIStyle bodySt = GetBodyStyle(isNight);

            GUI.Label(new Rect(innerX, innerCenterY - 26f, innerW, 18f), speakerName ?? "", titleSt);
            GUI.Label(new Rect(innerX, innerCenterY - 8f, innerW, 34f), shoutText ?? "", bodySt);
        }

        private static Texture2D _speechDayTex;
        private static Texture2D _speechNightTex;
        private static GUIStyle _speechTitleDayStyle;
        private static GUIStyle _speechTitleNightStyle;
        private static GUIStyle _speechBodyDayStyle;
        private static GUIStyle _speechBodyNightStyle;

        /// <summary>
        /// Draws a world-anchored rounded comic speech bubble with a pointed downward tail ("pico"),
        /// matching Day (cream/ivory) and Night (dark slate) palettes.
        /// </summary>
        public static void DrawWorldSpeechBubble(
            Vector2 anchorScreenPos,
            string speakerName,
            string messageText,
            bool isNight,
            float bobOffsetPx = 0f,
            float width = 264f,
            float height = 88f)
        {
            float tailOffsetX = width * 0.48f;
            float bx = Mathf.Clamp(anchorScreenPos.x - tailOffsetX, 12f, Screen.width - width - 12f);
            float by = Mathf.Clamp(anchorScreenPos.y - height + 2f + bobOffsetPx, 48f, Screen.height - height - 36f);

            Texture2D tex = GetSpeechBubbleTexture(isNight);
            GUI.DrawTexture(new Rect(bx, by, width, height), tex, ScaleMode.StretchToFill, true);

            GUIStyle titleSt = GetSpeechTitleStyle(isNight);
            GUIStyle bodySt = GetSpeechBodyStyle(isNight);

            float padX = 18f;
            float innerW = width - padX * 2f;
            GUI.Label(new Rect(bx + padX, by + 10f, innerW, 16f), speakerName ?? "", titleSt);
            GUI.Label(new Rect(bx + padX, by + 26f, innerW, height - 48f), messageText ?? "", bodySt);
        }

        private static Texture2D GetSpeechBubbleTexture(bool isNight)
        {
            if (isNight)
            {
                if (_speechNightTex == null) _speechNightTex = BuildRoundedSpeechBubbleTexture(true);
                return _speechNightTex;
            }
            if (_speechDayTex == null) _speechDayTex = BuildRoundedSpeechBubbleTexture(false);
            return _speechDayTex;
        }

        private static Texture2D BuildRoundedSpeechBubbleTexture(bool isNight)
        {
            const int w = 320;
            const int h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color fillColor = isNight ? new Color(0.11f, 0.13f, 0.19f, 0.96f) : new Color(0.99f, 0.97f, 0.92f, 0.97f);
            Color outlineColor = isNight ? new Color(0.88f, 0.91f, 0.97f, 0.95f) : new Color(0.11f, 0.12f, 0.16f, 0.96f);
            Color shadowColor = new Color(0f, 0f, 0f, isNight ? 0.36f : 0.24f);

            // Body rounded-rect centered in Y-up texture (tail sits cleanly at bottom y=4..24)
            float left = 10f, right = w - 14f, bot = 24f, top = h - 8f;
            float radius = 22f;
            Vector2[] tailPoly =
            {
                new Vector2(138f, bot + 8f),
                new Vector2(154f, 5f),
                new Vector2(174f, bot + 8f),
            };

            float SdfCombined(float px, float py)
            {
                float cx = 0.5f * (left + right);
                float cy = 0.5f * (bot + top);
                float hx = 0.5f * (right - left) - radius;
                float hy = 0.5f * (top - bot) - radius;
                float dx = Mathf.Abs(px - cx) - hx;
                float dy = Mathf.Abs(py - cy) - hy;
                float dBox = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                           + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                float dTail = SignedDistancePolygon(px, py, tailPoly);
                return Mathf.Min(dBox, dTail);
            }

            Color[] pixels = new Color[w * h];
            const float stroke = 3.2f;
            for (int y = 0; y < h; y++)
            {
                int rowOffset = y * w;
                for (int x = 0; x < w; x++)
                {
                    float d = SdfCombined(x + 0.5f, y + 0.5f);
                    float dSh = SdfCombined(x + 0.5f - 4f, y + 0.5f + 4f);

                    float fillA = Mathf.Clamp01(0.5f - d);
                    float outerA = Mathf.Clamp01(0.5f - (d - stroke));
                    float shadowA = Mathf.Clamp01(0.5f - dSh) * shadowColor.a;

                    Color fg = Color.Lerp(outlineColor, fillColor, fillA);
                    float fgA = outerA;
                    float outA = fgA + shadowA * (1f - fgA);
                    if (outA < 0.001f)
                    {
                        pixels[rowOffset + x] = Color.clear;
                    }
                    else
                    {
                        Color outRgb = (fg * fgA + shadowColor * shadowA * (1f - fgA)) / outA;
                        pixels[rowOffset + x] = new Color(outRgb.r, outRgb.g, outRgb.b, outA);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static GUIStyle GetSpeechTitleStyle(bool isNight)
        {
            if (isNight)
            {
                if (_speechTitleNightStyle == null)
                {
                    _speechTitleNightStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = new Color(1.0f, 0.56f, 0.78f, 1f) }
                    };
                }
                return _speechTitleNightStyle;
            }
            if (_speechTitleDayStyle == null)
            {
                _speechTitleDayStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.82f, 0.14f, 0.44f, 1f) }
                };
            }
            return _speechTitleDayStyle;
        }

        private static GUIStyle GetSpeechBodyStyle(bool isNight)
        {
            if (isNight)
            {
                if (_speechBodyNightStyle == null)
                {
                    _speechBodyNightStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 13,
                        fontStyle = FontStyle.Bold,
                        wordWrap = true,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = Color.white }
                    };
                }
                return _speechBodyNightStyle;
            }
            if (_speechBodyDayStyle == null)
            {
                _speechBodyDayStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.11f, 0.12f, 0.16f, 1f) }
                };
            }
            return _speechBodyDayStyle;
        }

        /// <summary>
        /// Builds a 384×176 RGBA32 spiky comic shout starburst texture with a crisp drop shadow,
        /// bold ink outline, and an integrated downward speaker tail.
        /// </summary>
        public static Texture2D BuildShoutBurstTexture(bool isNight)
        {
            const int w = ShoutTextureWidth;
            const int h = ShoutTextureHeight;
            const float cx = 192f;
            const float cy = 102f;
            const float rxIn = 128f;
            const float ryIn = 42f;
            const float rxOut = 178f;
            const float ryOut = 66f;
            const int spikeCount = 16;
            const int vertCount = spikeCount * 2;

            // Deterministic hand-drawn variation per spike (no runtime randomness)
            float[] spikeScale =
            {
                1.00f, 1.03f, 0.94f, 1.05f, 0.96f, 1.04f, 0.95f, 1.02f,
                0.98f, 1.04f, 0.95f, 1.03f, 0.94f, 1.05f, 0.96f, 1.02f
            };
            float[] valleyScale =
            {
                1.00f, 0.98f, 1.02f, 0.99f, 1.01f, 0.98f, 1.02f, 0.99f,
                1.00f, 0.98f, 1.02f, 0.99f, 1.01f, 0.98f, 1.02f, 0.99f
            };

            Vector2[] poly = new Vector2[vertCount];
            for (int i = 0; i < vertCount; i++)
            {
                bool isTip = (i % 2) == 0;
                int k = i / 2;
                float angle = -Mathf.PI * 0.5f + (i * (2f * Mathf.PI / vertCount));

                if (i == 0)
                {
                    // Integrated pointed comic tail pointing straight down toward speaker
                    poly[i] = new Vector2(cx - 10f, 10f);
                    continue;
                }

                float s = isTip ? spikeScale[k] : valleyScale[k];
                float rx = (isTip ? rxOut : rxIn) * s;
                float ry = (isTip ? ryOut : ryIn) * s;
                // Slightly widen the base of the tail spike (adjacent valleys) for a confident comic silhouette
                if (i == 1) angle -= 0.03f;
                if (i == vertCount - 1) angle += 0.03f;

                poly[i] = new Vector2(
                    cx + Mathf.Cos(angle) * rx,
                    cy + Mathf.Sin(angle) * ry);
            }

            Color fillColor = isNight
                ? new Color(0.09f, 0.11f, 0.18f, 0.96f)
                : new Color(0.99f, 0.96f, 0.86f, 0.98f);
            Color borderColor = isNight
                ? new Color(0.98f, 0.56f, 0.76f, 0.96f)
                : new Color(0.12f, 0.14f, 0.20f, 0.98f);
            Color shadowColor = isNight
                ? new Color(0.0f, 0.0f, 0.02f, 0.50f)
                : new Color(0.05f, 0.06f, 0.10f, 0.34f);

            const float borderWidth = 4.2f;
            const float shadowOffsetX = 4.0f;
            const float shadowOffsetY = -4.0f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = isNight ? "NpcShoutBurst_Night" : "NpcShoutBurst_Day",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                int rowOffset = y * w;
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float sd = SignedDistancePolygon(px, py, poly);
                    float sdShadow = SignedDistancePolygon(px - shadowOffsetX, py - shadowOffsetY, poly);

                    float shadowA = Mathf.Clamp01(1.2f - sdShadow) * shadowColor.a;
                    float outerA = Mathf.Clamp01(0.85f - sd);
                    float innerBlend = Mathf.Clamp01(0.85f - (sd + borderWidth));

                    Color fg = Color.Lerp(borderColor, fillColor, innerBlend);
                    float fgA = fg.a * outerA;

                    // Standard src-over compositing: foreground burst over offset drop shadow
                    float outA = fgA + shadowA * (1f - fgA);
                    if (outA <= 0.0001f)
                    {
                        pixels[rowOffset + x] = Color.clear;
                    }
                    else
                    {
                        Color outRgb = (fg * fgA + shadowColor * shadowA * (1f - fgA)) / outA;
                        pixels[rowOffset + x] = new Color(outRgb.r, outRgb.g, outRgb.b, outA);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static float SignedDistancePolygon(float px, float py, Vector2[] poly)
        {
            int n = poly.Length;
            float minDistSq = float.MaxValue;
            bool inside = false;

            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = poly[j].x;
                float ay = poly[j].y;
                float bx = poly[i].x;
                float by = poly[i].y;

                // Segment closest point distance
                float ex = bx - ax;
                float ey = by - ay;
                float wx = px - ax;
                float wy = py - ay;
                float lenSq = ex * ex + ey * ey;
                float t = lenSq > 1e-6f ? Mathf.Clamp01((wx * ex + wy * ey) / lenSq) : 0f;
                float dx = wx - ex * t;
                float dy = wy - ey * t;
                float dSq = dx * dx + dy * dy;
                if (dSq < minDistSq) minDistSq = dSq;

                // Ray-casting odd/even rule
                bool cond = ((ay > py) != (by > py)) &&
                            (px < (bx - ax) * (py - ay) / ((by - ay) + 1e-9f) + ax);
                if (cond) inside = !inside;
            }

            float dist = Mathf.Sqrt(minDistSq);
            return inside ? -dist : dist;
        }

        private static GUIStyle GetTitleStyle(bool isNight)
        {
            if (isNight)
            {
                if (_shoutTitleNightStyle == null)
                {
                    _shoutTitleNightStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = new Color(1.0f, 0.64f, 0.82f, 1f) }
                    };
                }
                return _shoutTitleNightStyle;
            }
            if (_shoutTitleDayStyle == null)
            {
                _shoutTitleDayStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.76f, 0.14f, 0.36f, 1f) }
                };
            }
            return _shoutTitleDayStyle;
        }

        private static GUIStyle GetBodyStyle(bool isNight)
        {
            if (isNight)
            {
                if (_shoutBodyNightStyle == null)
                {
                    _shoutBodyNightStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 14,
                        fontStyle = FontStyle.Bold,
                        wordWrap = true,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = Color.white }
                    };
                }
                return _shoutBodyNightStyle;
            }
            if (_shoutBodyDayStyle == null)
            {
                _shoutBodyDayStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.10f, 0.11f, 0.16f, 1f) }
                };
            }
            return _shoutBodyDayStyle;
        }
    }
}
