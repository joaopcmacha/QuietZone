using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace QuietZone
{
    /// <summary>
    /// QR Code model 2 encoder (ISO 18004): versions 1-40, levels L/M/Q/H, one segment per symbol.
    /// Structure follows the public-domain-style reference by Nayuki (MIT); penalty scoring written from the spec.
    /// shortcut: a single segment (numeric, alphanumeric or byte), no kanji or mixed modes, and GS1 separators go
    /// out as byte-mode GS; upgrade when symbol size matters.
    /// </summary>
    internal static class QrEncoder
    {
                private const string AlphanumericChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

        // Index: level (L, M, Q, H), then version (index 0 unused).
        private static readonly int[][] EccPerBlock =
        {
            new[] { 0, 7, 10, 15, 20, 26, 18, 20, 24, 30, 18, 20, 24, 26, 30, 22, 24, 28, 30, 28, 28, 28, 28, 30, 30, 26, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
            new[] { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28 },
            new[] { 0, 13, 22, 18, 26, 18, 24, 18, 22, 20, 24, 28, 26, 24, 20, 30, 24, 28, 28, 26, 30, 28, 30, 30, 30, 30, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
            new[] { 0, 17, 28, 22, 16, 22, 28, 26, 26, 24, 28, 24, 28, 22, 24, 24, 30, 28, 28, 26, 28, 30, 24, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30 },
        };

        private static readonly int[][] BlockCount =
        {
            new[] { 0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 4, 4, 4, 4, 4, 6, 6, 6, 6, 7, 8, 8, 9, 9, 10, 12, 12, 12, 13, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 24, 25 },
            new[] { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49 },
            new[] { 0, 1, 1, 2, 2, 4, 4, 6, 6, 8, 8, 8, 10, 12, 16, 12, 17, 16, 18, 21, 20, 23, 23, 25, 27, 29, 34, 34, 35, 38, 40, 43, 45, 48, 51, 53, 56, 59, 62, 65, 68 },
            new[] { 0, 1, 1, 2, 4, 4, 4, 5, 6, 8, 8, 11, 11, 16, 16, 18, 16, 19, 21, 25, 25, 25, 34, 30, 32, 35, 37, 40, 42, 45, 48, 51, 54, 57, 60, 63, 66, 70, 74, 77, 81 },
        };

        private static readonly int[] FormatLevelBits = { 1, 0, 3, 2 }; // L, M, Q, H

        /// <returns>Dark modules as [row, column], without quiet zone.</returns>
        internal static bool[,] Encode(string text, QrErrorCorrection level, bool gs1)
        {
            // The most that any QR Code holds (digits, 40-L). Here, to refuse a very long text before using memory for it.
            if (text.Length > 7089) throw new Message("QrDataTooLong").InvalidOperation();
            bool ascii = text.All(c => c < 128);
            if (gs1 && !ascii) throw new Message("Gs1QrAsciiOnly").InvalidOperation();

            int mode = text.All(c => c >= '0' && c <= '9') ? 0 : text.All(c => AlphanumericChars.IndexOf(c) >= 0)
                && !(gs1 && text.Contains("%")) ? 1 : 2; // in GS1 alphanumeric mode "%" stands for the separator
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            var payload = new List<bool>();
            int count;
            if (mode == 0)
            {
                count = text.Length;
                for (int i = 0; i < count; i += 3)
                {
                    int n = Math.Min(3, count - i);
                    Append(payload, int.Parse(text.Substring(i, n)), n * 3 + 1);
                }
            }
            else if (mode == 1)
            {
                count = text.Length;
                for (int i = 0; i < count; i += 2)
                {
                    if (i + 1 < count) Append(payload, AlphanumericChars.IndexOf(text[i]) * 45 + AlphanumericChars.IndexOf(text[i + 1]), 11);
                    else Append(payload, AlphanumericChars.IndexOf(text[i]), 6);
                }
            }
            else
            {
                count = bytes.Length;
                foreach (byte b in bytes) Append(payload, b, 8);
            }

            bool eci = mode == 2 && !ascii; // UTF-8 needs ECI 26, the default is ISO 8859-1
            int ecl = (int)level;
            int version = 1;
            for (; ; version++)
            {
                if (version > 40) throw new Message("QrDataTooLong").InvalidOperation();
                int countBits = CountBits(mode, version);
                if (count >= 1 << countBits) continue;
                int needed = (gs1 ? 4 : 0) + (eci ? 12 : 0) + 4 + countBits + payload.Count;
                if (needed <= DataCodewords(version, ecl) * 8) break;
            }

            var bits = new List<bool>();
            if (gs1) Append(bits, 5, 4); // FNC1 in first position
            if (eci) { Append(bits, 7, 4); Append(bits, 26, 8); }
            Append(bits, 1 << mode, 4);
            Append(bits, count, CountBits(mode, version));
            bits.AddRange(payload);

            int capacityBits = DataCodewords(version, ecl) * 8;
            Append(bits, 0, Math.Min(4, capacityBits - bits.Count));
            Append(bits, 0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < capacityBits; pad ^= 0xEC ^ 0x11) Append(bits, pad, 8);

            var data = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++)
                if (bits[i]) data[i >> 3] |= (byte)(0x80 >> (i & 7));

            return Build(version, ecl, AddEccAndInterleave(data, version, ecl));
        }

        private static void Append(List<bool> bits, int value, int length)
        {
            for (int i = length - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0);
        }

        private static int CountBits(int mode, int version)
        {
            int step = version <= 9 ? 0 : version <= 26 ? 1 : 2;
            return new[] { new[] { 10, 12, 14 }, new[] { 9, 11, 13 }, new[] { 8, 16, 16 } }[mode][step];
        }

        private static int RawModules(int version)
        {
            int result = (16 * version + 128) * version + 64;
            if (version >= 2)
            {
                int align = version / 7 + 2;
                result -= (25 * align - 10) * align - 55;
                if (version >= 7) result -= 36;
            }
            return result;
        }

        private static int DataCodewords(int version, int ecl) =>
            RawModules(version) / 8 - EccPerBlock[ecl][version] * BlockCount[ecl][version];

        private static byte[] AddEccAndInterleave(byte[] data, int version, int ecl)
        {
            int blocks = BlockCount[ecl][version];
            int eccLen = EccPerBlock[ecl][version];
            int raw = RawModules(version) / 8;
            int shortBlocks = blocks - raw % blocks;
            int shortLen = raw / blocks;

            byte[] divisor = ReedSolomonDivisor(eccLen);
            var all = new byte[blocks][];
            for (int i = 0, k = 0; i < blocks; i++)
            {
                int datLen = shortLen - eccLen + (i < shortBlocks ? 0 : 1);
                byte[] dat = new byte[datLen];
                Array.Copy(data, k, dat, 0, datLen);
                k += datLen;
                byte[] block = new byte[shortLen + 1]; // short blocks leave one slot unused
                Array.Copy(dat, block, datLen);
                Array.Copy(ReedSolomonRemainder(dat, divisor), 0, block, block.Length - eccLen, eccLen);
                all[i] = block;
            }

            var result = new byte[raw];
            for (int i = 0, k = 0; i < all[0].Length; i++)
                for (int j = 0; j < blocks; j++)
                    if (i != shortLen - eccLen || j >= shortBlocks) result[k++] = all[j][i];
            return result;
        }

        private static byte[] ReedSolomonDivisor(int degree)
        {
            var result = new byte[degree];
            result[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    result[j] = (byte)GfMultiply(result[j], root);
                    if (j + 1 < degree) result[j] ^= result[j + 1];
                }
                root = GfMultiply(root, 2);
            }
            return result;
        }

        private static byte[] ReedSolomonRemainder(byte[] data, byte[] divisor)
        {
            var result = new byte[divisor.Length];
            foreach (byte b in data)
            {
                int factor = b ^ result[0];
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[result.Length - 1] = 0;
                for (int i = 0; i < result.Length; i++) result[i] ^= (byte)GfMultiply(divisor[i], factor);
            }
            return result;
        }

        private static int GfMultiply(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return z;
        }

        private static bool[,] Build(int version, int ecl, byte[] codewords)
        {
            int size = version * 4 + 17;
            var m = new bool[size, size];
            var fn = new bool[size, size];

            void Set(int x, int y, bool dark) { m[y, x] = dark; fn[y, x] = true; }

            for (int i = 0; i < size; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); }

            void Finder(int cx, int cy)
            {
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int x = cx + dx, y = cy + dy, d = Math.Max(Math.Abs(dx), Math.Abs(dy));
                        if (x >= 0 && x < size && y >= 0 && y < size) Set(x, y, d != 2 && d != 4);
                    }
            }
            Finder(3, 3); Finder(size - 4, 3); Finder(3, size - 4);

            if (version > 1)
            {
                int n = version / 7 + 2;
                int step = version == 32 ? 26 : (version * 4 + n * 2 + 1) / (n * 2 - 2) * 2;
                var pos = new int[n];
                pos[0] = 6;
                for (int i = n - 1, p = size - 7; i >= 1; i--, p -= step) pos[i] = p;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if ((i == 0 && j == 0) || (i == 0 && j == n - 1) || (i == n - 1 && j == 0)) continue;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                                Set(pos[i] + dx, pos[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                    }
            }

            if (version >= 7)
            {
                int rem = version;
                for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
                int bits = version << 12 | rem;
                for (int i = 0; i < 18; i++)
                {
                    bool dark = ((bits >> i) & 1) != 0;
                    Set(size - 11 + i % 3, i / 3, dark);
                    Set(i / 3, size - 11 + i % 3, dark);
                }
            }

            void Format(int mask)
            {
                int data = FormatLevelBits[ecl] << 3 | mask;
                int rem = data;
                for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
                int bits = (data << 10 | rem) ^ 0x5412;
                bool Bit(int i) => ((bits >> i) & 1) != 0;
                for (int i = 0; i <= 5; i++) Set(8, i, Bit(i));
                Set(8, 7, Bit(6)); Set(8, 8, Bit(7)); Set(7, 8, Bit(8));
                for (int i = 9; i < 15; i++) Set(14 - i, 8, Bit(i));
                for (int i = 0; i < 8; i++) Set(size - 1 - i, 8, Bit(i));
                for (int i = 8; i < 15; i++) Set(8, size - 15 + i, Bit(i));
                Set(8, size - 8, true);
            }
            Format(0); // reserve the area before placing data

            for (int i = 0, right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        int y = ((right + 1) & 2) == 0 ? size - 1 - vert : vert;
                        if (!fn[y, x] && i < codewords.Length * 8)
                        {
                            m[y, x] = ((codewords[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                            i++;
                        }
                    }
            }

            int best = 0, bestPenalty = int.MaxValue;
            for (int mask = 0; mask < 8; mask++)
            {
                ApplyMask(m, fn, mask);
                Format(mask);
                int penalty = Penalty(m);
                if (penalty < bestPenalty) { best = mask; bestPenalty = penalty; }
                ApplyMask(m, fn, mask); // undo
            }
            ApplyMask(m, fn, best);
            Format(best);
            return m;
        }

        private static void ApplyMask(bool[,] m, bool[,] fn, int mask)
        {
            int size = m.GetLength(0);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool invert;
                    switch (mask)
                    {
                        case 0: invert = (x + y) % 2 == 0; break;
                        case 1: invert = y % 2 == 0; break;
                        case 2: invert = x % 3 == 0; break;
                        case 3: invert = (x + y) % 3 == 0; break;
                        case 4: invert = (x / 3 + y / 2) % 2 == 0; break;
                        case 5: invert = x * y % 2 + x * y % 3 == 0; break;
                        case 6: invert = (x * y % 2 + x * y % 3) % 2 == 0; break;
                        default: invert = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                    }
                    if (invert && !fn[y, x]) m[y, x] = !m[y, x];
                }
        }

        // The four penalty rules of ISO 18004 section 7.8.3.
        private static int Penalty(bool[,] m)
        {
            int size = m.GetLength(0), result = 0, dark = 0;
            for (int a = 0; a < size; a++)
                for (int transpose = 0; transpose < 2; transpose++)
                {
                    bool Cell(int i) => transpose == 0 ? m[a, i] : m[i, a];
                    int run = 1;
                    for (int i = 1; i < size; i++)
                    {
                        if (Cell(i) == Cell(i - 1)) { run++; if (run == 5) result += 3; else if (run > 5) result++; }
                        else run = 1;
                    }
                    // Finder-like 1:1:3:1:1 with four light modules on a side; outside the symbol counts as light.
                    for (int start = -4; start <= size - 7; start++)
                    {
                        int window = 0;
                        for (int k = 0; k < 11; k++)
                        {
                            int p = start + k;
                            window = window << 1 | (p >= 0 && p < size && Cell(p) ? 1 : 0);
                        }
                        if (window == 0x5D0 || window == 0x05D) result += 40;
                    }
                }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    if (m[y, x]) dark++;
                    if (x > 0 && y > 0 && m[y, x] == m[y, x - 1] && m[y, x] == m[y - 1, x] && m[y, x] == m[y - 1, x - 1]) result += 3;
                }
            int total = size * size;
            result += ((Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1) * 10;
            return result;
        }
    }
}
