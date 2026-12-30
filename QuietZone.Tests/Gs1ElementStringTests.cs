using QuietZone;

namespace QuietZone.Tests;

/// <summary>Element strings GS1: leitura e escrita com parenteses e em bruto (FNC1), e o GS1 QR Code gerado a partir delas.</summary>
public class Gs1ElementStringTests
{
    private const string Gs = "\u001d";
    private const string Text = "(01)09506000134352(10)ABC123(17)261231";
    private const string Raw = "0109506000134352" + "10ABC123" + Gs + "17261231";

    private static readonly string[][] Vectors = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Resources", "gs1-engine-vectors.tsv"))
        .Skip(2).Select(l => l.Replace("<GS>", Gs).Split('\t')).ToArray();

    [Fact]
    public void Reference_engine_vectors_with_parentheses_give_the_same_raw_data()
    {
        string[][] vectors = Vectors.Where(v => v[0] == "Parentheses").ToArray();
        Assert.Equal(27, vectors.Length);
        foreach (string[] v in vectors)
        {
            string actual;
            try { actual = Gs1ElementString.Parse(v[1]).ToFnc1String(); }
            catch (ArgumentException) { actual = "error"; }
            Assert.True(v[2] == actual, v[1] + " => " + actual);
        }
    }

    [Fact]
    public void Reference_engine_vectors_of_raw_data_give_the_same_result()
    {
        string[][] vectors = Vectors.Where(v => v[0] == "Raw").ToArray();
        Assert.Equal(77, vectors.Length);
        foreach (string[] v in vectors)
        {
            bool valid;
            try { valid = Gs1ElementString.Parse(v[1]).Validate(Gs1Validation.Relaxed).IsValid; }
            catch (ArgumentException) { valid = false; }
            Assert.True(valid == (v[2] == ""), v[1]);
        }
    }

    [Fact]
    public void Both_forms_give_the_same_elements_and_convert_to_each_other()
    {
        var built = new Gs1ElementString().Add("01", "09506000134352").Add("10", "ABC123").Add("17", "261231");
        foreach (Gs1ElementString es in new[] { built, Gs1ElementString.Parse(Text), Gs1ElementString.Parse(Raw), Gs1ElementString.Parse(Gs + Raw + Gs) })
        {
            Assert.Equal(["01=09506000134352", "10=ABC123", "17=261231"], es.Elements.Select(e => e.Key + "=" + e.Value));
            Assert.Equal(Text, es.ToString());
            Assert.Equal(Raw, es.ToFnc1String());
            Assert.True(es.Validate().IsValid);
        }
    }

    [Fact]
    public void Parenthesis_inside_a_value_is_escaped()
    {
        var es = new Gs1ElementString().Add("01", "09506000134352").Add("10", "A(17)B");
        Assert.Equal(@"(01)09506000134352(10)A\(17)B", es.ToString());
        Assert.Equal(es.Elements, Gs1ElementString.Parse(es.ToString()).Elements);
        Assert.Equal("010950600013435210A(17)B", es.ToFnc1String());
    }

    // O Parse em bruto procura o AI com 2, 3 e 4 digitos, por isso nenhum AI pode ser o inicio de outro.
    [Fact]
    public void No_ai_is_the_beginning_of_another()
    {
        string[] ais = Gs1SyntaxDictionary.All.Select(d => d.Ai).ToArray();
        Assert.DoesNotContain(ais, a => ais.Any(b => b != a && b.StartsWith(a, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(Gs)]
    [InlineData("(01")]
    [InlineData("(01)09506000134352(10)A(B)C")]          // parentese por escapar
    [InlineData("0509506000134352")]                     // nao existe o AI 05
    [InlineData("0109506000134352" + Gs + Gs + "10A")]   // elemento vazio
    [InlineData("0109506000134352" + "1")]               // resto que nao chega para um AI
    public void Text_that_cannot_be_split_is_rejected(string text) => Assert.Throws<ArgumentException>(() => Gs1ElementString.Parse(text));

    // Sem esta verificacao, um valor curto ou com GS seria lido como outros AIs.
    [Theory]
    [InlineData("11", "2612")]
    [InlineData("10", "A" + Gs + "21B")]
    [InlineData("9999", "1")]
    public void Raw_data_is_not_written_from_values_with_a_wrong_format(string ai, string value) =>
        Assert.Throws<ArgumentException>(() => new Gs1ElementString().Add(ai, value).Add("20", "01").ToFnc1String());

    // General Specifications 26.0: 3.5.4 (AI 235), 3.1 (the key first) and 7.8.6.3 (predefined lengths before the others).
    [Theory]
    [InlineData("(10)ABC123(17)261231(01)09506000134352", Gs1Validation.All, "01095060001343521726123110ABC123")]
    [InlineData("10ABC123" + Gs + "17261231" + "0109506000134352", Gs1Validation.All, "01095060001343521726123110ABC123")]
    [InlineData("(10)ABC123(17)261231(01)09506000134352", Gs1Validation.All | Gs1Validation.IgnoreOrder, "10ABC123" + Gs + "172612310109506000134352")]
    [InlineData("(10)ABC123(17)261231(01)09506000134352", Gs1Validation.Relaxed, "10ABC123" + Gs + "172612310109506000134352")]
    [InlineData("(21)1(10)A(01)09506000134352", Gs1Validation.All, "0109506000134352211" + Gs + "10A")]      // the same group: the order given
    [InlineData("(01)09506000134352(235)1AB1xyz", Gs1Validation.All, "2351AB1xyz" + Gs + "0109506000134352")]
    [InlineData("(37)24(02)09506000134352(00)106141411234567897", Gs1Validation.Relaxed & ~Gs1Validation.IgnoreOrder, "0209506000134352001061414112345678973724")]
    [InlineData("0109506000134352" + Gs + "10A", Gs1Validation.All, "0109506000134352" + Gs + "10A")]         // in order: the raw data as it is
    public void Valid_data_is_in_the_recommended_order_unless_it_is_ignored(string text, Gs1Validation rules, string expected) =>
        Assert.Equal(expected, Gs1ElementString.ToValidData(text, rules));

    [Fact]
    public void The_order_is_not_a_validation_error_and_the_data_keeps_the_order_given()
    {
        const string text = "(10)ABC(01)09506000134352";
        var es = Gs1ElementString.Parse(text);
        Assert.True(es.Validate().IsValid);
        Assert.Equal("10ABC" + Gs + "0109506000134352", es.ToFnc1String());

        QrCodeBarcode qr = QrCodeBarcode.FromElementString(es);
        using (var image = qr.Image) Assert.Equal("0109506000134352" + "10ABC", TestHelpers.DecodeQr(image).Text);
        qr.Gs1Rules |= Gs1Validation.IgnoreOrder;
        using (var image = qr.Image) Assert.Equal("10ABC" + Gs + "0109506000134352", TestHelpers.DecodeQr(image).Text);
        Assert.Equal(text, es.ToString());
    }

    [Theory]
    [InlineData("(01)09506000134352(17)261231(10)ABC123(21)1")]
    [InlineData("(01)09506000134352(3103)001250(3922)1299(10)A%B")]      // fixos e variaveis misturados
    [InlineData("(00)095060001343520000(4300)ACME%20LDA(4307)PT")]
    [InlineData(@"(01)09506000134352(21)a\(b)c!""&'*+,-./:;<")]
    [InlineData("(01)09506000134352(10)A%B")]                            // so caracteres do modo alfanumerico, com "%"
    [InlineData("(01)09506000134352(20)01")]                             // so algarismos
    public void Gs1_qr_reads_back_as_the_same_elements(string text)
    {
        var es = Gs1ElementString.Parse(text);
        QrCodeBarcode[] barcodes = [QrCodeBarcode.FromElementString(es), new QrCodeBarcode(text) { Gs1 = true }, new QrCodeBarcode(es.ToFnc1String()) { Gs1 = true }];
        foreach (QrCodeBarcode barcode in barcodes)
        {
            using var image = barcode.Image;
            var result = TestHelpers.DecodeQr(image);
            Assert.Equal("]Q3", result.ResultMetadata[ZXing.ResultMetadataType.SYMBOLOGY_IDENTIFIER]);
            Assert.Equal(es.ToFnc1String(), result.Text);
            Assert.Equal(es.ToString(), Gs1ElementString.Parse(result.Text).ToString());
        }
    }

    [Fact]
    public void Gs1_qr_is_validated_when_generated_and_relaxed_mode_allows_incomplete_items()
    {
        var qr = QrCodeBarcode.FromElementString(new Gs1ElementString().Add("10", "ABC").Add("21", "1"));
        Assert.Equal(Gs1Validation.All, qr.Gs1Rules);
        Assert.Contains("AI 10: This AI must be used together with", Assert.Throws<ArgumentException>(() => qr.Image).Message);
        Assert.Throws<ArgumentException>(() => qr.ZplEncode);

        qr.Gs1Rules = Gs1Validation.Relaxed;
        using var image = qr.Image;
        Assert.Equal("10ABC" + Gs + "211", TestHelpers.DecodeQr(image).Text);
        Assert.Equal("MA,>810ABC" + Gs + "211", qr.ZplEncode);

        Assert.Throws<ArgumentException>(() => new QrCodeBarcode("(01)09506000134353") { Gs1 = true, Gs1Rules = 0 }.Image);   // digito de controlo errado
        Assert.Throws<ArgumentNullException>(() => QrCodeBarcode.FromElementString(null));
    }

    // Read from a printer on 2026-12-30: "%" came out as GS, and ">8" after the start as text.
    [Fact]
    public void Gs1_zpl_rejects_data_that_looks_like_the_separator()
    {
        Assert.Throws<InvalidOperationException>(() => new QrCodeBarcode("(01)09506000134352(10)A%B") { Gs1 = true }.ZplEncode);
        Assert.Equal("MA,>8010950600013435210A>8B", new QrCodeBarcode("(01)09506000134352(10)A>8B") { Gs1 = true }.ZplEncode);
        Assert.Equal("MA,A%B", new QrCodeBarcode("A%B").ZplEncode);
    }

    // The printer takes ">8" at the start for FNC1, so a plain QR would be a GS1 QR Code without it.
    [Fact]
    public void Zpl_of_a_plain_qr_that_starts_like_a_gs1_qr_is_an_error()
    {
        var qr = new QrCodeBarcode(">8abc");
        Assert.Contains("\">8\"", Assert.Throws<InvalidOperationException>(() => qr.ZplEncode).Message);
        using SkiaSharp.SKBitmap image = qr.Image;   // the image has no such problem
        Assert.Equal("MA,a>8", new QrCodeBarcode("a>8").ZplEncode);
        Assert.Equal("MA,>9", new QrCodeBarcode(">9").ZplEncode);
    }
}
