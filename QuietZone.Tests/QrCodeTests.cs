using QuietZone;
using SkiaSharp;

namespace QuietZone.Tests;

/// <summary>QR Code (CR-001). Leitura de volta com o ZXing, um leitor independente do gerador (QRCoder).</summary>
public class QrCodeTests : IDisposable
{
    private readonly string _dir = TestHelpers.CreateTempDirectory();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static string Decode(QrCodeBarcode qr)
    {
        using var image = qr.Image;
        return TestHelpers.DecodeQr(image).Text;
    }

    // A matriz e a mesma em qualquer escala, mas o ZXing deteta mal alguns simbolos grandes a certos tamanhos de modulo.
    private static string DecodeAtAnyScale(string text, QrErrorCorrection level)
    {
        foreach (int moduleSize in new[] { 2, 3, 5 })
        {
            try { return Decode(new QrCodeBarcode(text, level) { ModuleSize = moduleSize }); }
            catch (Xunit.Sdk.NotNullException) { }
        }
        throw new Xunit.Sdk.XunitException($"ZXing nao leu o simbolo ({level}, {text.Length} caracteres) em nenhuma escala");
    }

    [Fact]
    public void Qr_decodes_to_original_ascii_text() => Assert.Equal("Hello123", Decode(new QrCodeBarcode("Hello123")));

    [Fact]
    public void Qr_decodes_to_original_utf8_text()
    {
        const string text = "Pão de açúcar — 5 € ção";
        Assert.Equal(text, Decode(new QrCodeBarcode(text)));
    }

    [Fact]
    public void Qr_decodes_long_text()
    {
        string text = string.Concat(Enumerable.Repeat("https://example.com/item/12345?x=", 30));
        Assert.Equal(text, Decode(new QrCodeBarcode(text)));
    }

    [Theory]
    [InlineData("L")]
    [InlineData("M")]
    [InlineData("Q")]
    [InlineData("H")]
    public void Qr_decodes_at_each_error_correction_level(string level)
    {
        var qr = new QrCodeBarcode("Hello123", (QrErrorCorrection)Enum.Parse(typeof(QrErrorCorrection), level));
        Assert.Equal("Hello123", Decode(qr));
    }

    // Versao 1 = 21x21 modulos; com zona de silencio de 4 modulos de cada lado.
    [Fact]
    public void Qr_module_grid_has_expected_size_for_version()
    {
        var qr = new QrCodeBarcode("01234567", QrErrorCorrection.L) { ModuleSize = 5 };
        using var image = qr.Image;
        Assert.Equal((21 + 8) * 5, image.Width);
        Assert.Equal(image.Width, image.Height);
    }

    [Fact]
    public void Qr_image_has_quiet_zone_of_four_modules()
    {
        var qr = new QrCodeBarcode("01234567", QrErrorCorrection.L) { ModuleSize = 5 };
        using var image = qr.Image;
        // O canto superior esquerdo do localizador e sempre escuro, logo depois dos 4 modulos brancos.
        Assert.Equal(SKColors.White, image.GetPixel(4 * 5 - 1, 4 * 5 - 1));
        Assert.Equal(SKColors.Black, image.GetPixel(4 * 5, 4 * 5));

        qr.Quietzone = false;
        using var bare = qr.Image;
        Assert.Equal(21 * 5, bare.Width);
        Assert.Equal(SKColors.Black, bare.GetPixel(0, 0));
    }

    [Fact]
    public void Qr_png_has_phys_chunk_with_dpi()
    {
        var path = Path.Combine(_dir, "qr.png");
        new QrCodeBarcode("Hello123") { Dpi = 300 }.SaveToFile(path);
        var bytes = File.ReadAllBytes(path);
        int phys = bytes.AsSpan().IndexOf("pHYs"u8);
        Assert.True(phys > 0, "PNG sem chunk pHYs");
        // 300 dpi = 11811 pixels/metro
        uint ppm = (uint)(bytes[phys + 4] << 24 | bytes[phys + 5] << 16 | bytes[phys + 6] << 8 | bytes[phys + 7]);
        Assert.Equal(11811u, ppm);
    }

    [Theory]
    [InlineData(Rotation.Rotate90)]
    [InlineData(Rotation.Rotate180)]
    [InlineData(Rotation.Rotate270)]
    public void Qr_rotated_image_is_still_readable(Rotation rotation)
    {
        Assert.Equal("Hello123", Decode(new QrCodeBarcode("Hello123") { Rotation = rotation }));
    }

    [Fact]
    public void Qr_empty_value_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => new QrCodeBarcode("").Image);
        Assert.Throws<InvalidOperationException>(() => new QrCodeBarcode(null).ZplEncode);
    }

    // ^FD de um ^BQ: nivel de erro, modo de entrada automatico (A), virgula, dados.
    [Theory]
    [InlineData(QrErrorCorrection.M, "MA,Hello")]
    [InlineData(QrErrorCorrection.H, "HA,Hello")]
    public void Qr_zpl_matches_reference(QrErrorCorrection level, string expected)
    {
        Assert.Equal(expected, new QrCodeBarcode("Hello", level).ZplEncode);
    }

    // GS1 QR: indicador FNC1 na primeira posicao, que o ZXing reporta como identificador de simbologia ]Q3 (]Q1 = QR normal).
    [Fact]
    public void Gs1_qr_carries_fnc1_indicator_and_separator()
    {
        string value = "0109506000134352" + (char)29 + "10ABC123";
        using var image = new QrCodeBarcode(value) { Gs1 = true }.Image;
        var result = TestHelpers.DecodeQr(image);
        Assert.Equal(value, result.Text);
        Assert.Equal("]Q3", result.ResultMetadata[ZXing.ResultMetadataType.SYMBOLOGY_IDENTIFIER]);

        using var plain = new QrCodeBarcode(value).Image;
        Assert.Equal("]Q1", TestHelpers.DecodeQr(plain).ResultMetadata[ZXing.ResultMetadataType.SYMBOLOGY_IDENTIFIER]);
    }

    [Fact]
    public void Gs1_qr_rejects_non_ascii()
    {
        Assert.Throws<ArgumentException>(() => new QrCodeBarcode("0109506000134352" + "10ç") { Gs1 = true }.Image);
    }

    // Notas de versao Link-OS 6.6: FNC1 inicial com ">8" como primeiros dados; o separador e o proprio GS, lido de uma impressora em 2026-12-30 (com ">8" saia texto).
    [Fact]
    public void Gs1_qr_zpl_starts_with_fnc1_and_keeps_gs()
    {
        char gs = (char)29;
        Assert.Equal("MA,>8010950600013435210ABC" + gs + "21X", new QrCodeBarcode("0109506000134352" + "10ABC" + gs + "21X") { Gs1 = true }.ZplEncode);
        // GS no inicio ou no fim e ignorado, como no GS1-128.
        Assert.Equal("MA,>8" + "0109506000134352" + "10ABC", new QrCodeBarcode(gs + "0109506000134352" + "10ABC" + gs) { Gs1 = true }.ZplEncode);
    }

    // Percorre os tamanhos de texto e descodifica o primeiro e o ultimo de cada versao (1 a 40) em cada nivel:
    // apanha erros nas tabelas de blocos/ECC, nos padroes de alinhamento e na informacao de versao.
    [Theory]
    [InlineData(QrErrorCorrection.L)]
    [InlineData(QrErrorCorrection.M)]
    [InlineData(QrErrorCorrection.Q)]
    [InlineData(QrErrorCorrection.H)]
    public void Qr_decodes_at_every_version(QrErrorCorrection level)
    {
        // Texto pseudoaleatorio fixo: texto muito repetitivo da simbolos validos que o ZXing por vezes nao deteta
        // (o QRCoder, um gerador independente, da os mesmos falsos negativos nesses casos).
        static string Text(int n)
        {
            var rng = new Random(1);
            return new string(Enumerable.Range(0, n).Select(_ => (char)(' ' + rng.Next(95))).ToArray());
        }
        int Version(int n) // lanca InvalidOperationException se nao couber
        {
            using var img = new QrCodeBarcode(Text(n), level) { ModuleSize = 1, Quietzone = false }.Image;
            return (img.Width - 17) / 4;
        }
        // Menor n em [1, hi] que satisfaz pred (monotono).
        static int First(Func<int, bool> pred, int hi)
        {
            int lo = 1;
            while (lo < hi) { int mid = (lo + hi) / 2; if (pred(mid)) hi = mid; else lo = mid + 1; }
            return lo;
        }

        int maxN = First(n => { try { Version(n); return false; } catch (InvalidOperationException) { return true; } }, 8000) - 1;
        var firstOf = Enumerable.Range(1, 40).ToDictionary(v => v, v => First(n => Version(n) >= v, maxN));
        foreach (int v in firstOf.Keys) Assert.Equal(v, Version(firstOf[v]));

        // O primeiro e o ultimo texto de cada versao. ModuleSize 2: a matriz e a mesma, mas o ZXing falha por vezes em simbolos grandes com outros tamanhos de modulo.
        foreach (int v in firstOf.Keys)
            foreach (int n in new[] { firstOf[v], v < 40 ? firstOf[v + 1] - 1 : maxN })
                Assert.Equal(Text(n), DecodeAtAnyScale(Text(n), level));
    }

    [Fact]
    public void Qr_numeric_and_alphanumeric_modes_decode_and_overflow_is_rejected()
    {
        string digits = new string('7', 7089);
        Assert.Equal(digits, Decode(new QrCodeBarcode(digits, QrErrorCorrection.L) { ModuleSize = 2 }));
        Assert.Equal("HELLO WORLD-123", Decode(new QrCodeBarcode("HELLO WORLD-123")));
        Assert.Throws<InvalidOperationException>(() => new QrCodeBarcode(new string('7', 7090), QrErrorCorrection.L).Image);
    }

    [Fact]
    public void Zpl_of_data_that_does_not_fit_is_an_error()
    {
        Assert.Equal("LA," + new string('7', 7089), new QrCodeBarcode(new string('7', 7089), QrErrorCorrection.L).ZplEncode);
        foreach (string value in new[] { new string('7', 7090), new string('a', 5000), new string('a', 1000000) })
        {
            var qr = new QrCodeBarcode(value, QrErrorCorrection.L);
            Assert.Contains("too long", Assert.Throws<InvalidOperationException>(() => qr.ZplEncode).Message);
            Assert.Contains("too long", Assert.Throws<InvalidOperationException>(() => qr.Image).Message);
        }
    }

    [Fact]
    public void Undefined_error_correction_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new QrCodeBarcode("abc", (QrErrorCorrection)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => new QrCodeBarcode("abc").ErrorCorrection = (QrErrorCorrection)(-1));
    }

    [Theory]
    [InlineData("a^XZ")]
    [InlineData("https://example.com/~shop")]
    public void Zpl_with_a_command_character_is_an_error(string value)
    {
        Assert.Throws<InvalidOperationException>(() => new QrCodeBarcode(value).ZplEncode);
    }

    [Theory]
    [InlineData(100000)]
    [InlineData(int.MaxValue)]
    public void Image_that_is_too_large_is_an_error(int moduleSize)
    {
        // Version 1: 21 modules and 8 of quiet zone.
        var qr = new QrCodeBarcode("Hello") { ModuleSize = moduleSize };
        Assert.Contains("413", Assert.Throws<InvalidOperationException>(() => qr.Image).Message);
    }

    [Fact]
    public void Half_of_a_surrogate_pair_is_an_error()
    {
        // Not in InlineData: an attribute cannot hold invalid text.
        foreach (string text in new[] { "A" + (char)0xD842, (char)0xDFB7 + "A" })
        {
            var qr = new QrCodeBarcode(text);
            Assert.Throws<ArgumentException>(() => qr.Image);
            Assert.Throws<ArgumentException>(() => qr.ZplEncode);
        }
    }
}
