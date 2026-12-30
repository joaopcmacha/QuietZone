using QuietZone;

namespace QuietZone.Tests;

/// <summary>GS1 Digital Link (norma 1.1.1): construcao, validacao, leitura e QR.</summary>
public class Gs1DigitalLinkTests
{
    [Fact]
    public void Canonical_example_from_the_standard_pads_gtin_and_uses_numeric_ai()
    {
        // 5.11: https://id.gs1.org/gtin/614141123452/cpv/2A -> https://id.gs1.org/01/00614141123452/22/2A
        var link = Gs1DigitalLink.ForGtin("614141123452").Set("cpv", "2A");
        Assert.Equal("https://id.gs1.org/01/00614141123452/22/2A", link.ToString());
    }

    [Fact]
    public void Qualifiers_follow_standard_order_and_attributes_are_sorted()
    {
        var link = Gs1DigitalLink.ForGtin("09506000134352")
            .Set("21", "XYZ").Set("lot", "ABC123").Set("17", "261231").Set("15", "251231");
        Assert.Equal("https://id.gs1.org/01/09506000134352/10/ABC123/21/XYZ?15=251231&17=261231", link.ToString());
    }

    [Fact]
    public void Special_characters_are_percent_encoded()
    {
        var link = Gs1DigitalLink.ForGtin("09506000134352").Set("10", "A/B&1");
        Assert.Equal("https://id.gs1.org/01/09506000134352/10/A%2FB%261", link.ToString());
    }

    [Theory]
    [InlineData("09506000134353")]    // check digit
    [InlineData("0950600013435")]     // length 13 is fine, but this check digit is wrong
    [InlineData("095060001343")]      // 12 digits, wrong check digit
    [InlineData("1234567")]           // length
    [InlineData("0950600013435A")]    // characters
    public void Bad_gtin_is_rejected(string gtin) => Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin(gtin));

    [Fact]
    public void Bad_values_are_rejected()
    {
        var link = Gs1DigitalLink.ForGtin("09506000134352");
        Assert.Throws<ArgumentException>(() => link.Set("10", new string('A', 21)));   // too long
        Assert.Throws<ArgumentException>(() => link.Set("10", "a b"));                 // space not in the 82-character set
        Assert.Throws<ArgumentException>(() => link.Set("17", "261331"));              // month 13
        Assert.Throws<ArgumentException>(() => link.Set("17", "2612"));                // length
        Assert.Throws<ArgumentException>(() => link.Set("9999", "1"));                 // unknown AI
        Assert.Throws<ArgumentException>(() => link.Set("254", "1"));                  // GLN extension does not qualify a GTIN
        Assert.Throws<ArgumentException>(() => link.SetExtension("12345", "x"));       // numeric name reserved
        Assert.Throws<ArgumentException>(() => link.SetExtension("linkType", "x"));
        Assert.Throws<ArgumentException>(() => new Gs1DigitalLink("nope", "1"));
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin("09506000134352", "ftp://x"));
    }

    [Fact]
    public void Other_keys_check_their_own_digits()
    {
        Assert.Equal("https://id.gs1.org/00/106141411234567897", new Gs1DigitalLink("sscc", "106141411234567897").ToString());
        Assert.Throws<ArgumentException>(() => new Gs1DigitalLink("sscc", "106141411234567890"));
        Assert.Equal("https://id.gs1.org/414/9501101020917/254/32a%2FB",
            new Gs1DigitalLink("gln", "9501101020917").Set("glnx", "32a/B").ToString());
    }

    [Fact]
    public void Custom_domain_with_path_and_extension()
    {
        var link = Gs1DigitalLink.ForGtin("09506000134352", "https://example.com/dl/").SetExtension("src", "a b");
        Assert.Equal("https://example.com/dl/01/09506000134352?src=a%20b", link.ToString());
    }

    [Theory]
    [InlineData("https://example.com\r\n")]
    [InlineData("https://example.com\t/dl")]
    [InlineData("https://example.com/\u0085")]
    [InlineData("https://example.com/%ZZ")]
    [InlineData("https://example.com/%4")]
    [InlineData("https://example.com\\dl")]
    [InlineData("https://example.com/%FF")]      // not UTF-8
    public void Domain_that_would_give_a_wrong_uri_is_an_error(string domain)
    {
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin("09506000134352", domain));
        Assert.Equal("https://example.com/%C3%A7/01/09506000134352", Gs1DigitalLink.ForGtin("09506000134352", "https://example.com/%C3%A7").ToString());
    }

    // Digital Link Standard 1.1.1, 5.9: in the query, only lot, exp and expdt are short names of AIs. The others are free parameters.
    [Theory]
    [InlineData("ser")]
    [InlineData("cpv")]
    [InlineData("refno")]
    public void Short_name_of_the_path_is_a_free_parameter_in_the_query(string name)
    {
        string uri = "https://example.com/01/09506000134352?" + name + "=X1";
        Assert.Equal(uri, Gs1DigitalLink.ForGtin("09506000134352", "https://example.com").SetExtension(name, "X1").ToString());
        foreach (Gs1Validation rules in new[] { Gs1Validation.All, Gs1Validation.Relaxed })
        {
            Gs1DigitalLink link = Gs1DigitalLink.Parse(uri, rules);
            Assert.Equal(uri, link.ToString());
            Assert.Equal("(01)09506000134352", link.ToGs1ElementString().ToString());
        }
    }

    [Theory]
    [InlineData("lot")]
    [InlineData("exp")]
    [InlineData("expdt")]
    public void Extension_cannot_have_the_short_name_of_an_AI(string name)
    {
        foreach (Gs1Validation rules in new[] { Gs1Validation.All, Gs1Validation.Relaxed })
        {
            Gs1DigitalLink link = Gs1DigitalLink.ForGtin("09506000134352");
            link.Validation = rules;
            Assert.Throws<ArgumentException>(() => link.SetExtension(name, "261231"));
        }
    }

    [Fact]
    public void Parse_round_trips_and_normalizes()
    {
        const string canonical = "https://example.com/dl/01/09506000134352/10/ABC123/21/XYZ?17=261231&3103=000500";
        Assert.Equal(canonical, Gs1DigitalLink.Parse(canonical).ToString());

        // Short names, 12-digit GTIN, ';' separator, trailing slash, lot as a query parameter.
        var link = Gs1DigitalLink.Parse("https://id.gs1.org/gtin/614141123452/cpv/2A/?exp=261231;lot=B%2F1");
        Assert.Equal("https://id.gs1.org/01/00614141123452/22/2A/10/B%2F1?17=261231", link.ToString());
    }

    [Theory]
    [InlineData("id.gs1.org/01/09506000134352")]                       // no scheme
    [InlineData("https://id.gs1.org/09506000134352")]                  // no key
    [InlineData("https://id.gs1.org/01/09506000134352/21/X/10/Y")]     // qualifiers out of order
    [InlineData("https://id.gs1.org/01/09506000134352?01=04006381333931")]     // another value for the key
    [InlineData("https://id.gs1.org/%ZZ/01/09506000134352")]           // bad percent-encoding before the key
    [InlineData("https://id.gs1.org/01/09506000134352/10")]            // missing value
    [InlineData("https://id.gs1.org/01/09506000134352?17")]            // not name=value
    [InlineData("https://id.gs1.org/01/09506000134352?9999=1")]        // numeric but unknown
    [InlineData("https://id.gs1.org/01/09506000134352/10/%G1")]        // bad percent-encoding
    [InlineData("https://id.gs1.org/01/09506000134352#x")]             // fragment
    public void Invalid_uri_is_rejected(string uri)
    {
        Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse(uri));
        Assert.False(Gs1DigitalLink.TryParse(uri, out var link, out var error));
        Assert.Null(link);
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Qr_holds_the_uri_and_is_not_gs1_qr_mode()
    {
        var link = Gs1DigitalLink.ForGtin("09506000134352").Set("10", "ABC123").Set("17", "261231");
        using var image = QrCodeBarcode.FromDigitalLink(link).Image;
        Assert.Equal(link.ToString(), TestHelpers.DecodeQr(image).Text);

        Assert.False(QrCodeBarcode.FromDigitalLink(link).Gs1);
        Assert.Equal("MA," + link, QrCodeBarcode.FromDigitalLink(link).ZplEncode);
        Assert.Throws<ArgumentException>(() => QrCodeBarcode.FromDigitalLink("https://id.gs1.org/01/09506000134353"));
    }

    [Theory]
    [InlineData("\U0001F600")]             // face
    [InlineData("%F0%9F%98%80")]           // the same, percent-encoded
    [InlineData("a\u2705b")]               // check mark, one char in UTF-16
    [InlineData("\u2764\uFE0F")]           // heart, with the selector that makes it an emoji
    [InlineData("1\uFE0F\u20E3")]          // keycap
    [InlineData("\U0001F1F5\U0001F1F9")]   // flag
    public void Emoji_is_an_error(string text)
    {
        string uri = "https://id.gs1.org/01/09506000134352?";

        Assert.Contains("Emojis", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse(uri + "note=" + text)).Message);
        Assert.Contains("Emojis", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse(uri + text + "=1")).Message);
        string plain = Uri.UnescapeDataString(text);
        Assert.Contains("Emojis", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin("09506000134352").SetExtension("note", plain)).Message);
        Assert.Contains("Emojis", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin("09506000134352", "https://example.com/" + text)).Message);
    }

    [Theory]
    [InlineData("caf\u00E9")]
    [InlineData("\u6F22\u5B57")]
    [InlineData("\U00020BB7")]             // a Chinese character that takes two chars in UTF-16, like the emojis
    [InlineData("\u20AC \u2122")]
    public void Other_characters_in_an_extension_are_kept(string text)
    {
        string uri = Gs1DigitalLink.Parse("https://id.gs1.org/01/09506000134352?note=" + text).ToString();

        Assert.Equal("https://id.gs1.org/01/09506000134352?note=" + Uri.EscapeDataString(text), uri);
    }

    [Theory]
    [InlineData("%FF")]
    [InlineData("%C3")]           // the first half of "é"
    [InlineData("%ED%A0%80")]     // half of a surrogate pair
    public void Bytes_that_are_not_utf8_are_an_error(string text)
    {
        const string uri = "https://id.gs1.org/01/09506000134352?";
        Assert.Contains("UTF-8", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse(uri + "note=" + text)).Message);
        Assert.False(Gs1DigitalLink.TryParse(uri + text + "=1", out _, out string error));
        Assert.Contains("UTF-8", error);
    }

    [Fact]
    public void Half_of_a_surrogate_pair_is_an_error()
    {
        string half = "a" + (char)0xD842;
        Gs1DigitalLink link = Gs1DigitalLink.ForGtin("09506000134352");
        Assert.Contains("Unicode", Assert.Throws<ArgumentException>(() => link.SetExtension("note", half)).Message);
        Assert.Contains("Unicode", Assert.Throws<ArgumentException>(() => link.SetExtension(half, "1")).Message);
        Assert.Contains("Unicode", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.ForGtin("09506000134352", "https://example.com/" + half)).Message);
        Assert.Contains("Unicode", Assert.Throws<ArgumentException>(() => Gs1DigitalLink.Parse("https://id.gs1.org/01/09506000134352?note=" + half)).Message);
    }

    [Fact]
    public void The_replacement_character_itself_is_valid() =>
        Assert.EndsWith("?note=%EF%BF%BD", Gs1DigitalLink.Parse("https://id.gs1.org/01/09506000134352?note=%EF%BF%BD").ToString());
}
