using System.Text.RegularExpressions;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>GS1 Digital Link sobre o motor GS1: todos os AIs, regras entre AIs, modo relaxado e conversao de element strings.</summary>
public class Gs1DigitalLinkEngineTests
{
    private const string Gtin = "09506000134352";
    private const Gs1Validation NoAssociations = Gs1Validation.All & ~Gs1Validation.Associations;   // os vetores de URI do motor nao as verificam

    private static string[][] Vectors(string kind) => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Resources", "gs1-engine-vectors.tsv"))
        .Skip(2).Select(l => l.Replace("<GS>", "\u001d").Split('\t')).Where(v => v[0] == kind).ToArray();

    private static string ErrorOr(Func<string> action)
    {
        try { return action(); }
        catch (ArgumentException) { return "error"; }
    }

    [Fact]
    public void Reference_engine_uris_are_read_with_the_same_data()
    {
        string[][] vectors = Vectors("Uri");
        Assert.Equal(83, vectors.Length);
        foreach (string[] v in vectors)
        {
            string domain = "";
            string actual = ErrorOr(() =>
            {
                Gs1DigitalLink link = Gs1DigitalLink.Parse(v[1], NoAssociations);
                domain = link.Domain;
                return Regex.Replace(link.ToString(), "&unknown[0-9]?=[0-9]+", "");   // parametros que nao sao AIs: o motor ignora-os
            });
            string expected = v[2] == "error" ? "error" : Gs1ElementString.Parse(v[2]).ToDigitalLink(domain, NoAssociations).ToString();
            Assert.True(expected == actual, v[1] + " => " + actual);
        }
    }

    [Fact]
    public void Reference_engine_element_strings_give_the_same_uri()
    {
        string[][] vectors = Vectors("ToUri");
        Assert.Equal(19, vectors.Length);
        foreach (string[] v in vectors)
        {
            string domain = v[2].StartsWith("https://id.gs1.org") ? Gs1DigitalLink.DefaultDomain : "https://example.com";
            string actual = ErrorOr(() => Gs1ElementString.Parse(v[1]).ToDigitalLink(domain, NoAssociations).ToString());
            Assert.True(v[2] == actual, v[1] + " => " + actual);
        }
    }

    // Norma 1.1.1, seccao 6.
    [Theory]
    [InlineData("https://id.gs1.org/01/00614141123452")]
    [InlineData("https://id.gs1.org/01/00614141123452/22/2A")]
    [InlineData("https://id.gs1.org/01/00614141123452/10/ABC123")]
    [InlineData("https://id.gs1.org/01/00614141123452/21/12345")]
    [InlineData("https://id.gs1.org/01/00614141123452/10/ABC1/21/12345?17=180426")]
    [InlineData("https://id.gs1.org/01/00614141123452?3103=000195")]
    [InlineData("https://id.gs1.org/00/106141412345678908")]
    [InlineData("https://id.gs1.org/00/106141412345678908?02=00614141123452&10=ABC123&37=25")]
    [InlineData("https://id.gs1.org/414/0614141123452")]
    [InlineData("https://id.gs1.org/414/0614141123452/254/32a%2Fb")]
    public void Examples_of_the_standard_round_trip(string uri) => Assert.Equal(uri, Gs1DigitalLink.Parse(uri).ToString());

    [Theory]
    [InlineData("(01)09506000134352(10)ABC123(17)261231", "/01/09506000134352/10/ABC123?17=261231")]
    [InlineData("(17)261231(10)ABC123(01)09506000134352", "/01/09506000134352/10/ABC123?17=261231")]
    [InlineData("(01)09506000134352(235)ABC", "/01/09506000134352/235/ABC")]                          // sequencia alternativa
    [InlineData("(01)09506000134352(235)ABC(10)DEF", "/01/09506000134352/235/ABC?10=DEF")]           // com 235 no caminho, 10 e um atributo
    [InlineData("(414)0614141123452(7040)1ABC", "/414/0614141123452/7040/1ABC")]
    [InlineData("(415)0614141123452(8020)A/1", "/415/0614141123452/8020/A%2F1")]
    public void Element_string_becomes_a_uri(string text, string path) =>
        Assert.Equal("https://id.gs1.org" + path, Gs1ElementString.Parse(text).ToDigitalLink().ToString());

    private static Gs1ErrorCode[] Codes(Gs1DigitalLink link) => link.Validate().Errors.Select(e => e.Code).ToArray();

    [Fact]
    public void Each_rule_reports_its_code_and_blocks_the_uri()
    {
        var missing = new Gs1DigitalLink("415", "0614141123452");   // 415 pede o 8020
        Assert.Equal([Gs1ErrorCode.MissingRequired], Codes(missing));
        Assert.Throws<ArgumentException>(() => missing.ToString());
        Assert.Throws<ArgumentException>(() => QrCodeBarcode.FromDigitalLink(missing));
        Assert.Empty(Codes(missing.Set("8020", "R1")));

        Assert.Equal([Gs1ErrorCode.UriKey], Codes(new Gs1DigitalLink("410", "0614141123452")));
        Assert.Contains(Gs1ErrorCode.UriQualifierOrder, Codes(Gs1DigitalLink.ForGtin(Gtin).Set("235", "A").Set("21", "B")));
        Assert.Contains(Gs1ErrorCode.Excluded, Codes(Gs1DigitalLink.ForGtin(Gtin).Set("37", "5")));

        Assert.Contains("cannot be used in the URI", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin(Gtin).Set("8200", "http://a.pt")).Message);
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin(Gtin).Set("01", Gtin));   // ja e a chave
    }

    [Fact]
    public void Relaxed_rules_accept_any_key_order_and_attribute_but_not_bad_values()
    {
        var link = new Gs1DigitalLink("10", "ABC") { Validation = Gs1Validation.Relaxed };
        Assert.Equal("https://id.gs1.org/10/ABC?8200=http%3A%2F%2Fa.pt", link.Set("8200", "http://a.pt").ToString());
        Assert.Throws<ArgumentException>(() => link.Set("17", "261331"));
        Assert.Throws<ArgumentException>(() => link.Set("9999", "1"));
        link.Validation = Gs1Validation.All;
        Assert.Throws<ArgumentException>(() => link.ToString());

        const string outOfOrder = "https://a.pt/01/09506000134352/21/X/10/Y";
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse(outOfOrder));
        Assert.Equal("https://a.pt/01/09506000134352/10/Y/21/X", Gs1DigitalLink.Parse(outOfOrder, Gs1Validation.Relaxed).ToString());

        const string anyKey = "https://a.pt/p/410/0614141123452/10/Y?linkType=pip";
        Assert.False(Gs1DigitalLink.TryParse(anyKey, out _, out _));
        Assert.True(Gs1DigitalLink.TryParse(anyKey, out var parsed, out _, Gs1Validation.Relaxed));
        Assert.Equal("410", parsed.KeyAi);
        Assert.Equal("https://a.pt/p/410/0614141123452?10=Y&linkType=pip", parsed.ToString());
        Assert.False(Gs1DigitalLink.TryParse("https://a.pt/01/09506000134353", out _, out _, Gs1Validation.Relaxed));
    }

    [Theory]
    [InlineData("/10/A/10/A", "/10/A")]
    [InlineData("/10/A/10/B", "/10/B")]
    [InlineData("/10/A/21/S1/10/B", "/10/B/21/S1")]
    [InlineData("/10/A?10=B", "/10/B")]
    [InlineData("/10/A?lot=B", "/10/B")]
    [InlineData("?17=261231&17=271231", "?17=271231")]
    public void Last_value_of_a_repeated_ai_replaces_the_one_before(string data, string expected)
    {
        const string uri = "https://a.pt/01/09506000134352";
        Assert.Equal(uri + expected, Gs1DigitalLink.Parse(uri + data).ToString());
        Assert.Equal(uri + expected, Gs1DigitalLink.Parse(uri + data, Gs1Validation.Relaxed).ToString());
    }

    // The same operation in Gs1ElementString has to give the same data.
    [Theory]
    [InlineData("3103", "001500", "3102", "000150")]
    [InlineData("3922", "1299", "3920", "13")]
    [InlineData("10", "A", "10", "B")]
    [InlineData("3103", "001500", "3202", "000150")]
    public void Set_replaces_the_same_ais_as_in_an_element_string(string first, string value, string second, string other)
    {
        Gs1DigitalLink link = Gs1DigitalLink.ForGtin("09506000134352").Set(first, value).Set(second, other);
        Assert.Equal(new Gs1ElementString().Set("01", "09506000134352").Set(first, value).Set(second, other).ToString(), link.ToGs1ElementString().ToString());
    }

    [Theory]
    [InlineData("02", "96385074")]
    [InlineData("02", "036000291452")]
    [InlineData("02", "4006381333931")]
    [InlineData("03", "4006381333931")]
    public void Set_fills_the_same_gtins_as_in_an_element_string(string ai, string gtin)
    {
        var link = new Gs1DigitalLink("10", "A") { Validation = Gs1Validation.Relaxed };
        Assert.Equal(new Gs1ElementString().Set("10", "A").Set(ai, gtin).ToString(), link.Set(ai, gtin).ToGs1ElementString().ToString());
    }

    [Fact]
    public void Null_is_an_argument_null_error_as_in_an_element_string()
    {
        Gs1DigitalLink link = Gs1DigitalLink.ForGtin("09506000134352");
        Assert.Equal("ai", Assert.Throws<ArgumentNullException>(() => link.Set(null!, "A")).ParamName);
        Assert.Throws<ArgumentNullException>(() => link.Set("10", null!));
        Assert.Throws<ArgumentNullException>(() => Gs1DigitalLink.ForGtin(null!));
    }

    [Fact]
    public void Set_with_a_wrong_value_changes_nothing()
    {
        Gs1DigitalLink link = Gs1DigitalLink.ForGtin("09506000134352").Set("3103", "001500");
        Assert.Throws<ArgumentException>(() => link.Set("3102", "15"));
        Assert.Equal("(01)09506000134352(3103)001500", link.ToGs1ElementString().ToString());
    }

    // Two weights that were read are an error, and not only the last one without warning.
    [Fact]
    public void Data_that_was_read_with_two_weights_is_an_error()
    {
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse("https://a.pt/01/09506000134352?3103=001500&3102=000150"));
        Assert.Throws<ArgumentException>(() => Gs1ElementString.Parse("(01)09506000134352(3103)001500(3102)000150").ToDigitalLink().ToString());
    }

    [Fact]
    public void Repeated_key_or_element_string_with_two_values_is_an_error()
    {
        const string uri = "https://a.pt/01/09506000134352";
        Assert.Equal(uri, Gs1DigitalLink.Parse(uri + "?01=09506000134352").ToString());
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse(uri + "?01=04006381333931", Gs1Validation.Relaxed));
        Assert.Equal("https://a.pt/10/A", Gs1DigitalLink.Parse("https://a.pt/10/A?lot=A", Gs1Validation.Relaxed).ToString());   // the short name of the key
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse("https://a.pt/10/A?lot=B", Gs1Validation.Relaxed));
        Assert.Throws<ArgumentException>(() => Gs1ElementString.Parse("(01)09506000134352(10)A(10)B").ToDigitalLink(validation: Gs1Validation.Relaxed));
    }

    [Fact]
    public void Qr_from_an_element_string_link_reads_back()
    {
        Gs1DigitalLink link = Gs1ElementString.Parse("(01)09506000134352(21)a/b?c&d(4300)A%20B(00)106141412345678908").ToDigitalLink("https://example.com/x");
        using var image = QrCodeBarcode.FromDigitalLink(link).Image;
        string text = TestHelpers.DecodeQr(image).Text;
        Assert.Equal(link.ToString(), text);
        Assert.Equal(text, Gs1DigitalLink.Parse(text).ToString());
    }

    [Theory]
    [InlineData("https://example.com/01/09506000134352", "(01)09506000134352")]
    [InlineData("https://example.com/gtin/9506000134352/lot/A%2F1/ser/S1?exp=261231&3103=001500", "(01)09506000134352(10)A/1(21)S1(17)261231(3103)001500")]
    [InlineData("https://example.com/shop/01/09506000134352?17=261231&10=ABC&linkType=all&color=red", "(01)09506000134352(10)ABC(17)261231")]
    [InlineData("https://example.com/00/195060001343521233", "(00)195060001343521233")]
    public void Link_becomes_an_element_string(string uri, string expected)
    {
        Assert.Equal(expected, Gs1DigitalLink.Parse(uri, Gs1Validation.Relaxed).ToGs1ElementString().ToString());
    }

    [Fact]
    public void Reference_engine_uris_keep_the_same_data_as_element_strings()
    {
        int read = 0;
        foreach (string[] v in Vectors("Uri").Where(v => v[2] != "error"))
        {
            Gs1DigitalLink link = Gs1DigitalLink.Parse(v[1], NoAssociations);
            Gs1ElementString elements = link.ToGs1ElementString();
            Assert.Equal(SortedElements(Gs1ElementString.Parse(v[2])), SortedElements(elements));
            Assert.Equal(SortedElements(elements), SortedElements(elements.ToDigitalLink(link.Domain, NoAssociations).ToGs1ElementString()));
            read++;
        }
        Assert.True(read > 20, read + " URIs");
    }

    private static string[] SortedElements(Gs1ElementString elements) =>
        elements.Elements.Select(e => e.Key + "=" + e.Value).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();

    [Fact]
    public void Link_that_was_read_can_be_changed()
    {
        Gs1DigitalLink link = Gs1DigitalLink.Parse("https://example.com/01/09506000134352/10/ABC?17=261231");
        Gs1ElementString item = link.ToGs1ElementString().Set(Gs1Ai.BatchLot, "NEW").Remove(Gs1Ai.ExpirationDate).Set(Gs1Ai.SerialNumber, "S1");
        Assert.Equal("https://example.com/01/09506000134352/10/NEW/21/S1", item.ToDigitalLink(link.Domain).ToString());
        Assert.Equal("https://example.com/01/09506000134352/10/ABC?17=261231", link.ToString());
    }

    // The first two are the examples of the GS1 Digital Link Standard 1.1.1, 8.7.1 and 8.7.2.
    [Theory]
    [InlineData("http://example.org/gtin/05412345000013/EIiDChplbFkzcAMcW5qmg", "The URI is a compressed")]
    [InlineData("http://example.org/DgnYUc1gmji3NU0IREGFDTK2LJm", "The URI is not a GS1 Digital Link, or it is a compressed one")]
    [InlineData("https://id.gs1.org/shop/01/05412345000013/EIiDChplbFkzcAMcW5qmg/?linkType=all", "The URI is a compressed")]
    [InlineData("https://id.gs1.org/shipTo/9506000134352/EIiD-_", "The URI is a compressed")]
    [InlineData("https://example.com/01/09506000134352/lot", "The URI is not a GS1 Digital Link")]
    [InlineData("https://example.com/01/09506000134352/page.html", "The URI is not a GS1 Digital Link")]
    [InlineData("https://example.com/", "The URI is not a GS1 Digital Link")]
    [InlineData("https://example.com", "The URI is not a GS1 Digital Link")]
    public void Compressed_uri_has_a_clear_error(string uri, string expected)
    {
        foreach (Gs1Validation validation in new[] { Gs1Validation.All, Gs1Validation.Relaxed })
        {
            Assert.False(Gs1DigitalLink.TryParse(uri, out _, out string error, validation));
            Assert.StartsWith(expected, error);
        }
    }
}
