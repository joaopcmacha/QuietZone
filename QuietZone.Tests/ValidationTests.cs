using System.Globalization;
using QuietZone;

namespace QuietZone.Tests;

public class ValidationTests
{
    [Fact]
    public void Null_value_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => new LinearBarcode(null!, Symbology.Code128BAC));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_value_cannot_render(string value)
    {
        var barcode = new LinearBarcode(value, Symbology.Code128BAC);

        Assert.Throws<InvalidOperationException>(() => barcode.Image);
        Assert.Throws<InvalidOperationException>(() => barcode.Vectors);
        Assert.Throws<InvalidOperationException>(() => barcode.ZplEncode);
        Assert.Throws<InvalidOperationException>(() => barcode.MinimumPointWidth);
    }

    [Fact]
    public void Undefined_rotation_is_rejected()
    {
        var barcode = new LinearBarcode("A", Symbology.Code128BAC);

        Assert.Throws<ArgumentOutOfRangeException>(() => barcode.Encoder.Rotation = (Rotation)45);
    }

    [Fact]
    public void Dpi_is_clamped_to_supported_range()
    {
        var encoder = new LinearBarcode("A", Symbology.Code128BAC).Encoder;

        encoder.Dpi = 1000;
        Assert.Equal(600, encoder.Dpi);
        Assert.True(encoder.DpiChanged);

        encoder.Dpi = 0;
        Assert.Equal(1, encoder.Dpi);
    }

    [Fact]
    public void BarcodeHeight_is_clamped_to_supported_range()
    {
        var encoder = new LinearBarcode("A", Symbology.Code128BAC).Encoder;

        encoder.BarcodeHeight = 5000;
        Assert.Equal(2400, encoder.BarcodeHeight);

        encoder.BarcodeHeight = -3;
        Assert.Equal(1, encoder.BarcodeHeight);
    }

    [Theory]
    [InlineData("ean13", Symbology.Ean13)]
    [InlineData("GS1128", Symbology.GS1128)]
    [InlineData("Code39C", Symbology.Code39C)]
    public void Symbology_name_is_case_insensitive(string name, Symbology expected)
    {
        Assert.Equal(expected, new LinearBarcode("123456789012", name).Symbology);
    }

    [Theory]
    [InlineData(Symbology.Code128BAC, "Pe\u00E7a", "U+00E7", 3)]
    [InlineData(Symbology.Code39Full, "a\u20AC", "U+20AC", 2)]
    [InlineData(Symbology.Code39, "ab#c", "U+0023", 3)]
    [InlineData(Symbology.Code39C, "A\tB", "U+0009", 2)]
    [InlineData(Symbology.I2of5, "1O3456", "U+004F", 2)]
    [InlineData(Symbology.I2of5C, "12.34", "U+002E", 3)]
    [InlineData(Symbology.Ean13, "59O1234123457", "U+004F", 3)]
    [InlineData(Symbology.UpcA, "03600029145\u0662", "U+0662", 12)]
    [InlineData(Symbology.Ean8, "7351353\n", "U+000A", 8)]
    public void Character_that_cannot_be_encoded_is_an_error(Symbology symbology, string value, string code, int position)
    {
        var barcode = new LinearBarcode(value, symbology);

        string message = Assert.Throws<ArgumentException>(() => barcode.ZplEncode).Message;
        Assert.Contains(code, message);
        Assert.Contains("position " + position + " ", message);
        Assert.Throws<ArgumentException>(() => barcode.Image);
    }

    [Fact]
    public void Undefined_symbology_is_an_error() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new LinearBarcode("1", (Symbology)99));

    [Theory]
    [InlineData(Symbology.Code39)]
    [InlineData(Symbology.Code128BAC)]
    [InlineData(Symbology.Ean13)]
    public void Null_value_has_no_zpl(Symbology symbology)
    {
        Assert.Throws<InvalidOperationException>(() => new LinearBarcode("1", symbology) { ValueToEncode = null! }.ZplEncode);
    }

    [Fact]
    public void Spaces_and_hyphens_between_digits_are_ignored()
    {
        var barcode = new LinearBarcode("12-34 56", Symbology.I2of5);

        Assert.Equal("123456", barcode.ZplEncode);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("tr-TR")]       // in Turkish, the upper case of i is not I
    public void Code39_letters_become_upper_case_in_any_culture(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            Assert.Equal("ABCI1", new LinearBarcode("abci1", Symbology.Code39).ZplEncode);
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Theory]
    [InlineData(Symbology.Code128BAC)]
    [InlineData(Symbology.Code39)]
    [InlineData(Symbology.I2of5)]
    public void Value_too_long_for_the_maximum_width_is_an_error(Symbology symbology)
    {
        var barcode = new LinearBarcode(new string('7', 3000), symbology);

        Assert.Contains("too long", Assert.Throws<ArgumentException>(() => barcode.ZplEncode).Message);
        Assert.Contains("too long", Assert.Throws<ArgumentException>(() => barcode.MinimumPointWidth).Message);
    }

    // Before the limit, 5000 characters gave an internal error and 8000 ended the process.
    [Theory]
    [InlineData(5000)]
    [InlineData(1000000)]
    public void Long_value_that_changes_subset_all_the_time_is_an_error(int length)
    {
        var value = new System.Text.StringBuilder().Insert(0, "a\u0001", length / 2).ToString();

        Assert.Contains("too long", Assert.Throws<ArgumentException>(() => new LinearBarcode(value, Symbology.Code128BAC).ZplEncode).Message);
    }
}
