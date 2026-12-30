using System.Xml.Linq;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>Finds, reads, replaces and removes values of a Gs1ElementString, with the AI as text or as the enum Gs1Ai.</summary>
public class Gs1ElementStringEditTests
{
    private const string Item = "(01)09506000134352(3103)001500(17)261231(10)ABC123";

    private static Gs1ElementString Read(string text = Item) => Gs1ElementString.Parse(text);

    [Fact]
    public void Has_and_GetValue_answer_with_text_and_enum()
    {
        Gs1ElementString item = Read();

        Assert.True(item.Has("10"));
        Assert.True(item.Has(Gs1Ai.BatchLot));
        Assert.Equal("ABC123", item.GetValue("10"));
        Assert.Equal("ABC123", item.GetValue(Gs1Ai.BatchLot));
        Assert.Equal("09506000134352", item.GetValue(Gs1Ai.Gtin));
        Assert.Equal("001500", item.GetValue("3103"));
    }

    [Theory]
    [InlineData("21")]
    [InlineData("3102")]
    [InlineData("99")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData("5555")]
    public void Absent_ai_gives_false_and_null(string ai)
    {
        Assert.False(Read().Has(ai));
        Assert.Null(Read().GetValue(ai));
        Assert.Equal(Item, Read().Remove(ai).ToString());
    }

    [Fact]
    public void Family_means_any_number_of_decimal_places()
    {
        Assert.True(Read().Has("310n"));
        Assert.True(Read().Has(Gs1Ai.NetWeightKg));
        Assert.False(Read().Has("330n"));
        Assert.False(Read().Has(Gs1Ai.GrossWeightKg));
        Assert.Equal("(01)09506000134352(17)261231(10)ABC123", Read().Remove("310n").ToString());
        Assert.Equal("(01)09506000134352(17)261231(10)ABC123", Read().Remove(Gs1Ai.NetWeightKg).ToString());
    }

    [Fact]
    public void Text_of_a_family_needs_the_exact_ai()
    {
        foreach (Action action in new Action[]
        {
            () => Read().GetValue("310n"), () => Read().GetValue(Gs1Ai.NetWeightKg),
            () => Read().Set("310n", "001500"), () => Read().Set(Gs1Ai.NetWeightKg, "001500"),
        })
            Assert.Contains("310n needs the number of decimal places", Assert.Throws<ArgumentException>(action).Message);
    }

    [Fact]
    public void Repeated_ai_is_read_only_when_the_values_are_the_same()
    {
        Assert.Equal("A", Read("(10)A(21)1(10)A").GetValue("10"));
        Assert.Contains("repeated", Assert.Throws<ArgumentException>(() => Read("(10)A(21)1(10)B").GetValue("10")).Message);
    }

    [Theory]
    [InlineData("10", "NEW", "(01)09506000134352(3103)001500(17)261231(10)NEW")]
    [InlineData("17", "270131", "(01)09506000134352(3103)001500(17)270131(10)ABC123")]
    [InlineData("21", "S1", "(01)09506000134352(3103)001500(17)261231(10)ABC123(21)S1")]
    [InlineData("3102", "001250", "(01)09506000134352(3102)001250(17)261231(10)ABC123")]
    [InlineData("3202", "001250", "(01)09506000134352(3103)001500(17)261231(10)ABC123(3202)001250")]
    public void Set_replaces_in_the_same_position_or_adds_at_the_end(string ai, string value, string expected)
    {
        Assert.Equal(expected, Read().Set(ai, value).ToString());
    }

    [Fact]
    public void Set_leaves_only_one_of_a_repeated_ai_or_family()
    {
        Assert.Equal("(21)1(10)NEW(37)2", Read("(21)1(10)A(37)2(10)B").Set(Gs1Ai.BatchLot, "NEW").ToString());
        Assert.Equal("(3101)000015(10)A", Read("(3103)001500(10)A(3102)000150").Set("3101", "000015").ToString());
    }

    [Theory]
    [InlineData("01", "96385074", "00000096385074")]
    [InlineData("01", "036000291452", "00036000291452")]
    [InlineData("01", "4006381333931", "04006381333931")]
    [InlineData("01", "09506000134352", "09506000134352")]
    [InlineData("02", "96385074", "00000096385074")]
    [InlineData("02", "4006381333931", "04006381333931")]
    [InlineData("03", "4006381333931", "04006381333931")]
    [InlineData("03", "036000291452", "00036000291452")]
    [InlineData("03", "96385074", "96385074")]          // AI 03 does not accept a GTIN-8
    [InlineData("01", "1234567", "1234567")]
    [InlineData("01", "ABCDEFGH", "ABCDEFGH")]
    [InlineData("10", "96385074", "96385074")]
    public void Set_fills_a_gtin_with_zeros(string ai, string value, string expected)
    {
        Assert.Equal(expected, new Gs1ElementString().Set(ai, value).GetValue(ai));
    }

    [Fact]
    public void Add_replaces_the_value_of_an_ai_that_is_already_there()
    {
        Assert.Equal("(10)B(21)1", new Gs1ElementString().Add("10", "A").Add("21", "1").Add("10", "B").ToString());
        Assert.Equal("(10)C(21)1", Read("(10)A(21)1(10)B").Add("10", "C").ToString());
        Assert.Equal("(10)A", new Gs1ElementString().Add("10", "A").Add("10", "A").ToString());
    }

    [Fact]
    public void Add_follows_the_same_rules_as_set()
    {
        Assert.Equal("(01)04006381333931", new Gs1ElementString().Add("01", "4006381333931").ToString());
        Assert.Contains("SetDecimal", Assert.Throws<ArgumentException>(() => Read("(3103)001500").Add("310n", "000150")).Message);
        Assert.Throws<ArgumentNullException>(() => new Gs1ElementString().Add(null!, "1"));
        Assert.Throws<ArgumentNullException>(() => new Gs1ElementString().Add("10", null!));
    }

    [Theory]
    [InlineData("3103", "001500", "3102", "000150")]
    [InlineData("3922", "1299", "3923", "12990")]
    [InlineData("3202", "000150", "3200", "000001")]
    public void Add_with_other_decimal_places_is_an_error_and_changes_nothing(string present, string value, string ai, string other)
    {
        Gs1ElementString data = new Gs1ElementString().Add(present, value);
        var error = Assert.Throws<ArgumentException>(() => data.Add(ai, other));
        Assert.Contains("AI " + ai, error.Message);
        Assert.Contains(present, error.Message);
        Assert.Equal("AiExcluded", error.Data["QuietZone.Error"]);
        Assert.Equal($"({present}){value}", data.ToString());
        Assert.Equal($"({ai}){other}", data.Set(ai, other).ToString());     // Set is the way to change it
    }

    [Fact]
    public void Digital_link_with_both_decimal_places_gives_all_its_data()
    {
        Gs1DigitalLink link = Gs1DigitalLink.Parse("https://a.pt/01/09506000134352?3103=001500&3102=000150", Gs1Validation.Relaxed);
        Assert.Equal("(01)09506000134352(3102)000150(3103)001500", link.ToGs1ElementString().ToString());
    }

    // Data that was read keeps every value, so that Validate can say that they are different.
    [Fact]
    public void Repeated_ais_that_were_read_are_all_kept()
    {
        const string gs = "\u001D";
        Assert.Equal("(10)A(10)B", Read("(10)A(10)B").ToString());
        Assert.Equal("(10)A(10)B", Read("10A" + gs + "10B").ToString());
        Assert.Equal("(10)A(10)B", BarcodeReading.Parse("]C110A" + gs + "10B").ToGs1ElementString().ToString());
        Assert.Contains(Read("(10)A(10)B").Validate().Errors, e => e.Code == Gs1ErrorCode.DuplicateAi);
    }

    [Fact]
    public void Remove_takes_every_repetition()
    {
        Assert.Equal("(21)1", Read("(10)A(21)1(10)B").Remove("10").ToString());
        Assert.Equal("(21)1", Read("(10)A(21)1(10)B").Remove(Gs1Ai.BatchLot).ToString());
    }

    [Fact]
    public void Changed_data_is_checked_when_it_is_encoded_and_reads_back()
    {
        Gs1ElementString item = Read().Set(Gs1Ai.SerialNumber, "S1").Remove(Gs1Ai.ExpirationDate);
        Assert.Equal(item.ToString(), Gs1ElementString.Parse(item.ToFnc1String()).ToString());

        Assert.False(item.Set(Gs1Ai.ExpirationDate, "261332").Validate().IsValid);
        Assert.Throws<ArgumentException>(() => item.ToFnc1String());
    }

    [Fact]
    public void TryParse_gives_the_data_or_the_error()
    {
        Assert.True(Gs1ElementString.TryParse(Item, out Gs1ElementString elements, out string error));
        Assert.Equal(Item, elements.ToString());
        Assert.Null(error);

        foreach (string text in new[] { null, "", "\u001d", "ABC", "(1)X" })
        {
            Assert.False(Gs1ElementString.TryParse(text, out elements, out error));
            Assert.Null(elements);
            Assert.Equal(Assert.ThrowsAny<ArgumentException>(() => Gs1ElementString.Parse(text)).Message, error);
        }
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => Read().Has(null));
        Assert.Throws<ArgumentNullException>(() => Read().GetValue(null));
        Assert.Throws<ArgumentNullException>(() => Read().Remove(null));
        Assert.Throws<ArgumentNullException>(() => Read().Set(null, "A"));
        Assert.Throws<ArgumentNullException>(() => Read().Set("10", null));
    }

    // A new version of the dictionary fails here until the enum has the same AIs.
    [Fact]
    public void Enum_has_exactly_the_ais_of_the_dictionary()
    {
        var fromDictionary = Gs1SyntaxDictionary.All.Select(d => d.Ai.Length == 4 && d.Ai[0] == '3' ? d.Ai.Substring(0, 3) + "n" : d.Ai).Distinct();
        var fromEnum = Enum.GetValues(typeof(Gs1Ai)).Cast<Gs1Ai>().Select(Gs1ElementString.ToText).ToArray();

        Assert.Equal(232, fromEnum.Length);
        Assert.Equal(fromDictionary.OrderBy(x => x, StringComparer.Ordinal), fromEnum.OrderBy(x => x, StringComparer.Ordinal));
    }

    [Fact]
    public void Enum_names_are_distinct_in_vb_net_too()
    {
        string[] names = Enum.GetNames(typeof(Gs1Ai));
        Assert.Equal(names.Length, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    // The members of a family differ only in the last digit, the number of decimal places.
    [Fact]
    public void Every_family_has_one_title_and_consecutive_last_digits()
    {
        foreach (var family in Gs1SyntaxDictionary.All.Where(d => d.Ai.Length == 4 && d.Ai[0] == '3').GroupBy(d => d.Ai.Substring(0, 3)))
        {
            Assert.Equal(Enumerable.Range(0, family.Count()).Select(n => family.Key + n), family.Select(d => d.Ai).OrderBy(x => x, StringComparer.Ordinal));
            Assert.Single(family.Select(d => d.Title).Distinct());
        }
    }

    [Fact]
    public void Every_enum_member_is_documented_with_its_ai()
    {
        XDocument docs = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "QuietZone.BarcodeCore.xml"));
        var summaries = docs.Descendants("member").ToDictionary(m => (string)m.Attribute("name"), m => ((string)m.Element("summary") ?? "").Trim());

        foreach (Gs1Ai ai in Enum.GetValues(typeof(Gs1Ai)))
            Assert.StartsWith("(" + Gs1ElementString.ToText(ai) + ") ", summaries["F:QuietZone.Gs1Ai." + ai]);
    }
}
