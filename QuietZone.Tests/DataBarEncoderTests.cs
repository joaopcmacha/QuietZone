using QuietZone;

namespace QuietZone.Tests;

/// <summary>The encoders of GS1 DataBar, compared module by module with the test symbols of Zint. See THIRD-PARTY-NOTICES.txt, entry 5.</summary>
public class DataBarEncoderTests
{
    private const string Gs = "\u001d";

    /// <summary>The columns of the file: type, segments in each row, data, and the different rows separated by "|".</summary>
    public static IEnumerable<object[]> Vectors(string types) =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Resources", "zint-databar-vectors.tsv"))
            .Skip(1).Select(l => l.Split('\t')).Where(v => types.Split(',').Contains(v[0])).Select(v => v.ToArray<object>());

    /// <summary>Each row as 0 and 1; consecutive equal rows only once.</summary>
    private static string[] DifferentRows(bool[,] grid)
    {
        var rows = new List<string>();
        foreach (string row in Rows(grid))
            if (rows.Count == 0 || rows[rows.Count - 1] != row) rows.Add(row);
        return rows.ToArray();
    }

    private static string[] Rows(bool[,] grid) => Enumerable.Range(0, grid.GetLength(0))
        .Select(y => string.Concat(Enumerable.Range(0, grid.GetLength(1)).Select(x => grid[y, x] ? '1' : '0'))).ToArray();

    // ToFnc1String is not used because it rejects some of the data of Zint: coupons (AI 8110) and wrong check digits.
    private static string ToRaw(string data)
    {
        IReadOnlyList<KeyValuePair<string, string>> elements = Gs1ElementString.Parse(data).Elements;
        return string.Concat(elements.Select((e, i) =>
            e.Key + e.Value + (i < elements.Count - 1 && Gs1SyntaxDictionary.Find(e.Key)?.FixedLength != true ? Gs : "")));
    }

    private static bool[,] Encode(string data) => DataBarExpandedEncoder.Encode(ToRaw(data), 0);

    [Theory]
    [MemberData(nameof(Vectors), "Omnidirectional,Stacked,StackedOmnidirectional")]
    public void Gtin_symbols_match_zint(string type, string segments, string data, string rows)
    {
        Assert.Equal("", segments);
        bool[,] grid = DataBarEncoder.EncodeGtin(data.Substring(4), (DataBarType)Enum.Parse(typeof(DataBarType), type));
        Assert.Equal(rows.Split('|'), DifferentRows(grid));
    }

    [Theory]
    [InlineData(DataBarType.Omnidirectional, 96, 33)]
    [InlineData(DataBarType.Truncated, 96, 13)]
    [InlineData(DataBarType.Stacked, 50, 5, 1, 7)]
    [InlineData(DataBarType.StackedOmnidirectional, 50, 33, 1, 1, 1, 33)]
    public void Gtin_symbols_have_the_size_of_the_standard(DataBarType type, int width, params int[] heights)
    {
        bool[,] grid = DataBarEncoder.EncodeGtin("00012345678905", type);
        Assert.Equal((heights.Sum(), width), (grid.GetLength(0), grid.GetLength(1)));

        string[] rows = Rows(grid), different = DifferentRows(grid);
        Assert.Equal(heights.Length, different.Length);
        Assert.Equal(heights.SelectMany((h, i) => Enumerable.Repeat(different[i], h)), rows);
        if (type == DataBarType.Truncated) Assert.Equal(DifferentRows(DataBarEncoder.EncodeGtin("00012345678905", DataBarType.Omnidirectional)), different);
    }

    [Theory]
    [MemberData(nameof(Vectors), "Expanded,ExpandedStacked")]
    public void Expanded_symbols_match_zint(string type, string segments, string data, string rows)
    {
        Assert.Equal(type == "Expanded", segments == "");
        bool[,] grid = DataBarExpandedEncoder.Encode(ToRaw(data), segments == "" ? 0 : int.Parse(segments));
        Assert.Equal(rows.Split('|'), DifferentRows(grid));
        int symbolRows = (rows.Split('|').Length + 3) / 4;
        Assert.Equal(34 * symbolRows + 3 * (symbolRows - 1), grid.GetLength(0));
    }

    [Fact]
    public void Every_vector_is_tested() =>
        Assert.Equal((51, 115), (Vectors("Omnidirectional,Stacked,StackedOmnidirectional").Count(), Vectors("Expanded,ExpandedStacked").Count()));

    // ISO/IEC 24724, 7.2.5.5.2 a: FNC1 (01111) also returns to numeric mode, so "21" follows without a "000" latch. No vector of Zint has this
    // case, and ZXing.Net 0.16.9 does not follow the rule: the bits were worked out by hand.
    [Fact]
    public void Fnc1_after_letters_returns_to_numeric_mode()
    {
        Assert.Equal("0010011" + "0000" + "100000" + "100001" + "100010" + "01111" + "0011111" + "0010101" + "0101101" + "1000101",
            DataBarExpandedEncoder.Compact("10ABC" + Gs + "21123456", out _, out _));
        // The same after lower case (ISO/IEC 646, 7.2.5.5.3 a): "0000" to letters, "00100" to ISO/IEC 646, then a = 1011010.
        Assert.Equal("0010011" + "0000" + "00100" + "1011010" + "01111" + "0011111",
            DataBarExpandedEncoder.Compact("10a" + Gs + "21", out _, out _));
    }

    [Fact]
    public void Expanded_rejects_what_it_cannot_encode()
    {
        Assert.Contains("#", Assert.Throws<ArgumentException>(() => Encode("(8010)12345#1")).Message);
        Assert.Contains("too long", Assert.Throws<InvalidOperationException>(() => Encode("(240)" + new string('a', 30) + "(241)" + new string('a', 30))).Message);
    }

    [Fact]
    public void Expanded_holds_74_digits_or_41_letters()
    {
        // The AIs count. The digits only fit with a GTIN, which is compressed.
        Assert.Equal(543, Encode("(01)00012345678905(91)" + new string('1', 56)).GetLength(1));
        Assert.Throws<InvalidOperationException>(() => Encode("(01)00012345678905(91)" + new string('1', 58)));
        Encode("(91)" + new string('A', 39));
        Assert.Throws<InvalidOperationException>(() => Encode("(91)" + new string('A', 40)));
    }

    [Fact]
    public void Very_long_data_is_rejected_at_once()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Throws<InvalidOperationException>(() => DataBarExpandedEncoder.Encode(string.Concat(Enumerable.Repeat("91" + new string('1', 30) + Gs, 3000)), 0));
        Assert.True(watch.ElapsedMilliseconds < 2000, watch.ElapsedMilliseconds + " ms");
    }

    // As long as a weight and a date, but the AI is not a date: it is not compressed.
    [Theory]
    [InlineData("(01)90012345678908(3103)001750(10)ABCDEF")]
    [InlineData("(01)90012345678908(3202)000156(21)123456")]
    public void Weight_with_something_as_long_as_a_date_is_not_compressed(string data) =>
        Assert.True(Encode(data).GetLength(1) > Encode("(01)90012345678908(3103)001750(17)261231").GetLength(1));
}
