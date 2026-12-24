using QuietZone;
using SkiaSharp;
using ZXing;

namespace QuietZone.Tests;

/// <summary>Colours of the bars and the background, in linear barcodes and QR Codes.</summary>
public class ColorTests : IDisposable
{
    private static readonly SKColor Bar = new(0, 0, 139);
    private static readonly SKColor Background = new(255, 255, 224);

    private readonly string _dir = TestHelpers.CreateTempDirectory();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    /// <summary>Every way to draw a linear barcode: with and without long bars, all label positions, encoding row, rotation.</summary>
    private static IEnumerable<LinearBarcode> Linear(SKColor bar, SKColor background)
    {
        foreach (var (symbology, value) in new[] { (Symbology.Code128BAC, "Hello123"), (Symbology.Ean13, "5901234123457"), (Symbology.UpcA, "036000291452") })
        foreach (HumanReadablePosition position in Enum.GetValues(typeof(HumanReadablePosition)))
        foreach (bool encodingRow in new[] { false, true })
        foreach (var rotation in new[] { Rotation.None, Rotation.Rotate90 })
        {
            var barcode = new LinearBarcode(value, symbology);
            barcode.Encoder.Quietzone = true;
            barcode.Encoder.SetHumanReadablePosition(position);
            barcode.Encoder.ShowEncoding = encodingRow;
            barcode.Encoder.Rotation = rotation;
            barcode.Encoder.BarColor = bar;
            barcode.Encoder.BackgroundColor = background;
            yield return barcode;
        }
    }

    private static bool Between(byte value, byte a, byte b) => value >= Math.Min(a, b) - 1 && value <= Math.Max(a, b) + 1;

    /// <summary>Black has less blue than both colours and white has more, so a part drawn without the colours is found.</summary>
    private static void AssertOnlyColors(SKBitmap image)
    {
        Assert.Equal(Background, image.GetPixel(0, 0));
        Assert.Contains(Bar, image.Pixels);
        Assert.All(image.Pixels, p => Assert.True(p.Alpha == 255 && Between(p.Red, Bar.Red, Background.Red)
            && Between(p.Green, Bar.Green, Background.Green) && Between(p.Blue, Bar.Blue, Background.Blue), p.ToString()));
    }

    /// <summary>On white, the transparent image must look like the normal one.</summary>
    private static void AssertSameOnWhite(SKBitmap normal, SKBitmap transparent)
    {
        Assert.Equal(0, transparent.GetPixel(0, 0).Alpha);
        Assert.Equal((normal.Width, normal.Height), (transparent.Width, transparent.Height));
        SKColor[] expected = normal.Pixels, actual = transparent.Pixels;
        int worst = 0;
        for (int i = 0; i < expected.Length; i++)
        {
            int onWhite = (actual[i].Red * actual[i].Alpha + 255 * (255 - actual[i].Alpha)) / 255;
            worst = Math.Max(worst, Math.Abs(onWhite - expected[i].Red));
        }
        Assert.InRange(worst, 0, 2);
    }

    [Fact]
    public void Linear_barcode_uses_only_the_two_colors()
    {
        Assert.All(Linear(Bar, Background), b =>
        {
            using var image = b.Image;
            AssertOnlyColors(image);
        });
    }

    [Fact]
    public void Linear_barcode_with_transparent_background_has_the_same_drawing()
    {
        var normal = Linear(SKColors.Black, SKColors.White).ToList();
        var transparent = Linear(SKColors.Black, SKColors.Transparent).ToList();

        for (int i = 0; i < normal.Count; i++)
        {
            using SKBitmap expected = normal[i].Image, actual = transparent[i].Image;
            AssertSameOnWhite(expected, actual);
        }
    }

    [Fact]
    public void Half_transparent_background_is_the_same_everywhere()
    {
        // The most common pixel is the background, also in the label and in the encoding row.
        Assert.All(Linear(SKColors.Black, SKColors.White.WithAlpha(128)), b =>
        {
            SKColor[] pixels = b.Image.Read(i => i.Pixels);
            Assert.Equal(128, pixels[0].Alpha);
            Assert.All(pixels, p => Assert.True(p.Alpha >= 128 && (p.Alpha > 128 || p.Red > 250), p.ToString()));
        });
    }

    [Fact]
    public void Changing_a_color_changes_the_next_image()
    {
        var barcode = new LinearBarcode("ABC", Symbology.Code39);
        Assert.Equal(SKColors.Black, barcode.Image.Read(i => i.GetPixel(0, 0)));
        barcode.Encoder.BarColor = Bar;
        Assert.Equal(Bar, barcode.Image.Read(i => i.GetPixel(0, 0)));
        barcode.Encoder.BackgroundColor = Background;
        Assert.Contains(Background, barcode.Image.Read(i => i.Pixels));
    }

    [Theory]
    [InlineData(Rotation.None)]
    [InlineData(Rotation.Rotate90)]
    public void Qr_code_uses_the_colors(Rotation rotation)
    {
        var qr = new QrCodeBarcode("Hello") { BarColor = Bar, BackgroundColor = Background, Rotation = rotation };
        using var image = qr.Image;
        AssertOnlyColors(image);
        Assert.Equal("Hello", TestHelpers.DecodeQr(image).Text);

        using var normal = new QrCodeBarcode("Hello") { Rotation = rotation }.Image;
        using var transparent = new QrCodeBarcode("Hello") { BackgroundColor = SKColors.Transparent, Rotation = rotation }.Image;
        AssertSameOnWhite(normal, transparent);
    }

    [Fact]
    public void Colored_linear_barcode_is_readable()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.BarColor = Bar;
        barcode.Encoder.BackgroundColor = Background;

        Assert.Equal("Hello123", TestHelpers.Decode(barcode, BarcodeFormat.CODE_128).Text);
    }

    [Fact]
    public void Png_files_keep_the_transparency()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.BackgroundColor = SKColors.Transparent;
        var qr = new QrCodeBarcode("Hello") { BackgroundColor = SKColors.Transparent };
        barcode.SaveToFile(Path.Combine(_dir, "1.png"));
        barcode.SaveImageToFile(Path.Combine(_dir, "2.png"), ImageFormat.Png);
        File.WriteAllBytes(Path.Combine(_dir, "3.png"), barcode.SaveImage("png"));
        qr.SaveToFile(Path.Combine(_dir, "4.png"));

        Assert.All(Directory.GetFiles(_dir), path =>
        {
            using var image = SKBitmap.Decode(path);
            Assert.Equal(0, image.GetPixel(0, 0).Alpha);
        });
    }

    [Fact]
    public void Jpeg_rejects_transparent_colors_and_accepts_the_others()
    {
        string path = Path.Combine(_dir, "out.jpg");
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.BackgroundColor = SKColors.Transparent;
        var qr = new QrCodeBarcode("Hello") { BackgroundColor = SKColors.Transparent };

        Assert.Throws<InvalidOperationException>(() => barcode.SaveImage("jpeg"));
        Assert.Throws<InvalidOperationException>(() => barcode.SaveImageToFile(path, ImageFormat.Jpeg));
        Assert.Throws<InvalidOperationException>(() => qr.SaveImageToFile(path, ImageFormat.Jpeg));
        Assert.False(File.Exists(path));
        Assert.Equal(0, barcode.Image.Read(i => i.GetPixel(0, 0).Alpha)); // still usable after the error

        barcode.Encoder.BackgroundColor = Background;
        barcode.SaveImageToFile(path, ImageFormat.Jpeg);
        using var image = SKBitmap.Decode(path);
        Assert.InRange(image.GetPixel(0, 0).Blue, Background.Blue - 6, Background.Blue + 6);
    }
}
