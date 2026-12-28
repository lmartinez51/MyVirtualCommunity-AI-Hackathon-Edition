using System;
using System.Collections.Generic;
using System.Text;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Self-contained ISO/IEC 18004 QR Code encoder (Byte mode, Error Correction Level M, Versions 1-6).
    /// Produces a square boolean matrix indexed as [row, col] with row 0 at top and col 0 at left,
    /// where true = dark module and false = light module.
    /// </summary>
    public static class QrCodeEncoder
    {
        private readonly struct VersionSpec
        {
            public readonly int Version;
            public readonly int TotalDataCodewords;
            public readonly int EcCodewordsPerBlock;
            public readonly int NumBlocks;
            public readonly int[] AlignCenters;

            public VersionSpec(int version, int totalDataCodewords, int ecCodewordsPerBlock, int numBlocks, int[] alignCenters)
            {
                Version = version;
                TotalDataCodewords = totalDataCodewords;
                EcCodewordsPerBlock = ecCodewordsPerBlock;
                NumBlocks = numBlocks;
                AlignCenters = alignCenters;
            }
        }

        // ISO/IEC 18004 Table 9 — Error Correction Level M (Versions 1..6)
        private static readonly VersionSpec[] LevelMSpecs =
        {
            new VersionSpec(1, 16, 10, 1, Array.Empty<int>()),
            new VersionSpec(2, 28, 16, 1, new[] { 6, 18 }),
            new VersionSpec(3, 44, 26, 1, new[] { 6, 22 }),
            new VersionSpec(4, 64, 18, 2, new[] { 6, 26 }),
            new VersionSpec(5, 86, 24, 2, new[] { 6, 30 }),
            new VersionSpec(6, 108, 16, 4, new[] { 6, 34 }),
        };

        private static readonly int[] ExpTable = new int[512];
        private static readonly int[] LogTable = new int[256];

        static QrCodeEncoder()
        {
            int x = 1;
            for (int i = 0; i < 255; i++)
            {
                ExpTable[i] = x;
                LogTable[x] = i;
                x <<= 1;
                if ((x & 0x100) != 0)
                    x ^= 0x11D;
            }
            for (int i = 255; i < 512; i++)
            {
                ExpTable[i] = ExpTable[i - 255];
            }
        }

        public static bool[,] EncodeByteModeLevelM(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            byte[] payload = Encoding.UTF8.GetBytes(text);

            // Find smallest version V1..V6 that fits 4-bit mode + 8-bit count + payload
            VersionSpec spec = default;
            bool found = false;
            int requiredDataBytes = 2 + payload.Length; // 4+8 bits = 12 bits + payload*8, ceil(/8) = 2 + payload
            foreach (var candidate in LevelMSpecs)
            {
                if (requiredDataBytes <= candidate.TotalDataCodewords)
                {
                    spec = candidate;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                throw new ArgumentException($"QR payload too long ({payload.Length} bytes) for Versions 1-6 Level M.");
            }

            byte[] dataCodewords = BuildDataCodewords(payload, spec.TotalDataCodewords);
            byte[] finalCodewords = BuildInterleavedCodewords(dataCodewords, spec);

            int size = spec.Version * 4 + 17;
            bool[,] baseMatrix = new bool[size, size];
            bool[,] isFunction = new bool[size, size];

            PlaceFinderPattern(baseMatrix, isFunction, 0, 0);
            PlaceFinderPattern(baseMatrix, isFunction, 0, size - 7);
            PlaceFinderPattern(baseMatrix, isFunction, size - 7, 0);
            PlaceTimingPatterns(baseMatrix, isFunction, size);
            PlaceAlignmentPatterns(baseMatrix, isFunction, spec.AlignCenters, size);
            ReserveFormatInfo(isFunction, size);

            // Fixed dark module (ISO/IEC 18004 Section 7.9)
            baseMatrix[4 * spec.Version + 9, 8] = true;
            isFunction[4 * spec.Version + 9, 8] = true;

            PlaceDataBits(baseMatrix, isFunction, finalCodewords, size);

            int bestMask = 0;
            int bestPenalty = int.MaxValue;
            bool[,] bestMatrix = null;

            for (int mask = 0; mask < 8; mask++)
            {
                bool[,] trial = (bool[,])baseMatrix.Clone();
                ApplyMask(trial, isFunction, mask, size);
                PlaceFormatInfo(trial, mask, size);
                int penalty = ComputePenaltyScore(trial, size);
                if (penalty < bestPenalty)
                {
                    bestPenalty = penalty;
                    bestMask = mask;
                    bestMatrix = trial;
                }
            }

            return bestMatrix;
        }

        private static byte[] BuildDataCodewords(byte[] payload, int totalDataCodewords)
        {
            var bits = new List<bool>(totalDataCodewords * 8);
            // Byte mode indicator: 0100
            AppendBits(bits, 0b0100, 4);
            // Character count (8-bit for Versions 1-9)
            AppendBits(bits, payload.Length, 8);
            // UTF-8 payload bytes
            foreach (byte b in payload)
            {
                AppendBits(bits, b, 8);
            }

            int totalBits = totalDataCodewords * 8;
            // Terminator: up to 4 zero bits
            int terminator = Math.Min(4, totalBits - bits.Count);
            AppendBits(bits, 0, terminator);

            // Pad to byte boundary
            while ((bits.Count % 8) != 0)
            {
                bits.Add(false);
            }

            byte[] codewords = new byte[totalDataCodewords];
            int idx = 0;
            for (int i = 0; i < bits.Count; i += 8)
            {
                int val = 0;
                for (int b = 0; b < 8; b++)
                {
                    val = (val << 1) | (bits[i + b] ? 1 : 0);
                }
                codewords[idx++] = (byte)val;
            }

            bool alt = false;
            while (idx < totalDataCodewords)
            {
                codewords[idx++] = alt ? (byte)0x11 : (byte)0xEC;
                alt = !alt;
            }

            return codewords;
        }

        private static void AppendBits(List<bool> bits, int value, int bitCount)
        {
            for (int i = bitCount - 1; i >= 0; i--)
            {
                bits.Add(((value >> i) & 1) != 0);
            }
        }

        private static byte[] BuildInterleavedCodewords(byte[] dataCodewords, VersionSpec spec)
        {
            int blockDataLen = spec.TotalDataCodewords / spec.NumBlocks;
            int ecLen = spec.EcCodewordsPerBlock;
            int[][] dataBlocks = new int[spec.NumBlocks][];
            int[][] ecBlocks = new int[spec.NumBlocks][];
            int[] gen = BuildRsGenerator(ecLen);

            int offset = 0;
            for (int b = 0; b < spec.NumBlocks; b++)
            {
                int[] block = new int[blockDataLen];
                for (int i = 0; i < blockDataLen; i++)
                {
                    block[i] = dataCodewords[offset++];
                }
                dataBlocks[b] = block;
                ecBlocks[b] = ComputeRsRemainder(block, gen, ecLen);
            }

            byte[] result = new byte[spec.TotalDataCodewords + spec.NumBlocks * ecLen];
            int outIdx = 0;
            for (int i = 0; i < blockDataLen; i++)
            {
                for (int b = 0; b < spec.NumBlocks; b++)
                {
                    result[outIdx++] = (byte)dataBlocks[b][i];
                }
            }
            for (int i = 0; i < ecLen; i++)
            {
                for (int b = 0; b < spec.NumBlocks; b++)
                {
                    result[outIdx++] = (byte)ecBlocks[b][i];
                }
            }
            return result;
        }

        private static int GfMul(int a, int b)
        {
            if (a == 0 || b == 0) return 0;
            return ExpTable[LogTable[a] + LogTable[b]];
        }

        private static int[] BuildRsGenerator(int ecLen)
        {
            int[] gen = new int[ecLen + 1];
            gen[0] = 1;
            int deg = 0;
            for (int i = 0; i < ecLen; i++)
            {
                int factor = ExpTable[i];
                int[] next = new int[deg + 2];
                for (int j = 0; j <= deg; j++)
                {
                    next[j] ^= gen[j];
                    next[j + 1] ^= GfMul(gen[j], factor);
                }
                gen = next;
                deg++;
            }
            return gen;
        }

        private static int[] ComputeRsRemainder(int[] data, int[] gen, int ecLen)
        {
            int[] rem = new int[ecLen];
            for (int i = 0; i < data.Length; i++)
            {
                int coef = data[i] ^ rem[0];
                Array.Copy(rem, 1, rem, 0, ecLen - 1);
                rem[ecLen - 1] = 0;
                if (coef != 0)
                {
                    for (int j = 0; j < ecLen; j++)
                    {
                        rem[j] ^= GfMul(gen[j + 1], coef);
                    }
                }
            }
            return rem;
        }

        private static void PlaceFinderPattern(bool[,] matrix, bool[,] isFunction, int topRow, int leftCol)
        {
            int size = matrix.GetLength(0);
            for (int dr = -1; dr <= 7; dr++)
            {
                for (int dc = -1; dc <= 7; dc++)
                {
                    int r = topRow + dr;
                    int c = leftCol + dc;
                    if (r < 0 || r >= size || c < 0 || c >= size) continue;

                    bool dark = false;
                    if (dr >= 0 && dr <= 6 && dc >= 0 && dc <= 6)
                    {
                        bool onOuter = dr == 0 || dr == 6 || dc == 0 || dc == 6;
                        bool inInner = dr >= 2 && dr <= 4 && dc >= 2 && dc <= 4;
                        dark = onOuter || inInner;
                    }
                    matrix[r, c] = dark;
                    isFunction[r, c] = true;
                }
            }
        }

        private static void PlaceTimingPatterns(bool[,] matrix, bool[,] isFunction, int size)
        {
            for (int i = 8; i < size - 8; i++)
            {
                bool dark = (i % 2) == 0;
                if (!isFunction[6, i])
                {
                    matrix[6, i] = dark;
                    isFunction[6, i] = true;
                }
                if (!isFunction[i, 6])
                {
                    matrix[i, 6] = dark;
                    isFunction[i, 6] = true;
                }
            }
        }

        private static void PlaceAlignmentPatterns(bool[,] matrix, bool[,] isFunction, int[] centers, int size)
        {
            foreach (int rCenter in centers)
            {
                foreach (int cCenter in centers)
                {
                    // Skip corners occupied by finder patterns
                    if ((rCenter < 9 && cCenter < 9) ||
                        (rCenter < 9 && cCenter >= size - 8) ||
                        (rCenter >= size - 8 && cCenter < 9))
                    {
                        continue;
                    }

                    for (int dr = -2; dr <= 2; dr++)
                    {
                        for (int dc = -2; dc <= 2; dc++)
                        {
                            int r = rCenter + dr;
                            int c = cCenter + dc;
                            int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                            matrix[r, c] = dist != 1;
                            isFunction[r, c] = true;
                        }
                    }
                }
            }
        }

        private static void ReserveFormatInfo(bool[,] isFunction, int size)
        {
            // Around top-left finder
            for (int i = 0; i <= 8; i++)
            {
                if (i != 6)
                {
                    isFunction[8, i] = true;
                    isFunction[i, 8] = true;
                }
            }
            // Top-right horizontal strip
            for (int c = size - 8; c < size; c++)
            {
                isFunction[8, c] = true;
            }
            // Bottom-left vertical strip
            for (int r = size - 7; r < size; r++)
            {
                isFunction[r, 8] = true;
            }
        }

        private static void PlaceDataBits(bool[,] matrix, bool[,] isFunction, byte[] codewords, int size)
        {
            int totalBits = codewords.Length * 8;
            int bitIdx = 0;
            bool upward = true;

            for (int rightCol = size - 1; rightCol > 0; rightCol -= 2)
            {
                if (rightCol == 6) rightCol--; // Skip vertical timing column

                for (int step = 0; step < size; step++)
                {
                    int r = upward ? (size - 1 - step) : step;
                    for (int dc = 0; dc < 2; dc++)
                    {
                        int c = rightCol - dc;
                        if (isFunction[r, c]) continue;

                        bool bit = false;
                        if (bitIdx < totalBits)
                        {
                            int byteIdx = bitIdx >> 3;
                            int shift = 7 - (bitIdx & 7);
                            bit = ((codewords[byteIdx] >> shift) & 1) != 0;
                            bitIdx++;
                        }
                        matrix[r, c] = bit;
                    }
                }
                upward = !upward;
            }
        }

        private static void ApplyMask(bool[,] matrix, bool[,] isFunction, int mask, int size)
        {
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    if (isFunction[r, c]) continue;
                    bool flip;
                    switch (mask)
                    {
                        case 0: flip = ((r + c) % 2) == 0; break;
                        case 1: flip = (r % 2) == 0; break;
                        case 2: flip = (c % 3) == 0; break;
                        case 3: flip = ((r + c) % 3) == 0; break;
                        case 4: flip = (((r / 2) + (c / 3)) % 2) == 0; break;
                        case 5: flip = (((r * c) % 2) + ((r * c) % 3)) == 0; break;
                        case 6: flip = ((((r * c) % 2) + ((r * c) % 3)) % 2) == 0; break;
                        default: flip = ((((r + c) % 2) + ((r * c) % 3)) % 2) == 0; break;
                    }
                    if (flip) matrix[r, c] = !matrix[r, c];
                }
            }
        }

        private static void PlaceFormatInfo(bool[,] matrix, int mask, int size)
        {
            // Error correction level M = 00 (2 bits) + 3-bit mask
            int data = (0 << 3) | mask;
            int rem = data << 10;
            for (int i = 14; i >= 10; i--)
            {
                if (((rem >> i) & 1) != 0)
                {
                    rem ^= 0x537 << (i - 10);
                }
            }
            int bits = ((data << 10) | rem) ^ 0x5412;

            bool Bit(int idx) => ((bits >> idx) & 1) != 0;

            // First copy (around top-left finder)
            matrix[8, 0] = Bit(14);
            matrix[8, 1] = Bit(13);
            matrix[8, 2] = Bit(12);
            matrix[8, 3] = Bit(11);
            matrix[8, 4] = Bit(10);
            matrix[8, 5] = Bit(9);
            matrix[8, 7] = Bit(8);
            matrix[8, 8] = Bit(7);
            matrix[7, 8] = Bit(6);
            matrix[5, 8] = Bit(5);
            matrix[4, 8] = Bit(4);
            matrix[3, 8] = Bit(3);
            matrix[2, 8] = Bit(2);
            matrix[1, 8] = Bit(1);
            matrix[0, 8] = Bit(0);

            // Second copy (split bottom-left vertical & top-right horizontal)
            for (int i = 0; i < 7; i++)
            {
                matrix[size - 1 - i, 8] = Bit(14 - i);
            }
            for (int i = 0; i < 8; i++)
            {
                matrix[8, size - 8 + i] = Bit(7 - i);
            }
        }

        private static int ComputePenaltyScore(bool[,] m, int size)
        {
            int penalty = 0;

            // Rule 1: runs of 5+ same-color modules in rows & columns
            for (int r = 0; r < size; r++)
            {
                int run = 1;
                for (int c = 1; c < size; c++)
                {
                    if (m[r, c] == m[r, c - 1])
                    {
                        run++;
                        if (run == 5) penalty += 3;
                        else if (run > 5) penalty += 1;
                    }
                    else run = 1;
                }
            }
            for (int c = 0; c < size; c++)
            {
                int run = 1;
                for (int r = 1; r < size; r++)
                {
                    if (m[r, c] == m[r - 1, c])
                    {
                        run++;
                        if (run == 5) penalty += 3;
                        else if (run > 5) penalty += 1;
                    }
                    else run = 1;
                }
            }

            // Rule 2: 2x2 blocks of same color
            for (int r = 0; r < size - 1; r++)
            {
                for (int c = 0; c < size - 1; c++)
                {
                    bool v = m[r, c];
                    if (v == m[r, c + 1] && v == m[r + 1, c] && v == m[r + 1, c + 1])
                    {
                        penalty += 3;
                    }
                }
            }

            // Rule 3: finder-like 1:1:3:1:1 patterns with 4 light modules on either side
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c <= size - 11; c++)
                {
                    if (MatchesFinderPenalty(m, r, c, 0, 1)) penalty += 40;
                }
            }
            for (int c = 0; c < size; c++)
            {
                for (int r = 0; r <= size - 11; r++)
                {
                    if (MatchesFinderPenalty(m, r, c, 1, 0)) penalty += 40;
                }
            }

            // Rule 4: dark module ratio deviation from 50%
            int darkCount = 0;
            for (int r = 0; r < size; r++)
                for (int c = 0; c < size; c++)
                    if (m[r, c]) darkCount++;
            int total = size * size;
            int pct = (darkCount * 100) / total;
            int prev5 = Math.Abs(pct - (pct % 5) - 50) / 5;
            int next5 = Math.Abs(pct + (5 - (pct % 5)) - 50) / 5;
            penalty += Math.Min(prev5, next5) * 10;

            return penalty;
        }

        private static bool MatchesFinderPenalty(bool[,] m, int r, int c, int dr, int dc)
        {
            bool P(int i) => m[r + i * dr, c + i * dc];
            bool p1 = P(0) && !P(1) && P(2) && P(3) && P(4) && !P(5) && P(6) && !P(7) && !P(8) && !P(9) && !P(10);
            bool p2 = !P(0) && !P(1) && !P(2) && !P(3) && P(4) && !P(5) && P(6) && P(7) && P(8) && !P(9) && P(10);
            return p1 || p2;
        }
    }
}
