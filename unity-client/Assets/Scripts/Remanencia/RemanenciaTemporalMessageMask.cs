using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Procedural Point-filtered bold block bitmap mask generator ported from ORE-03.
    /// Supports arbitrary short uppercase alphanumeric/punctuation payloads (e.g. "111-B", "102", "GET OUT").
    /// </summary>
    public static class RemanenciaTemporalMessageMask
    {
        public const int TextureSize = 512;

        private static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['0'] = new[] { ".###.", "##.##", "##.##", "##.##", "##.##", "##.##", ".###." },
            ['1'] = new[] { "..##.", ".###.", "..##.", "..##.", "..##.", "..##.", ".####" },
            ['2'] = new[] { ".###.", "##.##", "...##", "..##.", ".##..", "##...", "#####" },
            ['3'] = new[] { "####.", "...##", "...##", ".###.", "...##", "...##", "####." },
            ['4'] = new[] { "##.##", "##.##", "##.##", "#####", "...##", "...##", "...##" },
            ['5'] = new[] { "#####", "##...", "####.", "...##", "...##", "##.##", ".###." },
            ['6'] = new[] { ".###.", "##...", "####.", "##.##", "##.##", "##.##", ".###." },
            ['7'] = new[] { "#####", "...##", "..##.", "..##.", ".##..", ".##..", ".##.." },
            ['8'] = new[] { ".###.", "##.##", "##.##", ".###.", "##.##", "##.##", ".###." },
            ['9'] = new[] { ".###.", "##.##", "##.##", ".####", "...##", "..##.", ".###." },
            ['A'] = new[] { ".###.", "##.##", "##.##", "#####", "##.##", "##.##", "##.##" },
            ['B'] = new[] { "####.", "##.##", "##.##", "####.", "##.##", "##.##", "####." },
            ['C'] = new[] { ".###.", "##.##", "##...", "##...", "##...", "##.##", ".###." },
            ['D'] = new[] { "####.", "##.##", "##.##", "##.##", "##.##", "##.##", "####." },
            ['E'] = new[] { "#####", "##...", "##...", "####.", "##...", "##...", "#####" },
            ['F'] = new[] { "#####", "##...", "##...", "####.", "##...", "##...", "##..." },
            ['G'] = new[] { ".###.", "##...", "##...", "##.##", "##.##", "##.##", ".###." },
            ['H'] = new[] { "##.##", "##.##", "##.##", "#####", "##.##", "##.##", "##.##" },
            ['I'] = new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['L'] = new[] { "##...", "##...", "##...", "##...", "##...", "##...", "#####" },
            ['N'] = new[] { "##.##", "###.#", "#####", "##.##", "##.##", "##.##", "##.##" },
            ['O'] = new[] { ".###.", "##.##", "##.##", "##.##", "##.##", "##.##", ".###." },
            ['R'] = new[] { "####.", "##.##", "##.##", "####.", "##.#.", "##.##", "##.##" },
            ['S'] = new[] { ".####", "##...", ".###.", "...##", "...##", "##.##", ".###." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "##.##", "##.##", "##.##", "##.##", "##.##", "##.##", ".###." },
            ['-'] = new[] { ".....", ".....", "#####", "#####", ".....", ".....", "....." },
            [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." }
        };

        public static Texture2D CreateMessageTexture(string messagePayload)
        {
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, true);
            tex.name = "Remanencia_TemporalRevealMask";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;

            var pixels = new Color[TextureSize * TextureSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.black;

            string text = string.IsNullOrWhiteSpace(messagePayload)
                ? string.Empty
                : messagePayload.Trim().ToUpperInvariant();

            if (text.Length > 0)
            {
                int charCount = text.Length;
                int spacing = Mathf.Clamp(18 - charCount, 6, 14);
                int maxTotalW = TextureSize - 64;
                int cellW = Mathf.Clamp((maxTotalW - (charCount - 1) * spacing) / (charCount * 5), 6, 18);
                int cellH = Mathf.Clamp(Mathf.RoundToInt(cellW * 1.45f), 10, 26);

                int glyphW = 5 * cellW;
                int glyphH = 7 * cellH;
                int totalW = charCount * glyphW + (charCount - 1) * spacing;
                int startX = (TextureSize - totalW) / 2;
                int startY = (TextureSize - glyphH) / 2;

                for (int i = 0; i < charCount; i++)
                {
                    if (!Glyphs.TryGetValue(text[i], out string[] rows))
                    {
                        rows = Glyphs[' '];
                    }

                    int gx = startX + i * (glyphW + spacing);
                    for (int r = 0; r < rows.Length; r++)
                    {
                        int py = startY + (rows.Length - 1 - r) * cellH;
                        string line = rows[r];
                        for (int c = 0; c < line.Length; c++)
                        {
                            if (line[c] == '#')
                            {
                                int px = gx + c * cellW;
                                FillRect(pixels, TextureSize, px, py, px + cellW - 1, py + cellH - 1);
                            }
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static void FillRect(Color[] pixels, int size, int x0, int y0, int x1, int y1)
        {
            int minX = Mathf.Clamp(Mathf.Min(x0, x1), 0, size - 1);
            int maxX = Mathf.Clamp(Mathf.Max(x0, x1), 0, size - 1);
            int minY = Mathf.Clamp(Mathf.Min(y0, y1), 0, size - 1);
            int maxY = Mathf.Clamp(Mathf.Max(y0, y1), 0, size - 1);
            for (int y = minY; y <= maxY; y++)
            {
                int row = y * size;
                for (int x = minX; x <= maxX; x++) pixels[row + x] = Color.white;
            }
        }
    }
}
