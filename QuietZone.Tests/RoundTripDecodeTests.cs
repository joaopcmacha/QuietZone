using QuietZone;
using ZXing;
using ZXing.OneD;

namespace QuietZone.Tests;

/// <summary>Gera a imagem e le-a com o ZXing: prova que o codigo de barras e legivel e tem o conteudo certo.</summary>
public class RoundTripDecodeTests
{
    [Theory]
    [InlineData(Symbology.Code128ABC, "PJJ123C")]
    [InlineData(Symbology.Code128BAC, "Hello123")]
    [InlineData(Symbology.Code128BAC, "1234567890")]       // so digitos: subset C
    [InlineData(Symbology.Code128BAC, "AB12345678cd")]     // mudancas de subset
    [InlineData(Symbology.Code128AB, "ABC12345678")]
    [InlineData(Symbology.Code128BA, "abc12345678")]
    public void Code128_decodes_to_original_text(Symbology symbology, string value)
    {
        var result = TestHelpers.Decode(TestHelpers.Create(value, symbology), BarcodeFormat.CODE_128);

        Assert.Equal(BarcodeFormat.CODE_128, result.BarcodeFormat);
        Assert.Equal(value, result.Text);
    }

    [Fact]
    public void Gs1128_starts_with_fnc1_and_decodes_fields()
    {
        // GS (char 29) separa campos de comprimento variavel; e codificado como FNC1.
        var value = "0105601234567892" + "10ABC123" + (char)29 + "21SERIAL";
        var result = TestHelpers.Decode(TestHelpers.Create(value, Symbology.GS1128), BarcodeFormat.CODE_128, assumeGs1: true);

        // Com ASSUME_GS1 o ZXing prefixa "]C1" quando ha FNC1 logo a seguir ao Start (assim se distingue GS1-128 de Code 128),
        // e converte o FNC1 do meio em GS (char 29).
        Assert.Equal("]C1" + value, result.Text);
    }

    [Theory]
    [InlineData("ABC-123")]
    [InlineData("HELLO WORLD $/+%")]
    public void Code39_decodes_to_original_text(string value)
    {
        var result = TestHelpers.Decode(TestHelpers.Create(value, Symbology.Code39), BarcodeFormat.CODE_39);

        Assert.Equal(value, result.Text);
    }

    [Fact]
    public void Code39C_check_digit_is_valid_mod43()
    {
        var barcode = TestHelpers.Create("CODE39", Symbology.Code39C);
        var bitmap = TestHelpers.ToBinaryBitmap(barcode);

        // usingCheckDigit: o leitor falha se o digito mod-43 estiver errado e devolve o texto sem ele.
        var result = new Code39Reader(usingCheckDigit: true).decode(bitmap);

        Assert.NotNull(result);
        Assert.Equal("CODE39", result.Text);
    }

    [Theory]
    [InlineData("Abc-1$")]
    public void Code39Full_decodes_extended_ascii(string value)
    {
        var barcode = TestHelpers.Create(value, Symbology.Code39Full);
        var bitmap = TestHelpers.ToBinaryBitmap(barcode);

        var result = new Code39Reader(usingCheckDigit: false, extendedMode: true).decode(bitmap);

        Assert.NotNull(result);
        Assert.Equal(value, result.Text);
    }

    [Fact]
    public void I2of5_decodes_to_original_digits()
    {
        var result = TestHelpers.Decode(TestHelpers.Create("12345678", Symbology.I2of5), BarcodeFormat.ITF);

        Assert.Equal("12345678", result.Text);
    }

    [Fact]
    public void I2of5C_appends_correct_check_digit()
    {
        var result = TestHelpers.Decode(TestHelpers.Create("1234567", Symbology.I2of5C), BarcodeFormat.ITF);

        Assert.Equal("1234567" + TestHelpers.Mod10CheckDigit("1234567"), result.Text);
    }

    // Digitos de controlo conhecidos: 4006381333931 (EAN-13), 036000291452 (UPC-A), 73513537 (EAN-8).
    [Theory]
    [InlineData(Symbology.Ean13, "400638133393", BarcodeFormat.EAN_13, "4006381333931")]
    [InlineData(Symbology.UpcA, "03600029145", BarcodeFormat.UPC_A, "036000291452")]
    [InlineData(Symbology.Ean8, "7351353", BarcodeFormat.EAN_8, "73513537")]
    public void Ean_family_decodes_with_correct_check_digit(Symbology symbology, string input, BarcodeFormat format, string expected)
    {
        var result = TestHelpers.Decode(TestHelpers.Create(input, symbology), format);

        Assert.Equal(expected, result.Text);
    }

    [Theory]
    [InlineData("400638133393")]
    [InlineData("590123412345")]
    public void Ean13_check_digit_matches_independent_mod10(string twelveDigits)
    {
        var result = TestHelpers.Decode(TestHelpers.Create(twelveDigits, Symbology.Ean13), BarcodeFormat.EAN_13);

        Assert.Equal(twelveDigits + TestHelpers.Mod10CheckDigit(twelveDigits), result.Text);
    }
}
