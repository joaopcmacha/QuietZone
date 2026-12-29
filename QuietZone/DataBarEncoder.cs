using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace QuietZone
{
    /// <summary>
    /// GS1 DataBar types that hold only a GTIN (ISO/IEC 24724:2011, section 5).
    /// Rewritten in C# from Zint, backend/rss.c, Copyright (C) 2008-2026 Robin Stuart. See THIRD-PARTY-NOTICES.txt, entry 5.
    /// </summary>
    internal static class DataBarEncoder
    {
        // Tables 1 (outside characters, 16 modules) and 2 (inside, 15): first value, modules and widest element of the odd subset, and the
        // number of combinations of the subset that changes at each value: even outside, odd inside.
        private static readonly int[][] OutsideGroups = { new[] { 0, 12, 8, 1 }, new[] { 161, 10, 6, 10 }, new[] { 961, 8, 4, 34 }, new[] { 2015, 6, 3, 70 }, new[] { 2715, 4, 1, 126 } };
        private static readonly int[][] InsideGroups = { new[] { 0, 5, 2, 4 }, new[] { 336, 7, 4, 20 }, new[] { 1036, 9, 6, 48 }, new[] { 1516, 11, 8, 81 } };

        // Table 4
        private static readonly int[][] Finders =
        {
            new[] { 3, 8, 2, 1, 1 }, new[] { 3, 5, 5, 1, 1 }, new[] { 3, 3, 7, 1, 1 }, new[] { 3, 1, 9, 1, 1 }, new[] { 2, 7, 4, 1, 1 },
            new[] { 2, 5, 6, 1, 1 }, new[] { 2, 3, 8, 1, 1 }, new[] { 1, 5, 7, 1, 1 }, new[] { 1, 3, 9, 1, 1 }
        };

        /// <summary>The modules of the symbol, [row, column], true for dark.</summary>
        /// <param name="gtin14">14 digits, already checked.</param>
        /// <param name="type">One of the four types that hold only a GTIN.</param>
        public static bool[,] EncodeGtin(string gtin14, DataBarType type)
        {
            long value = long.Parse(gtin14.Substring(0, 13), CultureInfo.InvariantCulture);
            int left = (int)(value / 4537077), right = (int)(value % 4537077);
            int[][] characters = { Outside(left / 1597), Inside(left % 1597), Outside(right / 1597), Inside(right % 1597) };

            // Table 5: the weights are the powers of 3, modulo 79.
            int checksum = 0, weight = 1;
            foreach (int width in characters.SelectMany(c => c))
            {
                checksum += width * weight;
                weight = weight * 3 % 79;
            }
            checksum %= 79;
            if (checksum >= 8) checksum++;
            if (checksum >= 72) checksum++;
            int leftFinder = checksum / 9, rightFinder = checksum % 9;

            var guard = new[] { 1, 1 };
            int[] leftHalf = guard.Concat(characters[0]).Concat(Finders[leftFinder]).Concat(characters[1].Reverse()).ToArray();
            int[] rightHalf = characters[3].Concat(Finders[rightFinder].Reverse()).Concat(characters[2].Reverse()).Concat(guard).ToArray();

            if (type == DataBarType.Omnidirectional || type == DataBarType.Truncated)
                return ToGrid(Enumerable.Repeat(ToModules(leftHalf.Concat(rightHalf), false), type == DataBarType.Truncated ? 13 : 33));

            bool[] top = ToModules(leftHalf.Concat(guard), false), bottom = ToModules(guard.Concat(rightHalf), true);
            if (type == DataBarType.Stacked)
                return ToGrid(Enumerable.Repeat(top, 5).Concat(new[] { StackedSeparator(top, bottom) }).Concat(Enumerable.Repeat(bottom, 7)));

            bool[] middle = Enumerable.Range(0, 50).Select(x => x >= 5 && x < 46 && x % 2 == 1).ToArray();
            bool[][] separators = { Separator(top, 18, false), middle, Separator(bottom, 19, rightFinder == 3) };
            return ToGrid(Enumerable.Repeat(top, 33).Concat(separators).Concat(Enumerable.Repeat(bottom, 33)));
        }

        private static int[] Outside(int value)
        {
            int[] group = OutsideGroups.Last(g => value >= g[0]);
            value -= group[0];
            return Interleave(GetWidths(value / group[3], group[1], group[2], false), GetWidths(value % group[3], 16 - group[1], 9 - group[2], true));
        }

        private static int[] Inside(int value)
        {
            int[] group = InsideGroups.Last(g => value >= g[0]);
            value -= group[0];
            return Interleave(GetWidths(value % group[3], group[1], group[2], true), GetWidths(value / group[3], 15 - group[1], 9 - group[2], false));
        }

        // 5.3.2.1: the complement where both rows are equal, and alternate modules where they are different.
        private static bool[] StackedSeparator(bool[] top, bool[] bottom)
        {
            var separator = new bool[50];
            for (int x = 1; x < 46; x++) separator[x] = top[x] == bottom[x] ? !top[x] : !separator[x - 1];
            for (int x = 1; x < 4; x++) separator[x] = false;
            return separator;
        }

        // 5.3.2.2: the complement of the row, without its ends. Over the 13 modules of the finder, the light ones alternate.
        private static bool[] Separator(bool[] row, int finder, bool isBottomFinder3)
        {
            var separator = new bool[50];
            bool dark = true;
            for (int x = 4; x < 46; x++)
            {
                if (x < finder || x >= finder + 13) separator[x] = !row[x];
                else if (isBottomFinder3) separator[x] = x == finder + 10;
                else
                {
                    separator[x] = !row[x] && dark;
                    dark = !separator[x];
                }
            }
            return separator;
        }

        /// <summary>
        /// The widths of the 4 elements of one subset of a character: the combination number <paramref name="value"/>, in ascending order, of those that
        /// add up to <paramref name="modules"/>, have no element wider than <paramref name="widest"/> and, if <paramref name="needsNarrow"/>, have one of a
        /// single module.
        /// </summary>
        internal static int[] GetWidths(int value, int modules, int widest, bool needsNarrow)
        {
            var widths = new int[4];
            for (int i = 0; i < 4; i++)
            {
                int width = 1;
                for (; ; width++)
                {
                    int combinations = CountWidths(modules - width, 3 - i, widest, needsNarrow && width > 1);
                    if (value < combinations) break;
                    value -= combinations;
                }
                widths[i] = width;
                modules -= width;
                needsNarrow &= width > 1;
            }
            return widths;
        }

        private static int CountWidths(int modules, int elements, int widest, bool needsNarrow)
        {
            if (elements == 0) return modules == 0 && !needsNarrow ? 1 : 0;
            int count = 0;
            for (int width = 1; width <= widest && width < modules - elements + 2; width++)
                count += CountWidths(modules - width, elements - 1, widest, needsNarrow && width > 1);
            return count;
        }

        internal static int[] Interleave(int[] odd, int[] even) => odd.SelectMany((width, i) => new[] { width, even[i] }).ToArray();

        internal static bool[] ToModules(IEnumerable<int> widths, bool dark)
        {
            var modules = new List<bool>();
            foreach (int width in widths)
            {
                modules.AddRange(Enumerable.Repeat(dark, width));
                dark = !dark;
            }
            return modules.ToArray();
        }

        /// <summary>A shorter row is light at the end.</summary>
        internal static bool[,] ToGrid(IEnumerable<bool[]> rows)
        {
            bool[][] lines = rows.ToArray();
            var grid = new bool[lines.Length, lines.Max(l => l.Length)];
            for (int y = 0; y < lines.Length; y++)
                for (int x = 0; x < lines[y].Length; x++) grid[y, x] = lines[y][x];
            return grid;
        }
    }
}
