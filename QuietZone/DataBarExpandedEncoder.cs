using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace QuietZone
{
    /// <summary>
    /// GS1 DataBar Expanded and Expanded Stacked (ISO/IEC 24724:2011, section 7).
    /// Rewritten in C# from Zint, backend/rss.c and backend/general_field.c, Copyright (C) 2008-2026 Robin Stuart. See THIRD-PARTY-NOTICES.txt, entry 5.
    /// </summary>
    internal static class DataBarExpandedEncoder
    {
        private const char Fnc1 = Gs1ElementString.Gs;
        private const int BitsPerCharacter = 12;
        private const int MaximumLength = 77;   // ISO/IEC 24724, 4.2 d: no data longer than this fits
        private const int MaximumBits = 21 * BitsPerCharacter;

        // Table 8: first value, modules and widest element of the odd subset, and the number of combinations of the even subset.
        private static readonly int[][] Groups = { new[] { 0, 12, 7, 4 }, new[] { 348, 10, 5, 20 }, new[] { 1388, 8, 4, 52 }, new[] { 2948, 6, 3, 104 }, new[] { 3988, 4, 1, 204 } };

        // Table 9: A1, A2, B1, B2, ... A2 is A1 from right to left.
        private static readonly int[][] Finders =
        {
            new[] { 1, 8, 4, 1, 1 }, new[] { 1, 1, 4, 8, 1 }, new[] { 3, 6, 4, 1, 1 }, new[] { 1, 1, 4, 6, 3 }, new[] { 3, 4, 6, 1, 1 }, new[] { 1, 1, 6, 4, 3 },
            new[] { 3, 2, 8, 1, 1 }, new[] { 1, 1, 8, 2, 3 }, new[] { 2, 6, 5, 1, 1 }, new[] { 1, 1, 5, 6, 2 }, new[] { 2, 2, 9, 1, 1 }, new[] { 1, 1, 9, 2, 2 }
        };

        // Table 16: the finders of a symbol, from 2 to 11.
        private static readonly int[][] FinderSequences =
        {
            new[] { 0, 1 }, new[] { 0, 3, 2 }, new[] { 0, 5, 2, 7 }, new[] { 0, 9, 2, 7, 4 }, new[] { 0, 9, 2, 7, 6, 11 }, new[] { 0, 9, 2, 7, 8, 11, 10 },
            new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, new[] { 0, 1, 2, 3, 4, 5, 6, 9, 8 }, new[] { 0, 1, 2, 3, 4, 5, 6, 9, 10, 11 }, new[] { 0, 1, 2, 3, 4, 7, 6, 9, 8, 11, 10 }
        };

        private static readonly string[] CompressedDates = { "11", "13", "15", "17" };

        /// <summary>The modules of the symbol, [row, column], true for dark.</summary>
        /// <param name="data">Raw data, already checked and in its final order, with GS only where it is needed.</param>
        /// <param name="segmentsPerRow">Even number of characters in each row, or 0 for only one row.</param>
        /// <exception cref="ArgumentException">A character that this barcode cannot encode.</exception>
        /// <exception cref="InvalidOperationException">The data does not fit.</exception>
        public static bool[,] Encode(string data, int segmentsPerRow)
        {
            if (data.Length > MaximumLength) throw new Message("DataBarTooLong").InvalidOperation();
            List<int[]> characters = ToCharacters(ToBits(data, segmentsPerRow));
            int[] finders = FinderSequences[(characters.Count + 1) / 2 - 2];
            int pairsPerRow = segmentsPerRow == 0 ? finders.Length : segmentsPerRow / 2;

            var rows = new List<bool[]>();
            var separators = new List<bool[]>();
            for (int first = 0; first < finders.Length; first += pairsPerRow)
            {
                rows.Add(ToRow(characters, finders, first, pairsPerRow, rows.Count % 2 == 1, out bool[] separator));
                separators.Add(separator);
            }

            int width = rows.Max(r => r.Length);
            bool[] middle = Enumerable.Range(0, width).Select(x => x >= 4 && x < width - 4 && x % 2 == 1).ToArray();
            var lines = new List<bool[]>();
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0) lines.AddRange(new[] { separators[i - 1], middle, separators[i] });
                lines.AddRange(Enumerable.Repeat(rows[i], 34));
            }
            return DataBarEncoder.ToGrid(lines);
        }

        /// <summary>One row. <paramref name="separator"/> is the line that goes above and below it, between rows.</summary>
        private static bool[] ToRow(List<int[]> characters, int[] finders, int firstPair, int pairsPerRow, bool isEvenRow, out bool[] separator)
        {
            int pairs = Math.Min(pairsPerRow, finders.Length - firstPair);
            var widths = new List<int> { 1, 1 };
            var finderStarts = new List<int>();   // the 13 modules of each finder that have a special separator
            for (int pair = firstPair; pair < firstPair + pairs; pair++)
            {
                int[] finder = Finders[finders[pair]];
                widths.AddRange(characters[2 * pair]);
                finderStarts.Add(widths.Sum() + (finders[pair] % 2 == 0 ? 0 : finder[0] + finder[1]));
                widths.AddRange(finder);
                if (2 * pair + 1 < characters.Count) widths.AddRange(characters[2 * pair + 1].Reverse());
            }
            widths.Add(1);
            widths.Add(1);

            // An even row goes from right to left when a row has an even number of pairs. With an odd number, it starts with a bar instead.
            bool[] row = DataBarEncoder.ToModules(widths, isEvenRow && pairsPerRow % 2 == 1);
            separator = new bool[row.Length];
            for (int x = 4; x < row.Length - 4; x++) separator[x] = !row[x];
            foreach (int start in finderStarts)
            {
                bool dark = true;
                for (int x = start; x < start + 13; x++)
                {
                    separator[x] = !row[x] && dark;
                    dark = !separator[x];
                }
            }

            if (!isEvenRow || pairsPerRow % 2 == 1) return row;
            // Except an incomplete last row with an odd number of pairs, which moves one module to the right.
            bool isShifted = pairs < pairsPerRow && pairs % 2 == 1;
            separator = isShifted ? new[] { false }.Concat(separator).ToArray() : separator.Reverse().ToArray();
            return isShifted ? new[] { false }.Concat(row).ToArray() : row.Reverse().ToArray();
        }

        /// <summary>The element widths of each character, the check character first (7.2.6).</summary>
        private static List<int[]> ToCharacters(string bits)
        {
            List<int[]> characters = Enumerable.Range(0, bits.Length / BitsPerCharacter)
                .Select(i => GetWidths(Convert.ToInt32(bits.Substring(i * BitsPerCharacter, BitsPerCharacter), 2))).ToList();
            int[] finders = FinderSequences[(characters.Count + 2) / 2 - 2];

            int checksum = 0;
            for (int i = 0; i < characters.Count; i++)
            {
                // Each side of each finder has its own 8 weights, which are consecutive powers of 3, modulo 211. The left side of A1 has the check character.
                int position = i + 1, side = 2 * finders[position / 2] + position % 2 - 1, weight = 1;
                for (int power = 0; power < 8 * side; power++) weight = weight * 3 % 211;
                foreach (int width in characters[i])
                {
                    checksum += width * weight;
                    weight = weight * 3 % 211;
                }
            }
            characters.Insert(0, GetWidths(211 * (characters.Count - 3) + checksum % 211));
            return characters;
        }

        private static int[] GetWidths(int value)
        {
            int[] group = Groups.Last(g => value >= g[0]);
            value -= group[0];
            return DataBarEncoder.Interleave(DataBarEncoder.GetWidths(value / group[3], group[1], group[2], true),
                DataBarEncoder.GetWidths(value % group[3], 17 - group[1], 9 - group[2], false));
        }

        /// <summary>The number of characters for these bits, the check character included.</summary>
        private static int CountCharacters(int bits, int segmentsPerRow)
        {
            int count = (bits + BitsPerCharacter - 1) / BitsPerCharacter + 1;
            if (segmentsPerRow > 0 && count % segmentsPerRow == 1) count++;   // a row cannot have only one
            return Math.Max(count, 4);
        }

        private static string ToBits(string data, int segmentsPerRow)
        {
            string header = Compress(data, out int compressed);   // "XX": the size of the symbol, when it is known
            string rest = data.Substring(compressed);
            var bits = new StringBuilder("0").Append(header).Append(Compact(rest, out bool isNumeric, out char? lastDigit));   // "0": it is not a Composite

            int count = CountCharacters(bits.Length, segmentsPerRow);
            if (lastDigit != null)
            {
                // 7.2.5.5.1 c: in 4 bits when they are the last ones, or else in 7, with an FNC1 as the second digit.
                int free = BitsPerCharacter * (count - 1) - bits.Length, digit = lastDigit.Value - '0';
                bits.Append(free >= 4 && free <= 6 ? ToBinary(digit + 1, 4) : ToBinary(11 * digit + 18, 7));
                count = CountCharacters(bits.Length, segmentsPerRow);
            }
            if (bits.Length > MaximumBits) throw new Message("DataBarTooLong").InvalidOperation();

            int capacity = BitsPerCharacter * (count - 1);
            if (isNumeric) bits.Append("0000");
            while (bits.Length < capacity) bits.Append("00100");
            bits.Length = capacity;
            // 7.2.5.3: whether the number of characters is odd, and whether it is over 14.
            return bits.Replace("XX", (count % 2) + (count > 14 ? "1" : "0")).ToString();
        }

        /// <summary>
        /// The method and the compressed data field (7.2.5.4), for data that starts with AI 01. <paramref name="length"/> is how much of the data is in it.
        /// </summary>
        private static string Compress(string data, out int length)
        {
            length = 0;
            if (!data.StartsWith("01", StringComparison.Ordinal) || data.Length < 16) return "00XX";

            string gtin = string.Concat(Enumerable.Range(0, 4).Select(i => ToBinary(ToInt(data, 3 + 3 * i, 3), 10)));   // without the first digit and the check digit
            string ai = data.Length >= 20 && data[2] == '9' ? data.Substring(16, 3) : "";
            int decimals = ai.Length == 0 ? 0 : data[19] - '0';

            if ((ai == "310" || ai == "320") && (data.Length == 26 || data.Length == 34))
            {
                bool isPounds = ai == "320";
                int weight = ToInt(data, 20, 6), date = 38400;   // 38400: no date
                bool hasDate = data.Length == 34;
                int dateType = hasDate ? Array.IndexOf(CompressedDates, data.Substring(26, 2)) : 0;
                if (hasDate && dateType >= 0)
                {
                    date = 384 * ToInt(data, 28, 2) + 32 * (ToInt(data, 30, 2) - 1) + ToInt(data, 32, 2);
                }
                length = data.Length;
                if (!hasDate && !isPounds && decimals == 3 && weight <= 32767) return "0100" + gtin + ToBinary(weight, 15);
                if (!hasDate && isPounds && decimals == 2 && weight <= 9999) return "0101" + gtin + ToBinary(weight, 15);
                if (!hasDate && isPounds && decimals == 3 && weight <= 22767) return "0101" + gtin + ToBinary(weight + 10000, 15);
                if (weight <= 99999 && dateType >= 0)
                    return "0111" + ToBinary(2 * dateType + (isPounds ? 1 : 0), 3) + gtin + ToBinary(100000 * decimals + weight, 20) + ToBinary(date, 16);
            }
            else if (ai == "392" && decimals <= 3)
            {
                length = 20;
                return "01100XX" + gtin + ToBinary(decimals, 2);
            }
            else if (ai == "393" && decimals <= 3)
            {
                length = 23;
                return "01101XX" + gtin + ToBinary(decimals, 2) + ToBinary(ToInt(data, 20, 3), 10);
            }

            length = 16;
            return "1XX" + ToBinary(data[2] - '0', 4) + gtin;
        }

        /// <summary>
        /// The general purpose data compaction field (7.2.5.5), without the padding. <paramref name="lastDigit"/> is a single digit that is left at the end
        /// in numeric mode: how it is encoded depends on the size of the symbol.
        /// </summary>
        internal static string Compact(string data, out bool isNumeric, out char? lastDigit)
        {
            var bits = new StringBuilder();
            char mode = 'N';   // N: numeric, A: alphanumeric, I: ISO/IEC 646
            lastDigit = null;
            foreach (char c in data)
                if (GetKind(c) == ' ') throw new Message("DataBarCharacter", c).Argument();

            for (int i = 0; i < data.Length;)
            {
                char c = data[i];
                int numeric = CountNext(data, i, k => k == 'N'), alphanumeric = CountNext(data, i, k => k != 'I'), left = data.Length - i;
                if (mode == 'N')
                {
                    if (numeric >= 2)
                    {
                        bits.Append(ToBinary(11 * NumericValue(c) + NumericValue(data[i + 1]) + 8, 7));
                        i += 2;
                    }
                    else if (numeric == 1 && left == 1)
                    {
                        lastDigit = c;
                        i++;
                    }
                    else
                    {
                        bits.Append("0000");
                        mode = 'A';
                    }
                }
                else if (c == Fnc1)
                {
                    bits.Append("01111");   // it also returns to numeric mode
                    mode = 'N';
                    i++;
                }
                else if (mode == 'A' && GetKind(c) == 'I')
                {
                    bits.Append("00100");
                    mode = 'I';
                }
                else if (mode == 'A' ? numeric >= 6 || numeric >= 4 && numeric == left : numeric >= 4 && alphanumeric >= Math.Min(10, left))
                {
                    bits.Append("000");
                    mode = 'N';
                }
                else if (mode == 'I' && alphanumeric >= 5 && alphanumeric >= Math.Min(10, left))
                {
                    bits.Append("00100");
                    mode = 'A';
                }
                else
                {
                    if (c >= '0' && c <= '9') bits.Append(ToBinary(c - 43, 5));
                    else if (mode == 'A') bits.Append(c >= 'A' && c <= 'Z' ? ToBinary(c - 33, 6) : ToBinary(AlphanumericSymbols.IndexOf(c) + 58, 6));
                    else if (c >= 'A' && c <= 'Z') bits.Append(ToBinary(c - 1, 7));
                    else if (c >= 'a' && c <= 'z') bits.Append(ToBinary(c - 7, 7));
                    else bits.Append(ToBinary(Iso646Symbols.IndexOf(c) + 232, 8));
                    i++;
                }
            }
            isNumeric = mode == 'N';
            return bits.ToString();
        }

        private const string AlphanumericSymbols = "*,-./";
        private const string Iso646Symbols = "!\"%&'()*+,-./:;<=>?_ ";

        /// <summary>The most compact mode that has the character: N, A or I, or a space when no mode has it.</summary>
        private static char GetKind(char c)
        {
            if (c >= '0' && c <= '9' || c == Fnc1) return 'N';
            if (c >= 'A' && c <= 'Z' || AlphanumericSymbols.IndexOf(c) >= 0) return 'A';
            return c >= 'a' && c <= 'z' || Iso646Symbols.IndexOf(c) >= 0 ? 'I' : ' ';
        }

        private static int CountNext(string data, int start, Func<char, bool> isKind) => data.Skip(start).TakeWhile(c => isKind(GetKind(c))).Count();

        private static int NumericValue(char c) => c == Fnc1 ? 10 : c - '0';

        private static int ToInt(string data, int start, int length) => int.Parse(data.Substring(start, length), NumberStyles.None, CultureInfo.InvariantCulture);

        private static string ToBinary(int value, int bits) => Convert.ToString(value, 2).PadLeft(bits, '0');
    }
}
