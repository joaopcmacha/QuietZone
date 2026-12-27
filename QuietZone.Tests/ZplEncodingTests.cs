using QuietZone;

namespace QuietZone.Tests;

/// <summary>
/// Valores de referencia do ZPL. Prefixos do comando ^BC da Zebra: >9 = Start A, >: = Start B, >; = Start C,
/// >5 = muda para C, >6 = muda para B, >7 = muda para A, >8 = FNC1, >0, >< e >= = os proprios caracteres ">", "^" e "~".
/// </summary>
public class ZplEncodingTests
{
    [Theory]
    [InlineData(Symbology.Code128BAC, "Hello123", ">:Hello123")]
    [InlineData(Symbology.Code128BAC, "1234567890", ">;1234567890")]
    [InlineData(Symbology.Code128BAC, "A>B", ">:A>0B")]
    [InlineData(Symbology.Code128BAC, "A>123456", ">:A>0>5123456")]
    [InlineData(Symbology.Code128BAC, "A^B~C", ">:A><B>=C")]
    [InlineData(Symbology.GS1128, "(01)09506000134352(10)A>8B", ">;>8010950600013435210>6A>08B")]
    [InlineData(Symbology.Code128ABC, "Ab\u0001x", ">:Ab>765>6x")]     // PT-09: o subconjunto A escreve-se em pares de algarismos
    [InlineData(Symbology.Code39, "ABC-123", "ABC-123")]
    [InlineData(Symbology.Code39C, "ABC-123", "ABC-123")]       // PT-10: o digito de controlo pede-se a impressora, com ^B3N,Y
    [InlineData(Symbology.I2of5, "12345678", "12345678")]
    [InlineData(Symbology.UpcA, "03600029145", "03600029145")]  // ^BU: 11 digitos
    [InlineData(Symbology.Ean8, "7351353", "7351353")]          // ^B8: 7 digitos
    [InlineData(Symbology.Ean13, "400638133393", "400638133393")]   // ^BE: 12 digitos
    [InlineData(Symbology.Ean13, "5901234123457", "590123412345")]  // com o digito de controlo, que a impressora acrescenta
    public void ZplEncode_matches_reference(Symbology symbology, string value, string expected)
    {
        Assert.Equal(expected, new LinearBarcode(value, symbology).ZplEncode);
    }

    [Fact]
    public void Gs1128_separator_is_fnc1_and_leading_or_trailing_gs_is_ignored()
    {
        char gs = (char)29;

        Assert.Equal(">:>810ABC123>821SERIAL", new LinearBarcode("10ABC123" + gs + "21SERIAL", Symbology.GS1128) { Gs1Rules = Gs1Validation.Relaxed }.ZplEncode);
        Assert.Equal(">:>810ABC", new LinearBarcode(gs + "10ABC" + gs, Symbology.GS1128) { Gs1Rules = Gs1Validation.Relaxed }.ZplEncode);
    }
}
