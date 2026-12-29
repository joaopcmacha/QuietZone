using QuietZone;
using ZXing;

namespace QuietZone.Tests;

/// <summary>GS1-128 com o motor GS1: entrada com parenteses ou em bruto, validacao antes de gerar e texto legivel.</summary>
public class Gs1128Tests
{
    private const string Gs = "\u001d";
    private const string Valid = "(01)09506000134352(17)261231(10)ABC123(21)1";
    private const string Incomplete = "(10)ABC(21)1";   // 10 e 21 pedem um 01 (ou outro AI): so passa no modo relaxado

    // Usos que geram o codigo de barras; todos tem de validar.
    private static readonly Action<LinearBarcode>[] Outputs =
        [b => _ = b.Image, b => _ = b.Vectors, b => _ = b.ZplEncode, b => _ = b.MinimumPointWidth, b => b.SaveImage("png")];

    [Theory]
    [InlineData(Valid, "0109506000134352" + "17261231" + "10ABC123" + Gs + "211")]
    [InlineData("(01)09506000134352(3103)001250(3922)1299(10)A%B", "0109506000134352" + "3103001250" + "39221299" + Gs + "10A%B")]
    [InlineData(@"(01)09506000134352(21)a\(b)c", "0109506000134352" + "21a(b)c")]
    public void Both_forms_give_the_same_barcode_and_read_back(string text, string raw)
    {
        LinearBarcode fromText = TestHelpers.Create(text, Symbology.GS1128), fromRaw = TestHelpers.Create(raw, Symbology.GS1128);

        Assert.Equal("]C1" + raw, TestHelpers.Decode(fromText, BarcodeFormat.CODE_128, assumeGs1: true).Text);
        Assert.Equal(fromRaw.Image.Read(i => i.Bytes), fromText.Image.Read(i => i.Bytes));
        Assert.Equal(fromRaw.ZplEncode, fromText.ZplEncode);
        Assert.Equal(raw, fromText.Encoder.EncodedValue);
    }

    [Theory]
    [InlineData("(01)09506000134353")]            // digito de controlo errado
    [InlineData("0109506000134352" + "10ABC\u00e7")] // fora do ASCII: antes passava a espaco
    [InlineData("ABC")]                           // nao e GS1
    [InlineData(Incomplete)]
    public void Invalid_data_is_rejected_by_every_output(string value)
    {
        foreach (Action<LinearBarcode> output in Outputs)
            Assert.Throws<ArgumentException>(() => output(new LinearBarcode(value, Symbology.GS1128)));
    }

    [Fact]
    public void Relaxed_rules_allow_incomplete_items_and_a_change_of_rules_validates_again()
    {
        LinearBarcode barcode = TestHelpers.Create(Incomplete, Symbology.GS1128);
        barcode.Gs1Rules = Gs1Validation.Relaxed;
        foreach (Action<LinearBarcode> output in Outputs) output(barcode);
        Assert.Equal("]C1" + "10ABC" + Gs + "211", TestHelpers.Decode(barcode, BarcodeFormat.CODE_128, assumeGs1: true).Text);

        barcode.Gs1Rules = Gs1Validation.All;
        Assert.Throws<ArgumentException>(() => barcode.Image);
    }

    // Gen Specs 5.4.4.3: 48 caracteres, com AIs e separadores mas sem parenteses, seja qual for o modo.
    [Theory]
    [InlineData(Gs1Validation.All)]
    [InlineData(Gs1Validation.Relaxed)]
    public void More_than_48_characters_are_rejected(Gs1Validation rules)
    {
        string max = "(01)09506000134352(10)ABC1234(21)" + new string('S', 20);
        string raw48 = "0109506000134352" + "10ABC1234" + Gs + "21" + new string('S', 20);
        string raw49 = "0109506000134352" + "10ABC12345" + Gs + "21" + new string('S', 20);
        Assert.Equal((48, 49), (raw48.Length, raw49.Length));

        LinearBarcode barcode = TestHelpers.Create(max, Symbology.GS1128);
        barcode.Gs1Rules = rules;
        foreach (string value in new[] { max, raw48, Gs + raw48 + Gs })   // o GS nas pontas nao e codificado
        {
            barcode.ValueToEncode = value;
            foreach (Action<LinearBarcode> output in Outputs) output(barcode);
        }
        barcode.ValueToEncode = raw48;
        Assert.Equal("]C1" + raw48, TestHelpers.Decode(barcode, BarcodeFormat.CODE_128, assumeGs1: true).Text);

        foreach (string value in new[] { raw49, "(01)09506000134352(10)ABC12345(21)" + new string('S', 20) })
        {
            barcode.ValueToEncode = value;
            foreach (Action<LinearBarcode> output in Outputs)
                Assert.Contains("49 characters", Assert.Throws<ArgumentException>(() => output(barcode)).Message);
        }

        // O GS1 QR nao tem este limite.
        using var qr = new QrCodeBarcode(raw49) { Gs1 = true }.Image;
        Assert.Equal(raw49, TestHelpers.DecodeQr(qr).Text);
    }

    [Fact]
    public void Ais_are_encoded_in_the_recommended_order_unless_it_is_ignored()
    {
        const string outOfOrder = "(10)ABC(17)261231(01)09506000134352", inOrder = "(01)09506000134352(17)261231(10)ABC";
        LinearBarcode barcode = TestHelpers.Create(outOfOrder, Symbology.GS1128), expected = TestHelpers.Create(inOrder, Symbology.GS1128);
        Assert.Equal(expected.Image.Read(i => i.Bytes), barcode.Image.Read(i => i.Bytes));
        Assert.Equal(expected.ZplEncode, barcode.ZplEncode);
        Assert.Equal(outOfOrder, barcode.ValueToEncode);

        barcode.Gs1Rules = Gs1Validation.All | Gs1Validation.IgnoreOrder;
        Assert.Equal("]C1" + "10ABC" + Gs + "17261231" + "0109506000134352", TestHelpers.Decode(barcode, BarcodeFormat.CODE_128, assumeGs1: true).Text);
    }

    [Fact]
    public void Other_symbologies_are_not_validated() =>
        Assert.Equal(Incomplete, TestHelpers.Decode(TestHelpers.Create(Incomplete, Symbology.Code128BAC), BarcodeFormat.CODE_128).Text);

    // Gen Specs 4.14: AIs entre parenteses e sem separadores. Compara a imagem com a de um texto dado a mao.
    [Fact]
    public void Human_readable_line_shows_the_ais_in_parentheses_and_follows_the_value()
    {
        static LinearBarcode WithLabel(string value, string label = "")
        {
            LinearBarcode barcode = TestHelpers.Create(value, Symbology.GS1128);
            barcode.Encoder.SetHumanReadablePosition("Below");
            barcode.Encoder.HumanReadableValue = label;
            return barcode;
        }

        string raw = "0109506000134352" + "17261231" + "10ABC123" + Gs + "211";
        LinearBarcode automatic = WithLabel(raw), byHand = WithLabel(raw, Valid);
        Assert.Equal(byHand.Image.Read(i => i.Bytes), automatic.Image.Read(i => i.Bytes));
        Assert.NotEqual(WithLabel(raw, "OUTRO TEXTO").Image.Read(i => i.Bytes), automatic.Image.Read(i => i.Bytes));

        // O Encoder guarda a altura minima da imagem anterior, por isso o termo de comparacao passa pela mesma sequencia.
        automatic.ValueToEncode = byHand.ValueToEncode = @"(01)09506000134352(10)A\(B)";
        byHand.Encoder.HumanReadableValue = "(01)09506000134352(10)A(B)";
        Assert.Equal(byHand.Image.Read(i => i.Bytes), automatic.Image.Read(i => i.Bytes));
    }
}
