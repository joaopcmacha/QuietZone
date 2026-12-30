using QuietZone;
using SkiaSharp;
using ZXing;

namespace QuietZone.Tests;

public class ImageOutputTests : IDisposable
{
    private readonly string _dir = TestHelpers.CreateTempDirectory();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private byte[] Save(int dpi, ImageFormat format)
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.Dpi = dpi;
        var path = Path.Combine(_dir, "out." + format);
        barcode.SaveImageToFile(path, format);
        return File.ReadAllBytes(path);
    }

    private static uint Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        return ~crc;
    }

    private static uint BigEndian(byte[] b, int offset) =>
        (uint)(b[offset] << 24 | b[offset + 1] << 16 | b[offset + 2] << 8 | b[offset + 3]);

    // 300 dpi = 11811 px/m (300 / 0.0254 arredondado). Valores calculados a partir da definicao de polegada.
    [Theory]
    [InlineData(300, 11811)]
    [InlineData(203, 7992)]
    [InlineData(600, 23622)]
    [InlineData(96, 3780)]
    public void Png_has_valid_phys_chunk_with_dpi(int dpi, int pixelsPerMeter)
    {
        byte[] png = Save(dpi, ImageFormat.Png);

        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.Take(8).ToArray());

        var chunks = new List<string>();
        int pos = 8;
        bool foundPhys = false;
        while (pos < png.Length)
        {
            int length = (int)BigEndian(png, pos);
            string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            chunks.Add(type);
            byte[] typeAndData = png.Skip(pos + 4).Take(4 + length).ToArray();
            Assert.Equal(BigEndian(png, pos + 8 + length), Crc32(typeAndData)); // CRC de todos os chunks, incluindo o injetado

            if (type == "pHYs")
            {
                foundPhys = true;
                Assert.Equal(9, length);
                Assert.Equal((uint)pixelsPerMeter, BigEndian(png, pos + 8));
                Assert.Equal((uint)pixelsPerMeter, BigEndian(png, pos + 12));
                Assert.Equal(1, png[pos + 16]); // unidade: metro
            }
            pos += 12 + length;
        }

        Assert.True(foundPhys);
        Assert.Equal("IHDR", chunks.First());
        Assert.Equal("IEND", chunks.Last());
        Assert.Single(chunks, c => c == "pHYs");
        Assert.Equal(png.Length, pos);
    }

    [Fact]
    public void Png_with_dpi_still_decodes_and_is_readable()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        var path = Path.Combine(_dir, "readable.png");
        barcode.SaveImageToFile(path, ImageFormat.Png);

        using var decoded = SKBitmap.Decode(path);
        Assert.NotNull(decoded);
        Assert.Equal(barcode.Image.Read(i => i.Width), decoded.Width);
        Assert.Equal(barcode.Image.Read(i => i.Height), decoded.Height);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(203)]
    public void Jpeg_has_jfif_header_with_dpi(int dpi)
    {
        byte[] jpeg = Save(dpi, ImageFormat.Jpeg);

        Assert.Equal(0xFF, jpeg[0]);
        Assert.Equal(0xD8, jpeg[1]);                                  // SOI
        Assert.Equal(new byte[] { 0xFF, 0xE0 }, jpeg.Skip(2).Take(2).ToArray()); // APP0 logo a seguir
        Assert.Equal("JFIF\0", System.Text.Encoding.ASCII.GetString(jpeg, 6, 5));
        Assert.Equal(1, jpeg[13]);                                    // unidade: pontos por polegada
        Assert.Equal(dpi, jpeg[14] << 8 | jpeg[15]);
        Assert.Equal(dpi, jpeg[16] << 8 | jpeg[17]);
        // Only one JFIF block: with a second one, Windows uses the last, which has no resolution.
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.ASCII.GetString(jpeg), "JFIF\0").Cast<object>());

        using var decoded = SKBitmap.Decode(jpeg);
        Assert.NotNull(decoded);
    }

    [Fact]
    public void Jpeg_without_jfif_block_gets_one_and_the_input_is_not_changed()
    {
        byte[] jpeg = Save(300, ImageFormat.Jpeg);
        byte[] bare = jpeg.Take(2).Concat(jpeg.Skip(20)).ToArray(); // SOI (2 bytes), then APP0 (18 bytes)
        byte[] copy = (byte[])jpeg.Clone();

        Assert.Equal(jpeg, ImageDpiInjector.InjectDpi(bare, 300, ImageFormat.Jpeg));
        Assert.NotEqual(jpeg, ImageDpiInjector.InjectDpi(jpeg, 200, ImageFormat.Jpeg));
        Assert.Equal(copy, jpeg);
    }

    [Theory]
    [InlineData(Rotation.None, false)]
    [InlineData(Rotation.Rotate90, true)]
    [InlineData(Rotation.Rotate180, false)]
    [InlineData(Rotation.Rotate270, true)]
    public void Rotation_swaps_image_dimensions_only_for_quarter_turns(Rotation rotation, bool swapped)
    {
        using var plain = TestHelpers.Create("Hello123", Symbology.Code128BAC).Image;
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.Rotation = rotation;
        using var image = barcode.Image;

        Assert.Equal(swapped ? plain.Height : plain.Width, image.Width);
        Assert.Equal(swapped ? plain.Width : plain.Height, image.Height);
    }

    [Theory]
    [InlineData(Rotation.Rotate90)]
    [InlineData(Rotation.Rotate180)]
    [InlineData(Rotation.Rotate270)]
    public void Rotation_is_clockwise_and_keeps_every_pixel(Rotation rotation)
    {
        SKBitmap Linear(Rotation r)
        {
            var barcode = TestHelpers.Create("5901234123457", Symbology.Ean13);
            barcode.Encoder.Rotation = r;
            return barcode.Image;
        }

        foreach (Func<Rotation, SKBitmap> draw in new Func<Rotation, SKBitmap>[] { Linear, r => new QrCodeBarcode("Hello") { Rotation = r }.Image })
        {
            using SKBitmap plain = draw(Rotation.None), rotated = draw(rotation);
            int w = plain.Width, h = plain.Height;
            SKColor[] before = plain.Pixels, after = rotated.Pixels;
            var expected = new SKColor[before.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Clockwise by 90 degrees, the top left corner goes to the top right.
                    int position = rotation == Rotation.Rotate90 ? x * h + h - 1 - y
                        : rotation == Rotation.Rotate180 ? (h - 1 - y) * w + w - 1 - x
                        : (w - 1 - x) * h + y;
                    expected[position] = before[y * w + x];
                }

            Assert.Equal(rotation == Rotation.Rotate180 ? w : h, rotated.Width);
            Assert.True(expected.SequenceEqual(after), "The rotated image is different from the original.");
        }
    }

    [Fact]
    public void Barcode_rotated_180_is_still_readable()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.Rotation = Rotation.Rotate180;

        Assert.Equal("Hello123", TestHelpers.Decode(barcode, BarcodeFormat.CODE_128).Text);
    }

    [Fact]
    public void Human_readable_text_does_not_stop_barcode_being_readable()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.SetHumanReadablePosition("Below");

        Assert.Equal("Hello123", TestHelpers.Decode(barcode, BarcodeFormat.CODE_128).Text);
    }

    [Fact]
    public void Each_image_belongs_to_the_caller()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        using SKBitmap first = barcode.Image, second = barcode.Image;

        Assert.False(ReferenceEquals(first, second)); // NotSame would print the images
        Assert.Equal(first.Bytes, second.Bytes);

        first.Dispose(); // was a crash of the process
        Assert.NotEmpty(barcode.SaveImage("png"));
    }

    [Fact]
    public void Saving_a_jpeg_does_not_change_the_next_images()
    {
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.BarColor = SKColors.DarkBlue;
        byte[] png = barcode.SaveImage("png");
        barcode.SaveImage("jpeg");

        Assert.Equal(ImageFormat.Png, barcode.Encoder.ImageCodec);
        string path = Path.Combine(_dir, "after.png");
        barcode.SaveImageToFile(path, ImageFormat.Png);
        Assert.Equal(png, File.ReadAllBytes(path));

        barcode.Encoder.BackgroundColor = SKColors.Transparent;
        barcode.SaveImageToFile(path, ImageFormat.Png); // was an error about JPEG
    }

    [Fact]
    public void SaveToFile_uses_the_codec_and_rejects_a_transparent_jpeg()
    {
        string path = Path.Combine(_dir, "codec.jpg");
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.BackgroundColor = SKColors.Transparent;
        using (barcode.Image) { }
        barcode.Encoder.ImageCodec = ImageFormat.Jpeg;

        Assert.Throws<InvalidOperationException>(() => barcode.SaveToFile(path));
        Assert.False(File.Exists(path));

        barcode.Encoder.BackgroundColor = SKColors.White;
        barcode.SaveToFile(path);
        Assert.Equal(barcode.SaveImage("jpeg"), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData(ImageFormat.Png, "png")]
    [InlineData(ImageFormat.Jpeg, "JPG")]
    public void SaveImage_gives_the_same_bytes_as_the_file_in_every_kind_of_barcode(ImageFormat format, string name)
    {
        string path = Path.Combine(_dir, "bytes");
        var linear = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        var qr = new QrCodeBarcode("Hello") { Dpi = 203 };
        var dataBar = new DataBarBarcode("(01)09506000134352", DataBarType.Omnidirectional) { Dpi = 203 };

        void Check(Action<string, ImageFormat> toFile, Func<ImageFormat, byte[]> fromFormat, Func<string, byte[]> fromName)
        {
            toFile(path, format);
            Assert.Equal(File.ReadAllBytes(path), fromFormat(format));
            Assert.Equal(File.ReadAllBytes(path), fromName(name));
            Assert.Throws<ArgumentOutOfRangeException>(() => fromFormat((ImageFormat)99));
            Assert.Throws<ArgumentException>(() => fromName("GIF"));
            Assert.Throws<ArgumentNullException>(() => fromName(null!));
        }
        Check(linear.SaveImageToFile, linear.SaveImage, linear.SaveImage);
        Check(qr.SaveImageToFile, qr.SaveImage, qr.SaveImage);
        Check(dataBar.SaveImageToFile, dataBar.SaveImage, dataBar.SaveImage);
    }

    [Theory]
    [InlineData("Arial", false)]
    [InlineData("Arial", true)]
    [InlineData("Times New Roman", false)]
    [InlineData("Courier New", true)]
    public void Label_is_not_cut_at_the_bottom(string family, bool aligned)
    {
        var barcode = new LinearBarcode("gjpqy", Symbology.Code128BAC);
        barcode.Encoder.XDimension = 10;
        barcode.Encoder.SetHumanReadableFont(family, 12); // 50 pixels
        barcode.Encoder.HumanReadableSymbolAligned = aligned;
        barcode.Encoder.SetHumanReadablePosition("Below");
        using SKBitmap image = barcode.Image;

        var rows = Enumerable.Range(barcode.Encoder.BarcodeHeight + 1, image.Height - barcode.Encoder.BarcodeHeight - 1)
            .Where(y => Enumerable.Range(0, image.Width).Any(x => image.GetPixel(x, y).Red < 128)).ToList();

        using var font = new SKFont(barcode.Encoder.HumanReadableFont, 50);
        font.MeasureText("gjpqy", out SKRect bounds);
        Assert.InRange(rows.Last() - rows.First() + 1, bounds.Height - 2, bounds.Height + 2);
    }

    [Theory]
    [InlineData("Arial")]
    [InlineData("Courier New")]
    [InlineData("Times New Roman")]
    public void Label_is_not_cut_at_the_sides(string family)
    {
        foreach (string text in new[] { "1234567890", "0246813579", "ABCDEFGHIJKLM", "NOPQRSTUVWXYZ", "4006381333931", "LOTE-7R" })
        {
            for (int points = 8; points <= 40; points++)
            {
                var barcode = new LinearBarcode("0123456789ABCDEFGHIJ", Symbology.Code128BAC);
                barcode.Encoder.Dpi = 72; // 1 point is 1 pixel
                barcode.Encoder.XDimension = 10;
                barcode.Encoder.HumanReadableValue = text;
                barcode.Encoder.SetHumanReadableFont(family, points);
                barcode.Encoder.SetHumanReadablePosition("Below");
                _ = barcode.Vectors; // calculates the sizes
                using SKBitmap label = LinearRenderer.GetHumanReadableImageCentered(barcode.Encoder, 0).Image;
                Assert.False(barcode.Encoder.HumanReadableFontSizeChanged);

                // The same text, in an image with space on both sides.
                using var expected = new SKBitmap(label.Width + 40, label.Height, label.ColorType, label.AlphaType);
                using var canvas = new SKCanvas(expected);
                canvas.Clear(SKColors.Transparent);
                using var font = new SKFont(barcode.Encoder.HumanReadableFont, points);
                using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
                canvas.DrawText(text, 21, ImageHelpers.GetBaseline(font), font, paint);
                canvas.Flush();

                Assert.True(DarkPixels(expected) == DarkPixels(label), $"{family} {points}: {text}");
            }
        }

        static int DarkPixels(SKBitmap image) => image.Bytes.Where((_, i) => i % 4 == 3).Count(alpha => alpha > 64);
    }

    [Theory]
    [InlineData(Symbology.Code128BAC, "SomeValue", 400, false)]
    [InlineData(Symbology.Code128BAC, "SomeValue", 400, true)]
    [InlineData(Symbology.Code128BAC, "SomeValue", 200, false)]
    [InlineData(Symbology.Code128BAC, "SomeValue", 1000, true)]
    [InlineData(Symbology.Ean13, "5901234123457", 500, false)]    // always has a quiet zone
    public void Image_is_the_widest_that_fits_the_target_width(Symbology symbology, string value, int target, bool quietzone)
    {
        var barcode = new LinearBarcode(value, symbology);
        barcode.Encoder.Quietzone = quietzone;
        barcode.Encoder.TargetWidth = target;
        using SKBitmap image = barcode.Image;
        int x = barcode.Encoder.XDimension;
        int modules = barcode.MinimumPointWidth + (symbology == Symbology.Ean13 ? 22 : quietzone ? 20 : 0);

        Assert.InRange(image.Width, 1, target);
        Assert.True(modules * (x + 1) > target || image.Width + modules > target);
    }

    [Fact]
    public void Label_that_does_not_fit_the_target_width_is_an_error()
    {
        var barcode = new LinearBarcode("A", Symbology.Code128BAC);
        barcode.Encoder.TargetWidth = 300;
        barcode.Encoder.HumanReadableValue = new string('W', 400);
        using (barcode.Image) { } // hidden: it does not matter
        barcode.Encoder.SetHumanReadablePosition("Below");

        Assert.Contains("text", Assert.Throws<InvalidOperationException>(() => barcode.Image).Message);
    }

    [Theory]
    [InlineData("5901234123457", Symbology.Ean13, false)]
    [InlineData("ABC123", Symbology.Code128BAC, true)]
    public void Other_text_in_a_label_aligned_with_the_bars_is_an_error(string value, Symbology symbology, bool aligned)
    {
        var barcode = new LinearBarcode(value, symbology);
        barcode.Encoder.HumanReadableSymbolAligned = aligned;
        barcode.Encoder.HumanReadableValue = "OTHER";
        barcode.Encoder.SetHumanReadablePosition("Hidden");
        using (barcode.Image) { } // no label
        barcode.Encoder.SetHumanReadablePosition("Below");

        Assert.Contains("HumanReadableValue", Assert.Throws<InvalidOperationException>(() => barcode.Image).Message);
        Assert.NotEmpty(barcode.Vectors.Data); // no label here

        barcode.Encoder.HumanReadableValue = "";
        using (barcode.Image) { }
    }

    [Fact]
    public void Target_width_that_is_too_small_is_an_error()
    {
        var barcode = new LinearBarcode("SomeValue", Symbology.Code128BAC);
        barcode.Encoder.TargetWidth = 133; // the barcode has 134 modules

        Assert.Contains("134", Assert.Throws<InvalidOperationException>(() => barcode.Image).Message);
    }
}
