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
        Assert.Equal(barcode.Image.Width, decoded.Width);
        Assert.Equal(barcode.Image.Height, decoded.Height);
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
        var plain = TestHelpers.Create("Hello123", Symbology.Code128BAC).Image;
        var barcode = TestHelpers.Create("Hello123", Symbology.Code128BAC);
        barcode.Encoder.Rotation = rotation;
        var image = barcode.Image;

        Assert.Equal(swapped ? plain.Height : plain.Width, image.Width);
        Assert.Equal(swapped ? plain.Width : plain.Height, image.Height);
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
}
