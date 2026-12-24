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
    [InlineData("nao-existe", Symbology.Code128BAC)] // desconhecido cai no Code 128 por omissao
    public void Symbology_name_is_case_insensitive_with_code128_default(string name, Symbology expected)
    {
        Assert.Equal(expected, new LinearBarcode("123456789012", name).Symbology);
    }

    [Fact]
    public void Code39_replaces_unsupported_characters_with_space()
    {
        var barcode = new LinearBarcode("ab#c", Symbology.Code39);
        _ = barcode.MinimumPointWidth;

        Assert.Equal("AB C", barcode.Encoder.EncodedValue);
    }
}
