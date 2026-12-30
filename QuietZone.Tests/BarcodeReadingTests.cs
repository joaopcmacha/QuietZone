using QuietZone;

namespace QuietZone.Tests;

/// <summary>Reads the text of a scanner, with the kind of barcode from the identifier, from the program or deduced.</summary>
public class BarcodeReadingTests
{
    private const char Gs = Gs1ElementString.Gs;

    private static string ErrorOf(Action action) => Assert.ThrowsAny<ArgumentException>(action).Message;

    // Every row of the two tables of identifiers in CR-006.
    [Theory]
    [InlineData("]E0", "4006381333931", BarcodeType.Ean13)]
    [InlineData("]E0", "036000291452", BarcodeType.UpcA)]     // without the zero at the start, as a real scanner sent it (PT-08)
    [InlineData("]E0", "04567840", BarcodeType.UpcE)]         // the 8 digits of the barcode, as a real scanner sent it (PT-12)
    [InlineData("]E4", "96385074", BarcodeType.Ean8)]
    [InlineData("]I0", "09506000134352", BarcodeType.Itf14)]
    [InlineData("]I1", "09506000134352", BarcodeType.Itf14)]
    [InlineData("]I3", "123", BarcodeType.Interleaved2of5)]
    [InlineData("]C0", "ABC123", BarcodeType.Code128)]
    [InlineData("]C2", "ABC123", BarcodeType.Code128)]
    [InlineData("]C4", "ABC123", BarcodeType.Code128)]
    [InlineData("]C1", "10ABC", BarcodeType.Gs1128)]
    [InlineData("]e0", "10ABC", BarcodeType.Gs1DataBar)]
    [InlineData("]d2", "10ABC", BarcodeType.Gs1DataMatrix)]
    [InlineData("]Q3", "10ABC", BarcodeType.Gs1QrCode)]
    [InlineData("]J1", "10ABC", BarcodeType.Gs1DotCode)]
    [InlineData("]A0", "ABC-1", BarcodeType.Code39)]
    [InlineData("]A1", "ABC-1", BarcodeType.Code39)]
    [InlineData("]A2", "ABC-1", BarcodeType.Code39)]
    [InlineData("]A3", "ABC-1", BarcodeType.Code39)]
    [InlineData("]A4", "abc", BarcodeType.Code39)]
    [InlineData("]A5", "abc", BarcodeType.Code39)]
    [InlineData("]A7", "abc", BarcodeType.Code39)]
    [InlineData("]d0", "any \u20ac", BarcodeType.DataMatrix)]
    [InlineData("]d1", "any \u20ac", BarcodeType.DataMatrix)]
    [InlineData("]d3", "any \u20ac", BarcodeType.DataMatrix)]
    [InlineData("]d4", "any \u20ac", BarcodeType.DataMatrix)]
    [InlineData("]d6", "any \u20ac", BarcodeType.DataMatrix)]
    [InlineData("]Q0", "any \u20ac", BarcodeType.QrCode)]
    [InlineData("]Q1", "any \u20ac", BarcodeType.QrCode)]
    [InlineData("]Q2", "any \u20ac", BarcodeType.QrCode)]
    [InlineData("]Q5", "any \u20ac", BarcodeType.QrCode)]
    [InlineData("]Q6", "any \u20ac", BarcodeType.QrCode)]
    public void Identifier_gives_the_type(string identifier, string data, BarcodeType expected)
    {
        foreach (string end in new[] { "", "\r", "\n", "\r\n", "\t" })
        {
            BarcodeReading reading = BarcodeReading.Parse(identifier + data + end);
            Assert.Equal(expected, reading.Type);
            Assert.Equal(data, reading.Text);
            Assert.False(reading.IsDeduced);
            Assert.Equal(expected, BarcodeReading.Parse(identifier + data + end, expected).Type);
        }
    }

    [Theory]
    [InlineData("]E1")]
    [InlineData("]E2")]
    [InlineData("]E3")]
    [InlineData("]e1")]
    [InlineData("]e2")]
    [InlineData("]Q4")]
    [InlineData("]d5")]
    public void Rejected_identifier_is_an_error_even_with_a_type(string identifier)
    {
        Assert.Contains(identifier + " are not supported", ErrorOf(() => BarcodeReading.Parse(identifier + "10ABC")));
        Assert.Contains(identifier + " are not supported", ErrorOf(() => BarcodeReading.Parse(identifier + "10ABC", BarcodeType.Gs1128)));
    }

    [Theory]
    [InlineData("]E04006381333931", BarcodeType.Ean8)]
    [InlineData("]C110ABC", BarcodeType.Gs1QrCode)]
    [InlineData("]C010ABC", BarcodeType.Gs1128)]
    [InlineData("]I3123", BarcodeType.Itf14)]
    public void Type_that_disagrees_with_the_identifier_is_an_error(string text, BarcodeType type)
    {
        Assert.Contains("is not of the type " + type, ErrorOf(() => BarcodeReading.Parse(text, type)));
    }

    [Theory]
    [InlineData("]E00036000291452", BarcodeType.UpcA)]
    [InlineData("]E00012345000058", BarcodeType.UpcE)]
    [InlineData("]C110ABC", BarcodeType.Gs1DataBar)]
    [InlineData("]C110ABC", BarcodeType.Gs1Composite)]
    [InlineData("]e010ABC", BarcodeType.Gs1Composite)]
    [InlineData("]I11234", BarcodeType.Interleaved2of5)]
    [InlineData("]I01234", BarcodeType.Interleaved2of5)]
    public void Type_can_be_more_exact_than_the_identifier(string text, BarcodeType type)
    {
        BarcodeReading reading = BarcodeReading.Parse(text, type);
        Assert.Equal(type, reading.Type);
        Assert.Equal(text.Substring(3), reading.Text);
    }

    [Fact]
    public void Ean_identifier_with_12_digits_checks_the_check_digit()
    {
        Assert.Contains("check digit", ErrorOf(() => BarcodeReading.Parse("]E0036000291453")));
        Assert.Contains("13 digits", ErrorOf(() => BarcodeReading.Parse("]E003600029145")));
    }

    [Fact]
    public void Ean_identifier_with_8_digits_is_a_upc_e_with_a_correct_check_digit()
    {
        Assert.Equal("(01)00045670000080", BarcodeReading.Parse("]E004567840").ToGs1ElementString().ToString());
        Assert.Contains("check digit", ErrorOf(() => BarcodeReading.Parse("]E004567841")));
        Assert.Contains("UpcE", ErrorOf(() => BarcodeReading.Parse("]E096385074")));     // an EAN-8 has the identifier ]E4
    }

    [Fact]
    public void Unknown_identifier_needs_the_type()
    {
        Assert.Contains("]L0 is not known", ErrorOf(() => BarcodeReading.Parse("]L0ABC")));
        Assert.Equal("ABC", BarcodeReading.Parse("]L0ABC", BarcodeType.QrCode).Text);
        Assert.Contains("]C9 is not known", ErrorOf(() => BarcodeReading.Parse("]C9ABC")));
    }

    [Theory]
    [InlineData("ABC123")]
    [InlineData("10ABC")]
    [InlineData("90123")]
    [InlineData("4006381333932")]           // wrong check digit
    [InlineData("3103001500")]              // a weight has nothing that proves it is GS1
    [InlineData("17261332")]                // month 13
    [InlineData("0109506000134353")]
    [InlineData("(01)09506000134352")]      // parentheses are not in the barcode
    [InlineData("\u0664006381333931")]
    [InlineData("0ABCDEFG")]                // 8 characters that start with 0, like a UPC-E
    [InlineData("0123456X")]
    [InlineData("0\u0661\u0662\u0663\u0664\u0665\u0666\u0667")]
    [InlineData("ftp://example.com")]
    [InlineData("]")]
    [InlineData("]Hello")]
    [InlineData("")]
    public void Data_that_proves_nothing_is_an_error(string text)
    {
        Assert.False(BarcodeReading.TryParse(text, out BarcodeReading reading, out string error));
        Assert.Null(reading);
        Assert.Contains("could not be identified", error);
    }

    // The table of deducing in CR-006, in the order of the rules.
    [Theory]
    [InlineData("https://example.com/01/09506000134352", BarcodeType.QrCode)]
    [InlineData("http://example.com/page", BarcodeType.QrCode)]
    [InlineData("HTTPS://EXAMPLE.COM/PAGE", BarcodeType.QrCode)]
    [InlineData("4006381333931", BarcodeType.Ean13)]
    [InlineData("0036000291452", BarcodeType.Ean13)]
    [InlineData("036000291452", BarcodeType.UpcA)]
    [InlineData("19506000134359", BarcodeType.Itf14)]
    [InlineData("96385074", BarcodeType.Ean8)]
    [InlineData("01234558", BarcodeType.Ean8)]            // also correct as UPC-E
    [InlineData("04567840", BarcodeType.UpcE)]
    [InlineData("0109506000134352", BarcodeType.Gs1128)]
    [InlineData("010950600013435210ABC", BarcodeType.Gs1128)]
    [InlineData("1726123110ABC", BarcodeType.Gs1128)]
    [InlineData("10ABC\u001d21S1", BarcodeType.Gs1128)]
    public void Type_is_deduced_from_the_data(string text, BarcodeType expected)
    {
        BarcodeReading reading = BarcodeReading.Parse(text + "\r");
        Assert.Equal(expected, reading.Type);
        Assert.True(reading.IsDeduced);
        Assert.Equal(text, reading.Text);
        Assert.False(BarcodeReading.Parse(text, expected).IsDeduced);
    }

    [Fact]
    public void Unknown_identifier_is_not_deduced()
    {
        Assert.Contains("]L0 is not known", ErrorOf(() => BarcodeReading.Parse("]L00109506000134352")));
        Assert.False(BarcodeReading.Parse("]L00109506000134352", BarcodeType.Gs1128).IsDeduced);
    }

    [Fact]
    public void Data_that_starts_with_a_bracket_is_not_cut()
    {
        Assert.Equal("]Hello", BarcodeReading.Parse("]Hello", BarcodeType.QrCode).Text);
        Assert.Equal("]", BarcodeReading.Parse("]", BarcodeType.Code128).Text);
    }

    [Fact]
    public void Reading_without_data_is_an_error()
    {
        Assert.Contains("no data", ErrorOf(() => BarcodeReading.Parse("]C1\r\n")));
        Assert.Contains("no data", ErrorOf(() => BarcodeReading.Parse("\r", BarcodeType.QrCode)));
        Assert.Throws<ArgumentNullException>(() => BarcodeReading.Parse(null));
        Assert.False(BarcodeReading.TryParse(null, out _, out _));
        Assert.Contains("does not exist", ErrorOf(() => BarcodeReading.Parse("A", (BarcodeType)99)));
    }

    // The example of CR-006.
    [Fact]
    public void Gs1_reading_answers_questions_with_text_and_enum()
    {
        BarcodeReading reading = BarcodeReading.Parse("]C1010950600013435231030015001726020010ABC\r\n");
        Assert.True(reading.Has(Gs1Ai.BatchLot));
        Assert.True(reading.Has("310n"));
        Assert.False(reading.Has("21"));
        Assert.Equal("ABC", reading.GetValue(Gs1Ai.BatchLot));
        Assert.Equal("ABC", reading.GetValue("10"));
        Assert.Null(reading.GetValue(Gs1Ai.SerialNumber));
        Assert.Equal(1.5m, reading.GetDecimal(Gs1Ai.NetWeightKg));
        Assert.Equal(1.5m, reading.GetDecimal("310n"));
        Assert.Equal(new DateTime(2026, 2, 28), reading.GetDate(Gs1Ai.ExpirationDate));
        Assert.Equal("(01)09506000134352(3103)001500(17)260200(10)ABC", reading.ToGs1ElementString().ToString());
    }

    [Fact]
    public void Other_typed_questions_are_answered()
    {
        BarcodeReading reading = BarcodeReading.Parse("]d2375" + Gs + "3912978999" + Gs + "70032612312359" + Gs + "7007261230261231");
        Assert.Equal(5, reading.GetInt32("37"));
        Assert.Equal(5, reading.GetInt32(Gs1Ai.ContainedCount));
        Assert.Equal(9.99m, reading.GetAmount("391n").Value.Value);
        Assert.Equal("978", reading.GetAmount(Gs1Ai.AmountPayableWithCurrency).Value.Currency);
        Assert.Equal(new DateTime(2026, 12, 31, 23, 59, 0), reading.GetDateTime("7003"));
        Assert.Equal(new DateTime(2026, 12, 31), reading.GetDate("7003"));
        Assert.Equal(reading.GetDateTime("7003"), reading.GetDateTime(Gs1Ai.ExpirationDateTime));
        Assert.Equal(new DateTime(2026, 12, 30), reading.GetDateRange("7007").Value.Start);
        Assert.Equal(new DateTime(2026, 12, 31), reading.GetDateRange(Gs1Ai.HarvestDate).Value.End);
    }

    [Fact]
    public void Changing_the_element_string_does_not_change_the_reading()
    {
        BarcodeReading reading = BarcodeReading.Parse("]C110ABC");
        reading.ToGs1ElementString().Set("10", "NEW");
        Assert.Equal("ABC", reading.GetValue("10"));
        Assert.Equal("(10)ABC", reading.ToGs1ElementString().ToString());
    }

    [Theory]
    [InlineData("0109506000134353", "check digit")]
    [InlineData("(01)09506000134352", "no parentheses")]
    [InlineData("0109506000134352XX", "no GS1 AI at position 17")]
    [InlineData("17261332", "month")]
    [InlineData("\u001d", "empty")]
    public void Invalid_gs1_data_is_an_error(string data, string expected)
    {
        foreach (BarcodeType type in new[] { BarcodeType.Gs1128, BarcodeType.Gs1DataBar, BarcodeType.Gs1Composite, BarcodeType.Gs1DataMatrix, BarcodeType.Gs1QrCode, BarcodeType.Gs1DotCode })
            Assert.Contains(expected, ErrorOf(() => BarcodeReading.Parse(data, type)));
    }

    [Fact]
    public void Digital_link_answers_like_a_gs1_128()
    {
        const string uri = "https://example.com/01/09506000134352/10/ABC?17=261231";
        foreach (BarcodeReading reading in new[] { BarcodeReading.Parse("]Q1" + uri), BarcodeReading.Parse("]d1" + uri), BarcodeReading.Parse(uri, BarcodeType.QrCode) })
        {
            Assert.Equal(uri, reading.Text);
            Assert.Equal("ABC", reading.GetValue(Gs1Ai.BatchLot));
            Assert.Equal(new DateTime(2026, 12, 31), reading.GetDate("17"));
            Assert.Equal("(01)09506000134352(10)ABC(17)261231", reading.ToGs1ElementString().ToString());
        }
        // 37 needs 02, which can be in another barcode of the same item.
        Assert.True(BarcodeReading.Parse("]Q1https://example.com/00/395060001343520001?37=5").Has("37"));
    }

    [Theory]
    [InlineData("]Q1Hello", "not marked as GS1")]
    [InlineData("]d1010950600013435210ABC", "not marked as GS1")]     // GS1 data in a barcode that is not GS1
    [InlineData("]Q1https://example.com/page", "not a GS1 Digital Link")]
    [InlineData("]Q1http://example.org/gtin/05412345000013/EIiDChplbFkzcAMcW5qmg", "compressed")]
    [InlineData("]Q1https://example.com/01/09506000134353", "check digit")]
    [InlineData("]C0ABC", "Code128 has no GS1 equivalent")]
    [InlineData("]A0ABC", "Code39 has no GS1 equivalent")]
    [InlineData("]I3123", "Interleaved2of5 has no GS1 equivalent")]
    public void Data_without_gs1_equivalent_is_read_but_not_converted(string text, string expected)
    {
        BarcodeReading reading = BarcodeReading.Parse(text);
        Assert.Equal(text.Substring(3), reading.Text);
        Assert.False(reading.Has("01"));
        Assert.Null(reading.GetValue("01"));
        Assert.Null(reading.GetDecimal("310n"));
        string error = ErrorOf(() => reading.ToGs1ElementString());
        Assert.Contains(expected, error);
    }

    [Theory]
    [InlineData("4006381333931", BarcodeType.Ean13, "04006381333931")]
    [InlineData("96385074", BarcodeType.Ean8, "00000096385074")]
    [InlineData("036000291452", BarcodeType.UpcA, "00036000291452")]
    [InlineData("0036000291452", BarcodeType.UpcA, "00036000291452")]
    [InlineData("19506000134359", BarcodeType.Itf14, "19506000134359")]
    [InlineData("0000096385074", BarcodeType.Ean13, "00000096385074")]     // an EAN-8 that the scanner expanded
    [InlineData("9771234567898", BarcodeType.Ean13, "09771234567898")]
    [InlineData("9521234567899", BarcodeType.Ean13, "09521234567899")]
    // The four examples of the standard, figures 5-15 to 5-18.
    [InlineData("01234558", BarcodeType.UpcE, "00012345000058")]
    [InlineData("04567840", BarcodeType.UpcE, "00045670000080")]
    [InlineData("03456703", BarcodeType.UpcE, "00034000005673")]
    [InlineData("09847531", BarcodeType.UpcE, "00098400000751")]
    [InlineData("012345000058", BarcodeType.UpcE, "00012345000058")]
    [InlineData("0012345000058", BarcodeType.UpcE, "00012345000058")]
    public void Gtin_has_no_ais_but_has_a_gs1_equivalent(string text, BarcodeType type, string gtin)
    {
        BarcodeReading reading = BarcodeReading.Parse(text, type);
        Assert.Equal(text, reading.Text);
        Assert.False(reading.Has("01"));
        Assert.Equal("(01)" + gtin, reading.ToGs1ElementString().ToString());
        Assert.True(reading.ToGs1ElementString().Validate().IsValid);
    }

    // Tables 1-4 and 1-5 of the standard, and figure 2-1 for the UPC-E.
    [Theory]
    [InlineData("0201234567899", BarcodeType.Ean13)]
    [InlineData("0401234567893", BarcodeType.Ean13)]
    [InlineData("2123456789010", BarcodeType.Ean13)]
    [InlineData("9801234567892", BarcodeType.Ean13)]
    [InlineData("9811234567891", BarcodeType.Ean13)]
    [InlineData("9831234567899", BarcodeType.Ean13)]
    [InlineData("9912345678909", BarcodeType.Ean13)]
    [InlineData("0000000123457", BarcodeType.Ean13)]
    [InlineData("200123456788", BarcodeType.UpcA)]
    [InlineData("000001234565", BarcodeType.UpcA)]
    [InlineData("01234565", BarcodeType.Ean8)]
    [InlineData("21234569", BarcodeType.Ean8)]
    [InlineData("12123456789017", BarcodeType.Itf14)]
    [InlineData("00100052", BarcodeType.UpcE)]
    [InlineData("00799997", BarcodeType.UpcE)]
    [InlineData("00110004", BarcodeType.UpcE)]
    [InlineData("00599902", BarcodeType.UpcE)]
    [InlineData("00000000", BarcodeType.UpcE)]
    [InlineData("00099907", BarcodeType.UpcE)]
    public void Number_that_is_not_a_gtin_is_read_but_not_converted(string text, BarcodeType type)
    {
        BarcodeReading reading = BarcodeReading.Parse(text, type);
        Assert.Equal(text, reading.Text);
        Assert.Contains("is not a GTIN", ErrorOf(() => reading.ToGs1ElementString()));
    }

    [Theory]
    [InlineData("4006381333932", BarcodeType.Ean13, "check digit")]
    [InlineData("400638133393", BarcodeType.Ean13, "13 digits")]
    [InlineData("400638133393A", BarcodeType.Ean13, "13 digits")]
    [InlineData("\u0664006381333931", BarcodeType.Ean13, "13 digits")]
    [InlineData("4006381333931", BarcodeType.UpcA, "12 digits")]
    [InlineData("96385075", BarcodeType.Ean8, "check digit")]
    [InlineData("01234559", BarcodeType.UpcE, "check digit")]
    [InlineData("11234558", BarcodeType.UpcE, "start with 0")]
    [InlineData("1234", BarcodeType.Itf14, "give the type Interleaved2of5")]
    [InlineData("]I1123", BarcodeType.Interleaved2of5, "even")]
    [InlineData("12A4", BarcodeType.Interleaved2of5, "Only digits")]
    [InlineData("\u20ac", BarcodeType.Code128, "does not exist")]
    [InlineData("\u00e9", BarcodeType.Code39, "does not exist")]
    [InlineData("]A0abc", BarcodeType.Code39, "does not exist")]
    public void Data_that_the_type_does_not_allow_is_an_error(string text, BarcodeType type, string expected)
    {
        Assert.Contains(expected, ErrorOf(() => BarcodeReading.Parse(text, type)));
    }

    // Any text gives a reading or a message, never another exception.
    [Fact]
    public void Any_text_gives_a_reading_or_an_argument_error()
    {
        var random = new Random(6);
        const string alphabet = "]CEeIQdAJ0123456789()%/?&=;#:.- httpsABCabc\u001d\r\n\t\u00e9\u20ac";
        string[] starts = { "", "]C1", "]Q1https://a.pt/01/09506000134352", "]d1http://", "]E0", "01", "https://a.pt/01/" };
        for (int i = 0; i < 20000; i++)
        {
            string text = starts[random.Next(starts.Length)] + new string(Enumerable.Range(0, random.Next(20)).Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
            BarcodeType? type = random.Next(17) is int n && n < 16 ? (BarcodeType)n : null;
            if (!BarcodeReading.TryParse(text, out BarcodeReading reading, out string error, type)) Assert.NotEmpty(error);
            else if (reading.IsDeduced && (type != null || text.StartsWith("]C1", StringComparison.Ordinal))) Assert.Fail(text);
            else Assert.EndsWith(reading.Text, text.TrimEnd('\r', '\n', '\t'));
        }
    }
}
