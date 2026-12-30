using QuietZone;
using SkiaSharp;
using ZXing;

namespace QuietZone.Tests;

/// <summary>The public class of GS1 DataBar. The symbols are checked module by module in DataBarEncoderTests; here ZXing reads some of them.</summary>
public class DataBarBarcodeTests
{
    private const string Gs = "\u001d";
    private const string Gtin = "(01)09506000134352";

    public static IEnumerable<object[]> Types => Enum.GetValues(typeof(DataBarType)).Cast<DataBarType>().Select(t => new object[] { t });

    private static byte[] Pixels(DataBarBarcode barcode) => barcode.Image.Read(i => i.Bytes);

    [Theory]
    [InlineData(DataBarType.Omnidirectional)]
    [InlineData(DataBarType.Truncated)]
    [InlineData(DataBarType.Stacked)]
    [InlineData(DataBarType.StackedOmnidirectional)]
    public void Gtin_types_decode(DataBarType type)
    {
        using SKBitmap image = new DataBarBarcode(Gtin, type) { ModuleSize = 2 }.Image, withMargin = TestHelpers.WithMargin(image, 20);
        Assert.Equal("09506000134352", TestHelpers.DecodeMatrix(withMargin, BarcodeFormat.RSS_14).Text);
    }

    [Theory]
    [InlineData(DataBarType.Expanded)]
    [InlineData(DataBarType.ExpandedStacked)]
    public void Expanded_types_decode(DataBarType type)
    {
        const string data = "(01)90614141000015(3202)000150";
        using SKBitmap image = new DataBarBarcode(data, type) { ModuleSize = 2 }.Image, withMargin = TestHelpers.WithMargin(image, 20);
        Assert.Equal(data, TestHelpers.DecodeMatrix(withMargin, BarcodeFormat.RSS_EXPANDED).Text);
    }

    [Fact]
    public void Image_has_whole_modules_and_no_margin()
    {
        using SKBitmap image = new DataBarBarcode(Gtin, DataBarType.Stacked) { ModuleSize = 3 }.Image;
        Assert.Equal((150, 39), (image.Width, image.Height));
        using SKBitmap rotated = new DataBarBarcode(Gtin, DataBarType.Stacked) { ModuleSize = 3, Rotation = Rotation.Rotate90 }.Image;
        Assert.Equal((39, 150), (rotated.Width, rotated.Height));
    }

    [Fact]
    public void Segments_give_the_width_and_the_rows()
    {
        var barcode = new DataBarBarcode(Gtin + "(10)ABC123(21)12345", DataBarType.ExpandedStacked) { ModuleSize = 1 };
        Assert.Equal(4, barcode.SegmentsPerRow);
        int previous = 0;
        foreach (int segments in new[] { 2, 4, 6 })
        {
            barcode.SegmentsPerRow = segments;
            int width = barcode.Image.Read(i => i.Width), height = barcode.Image.Read(i => i.Height);
            Assert.Equal(4 + 49 * segments / 2, width);
            Assert.True(previous == 0 || height < previous);
            previous = height;
        }
        barcode.SegmentsPerRow = 20;
        Assert.Equal(34, barcode.Image.Read(i => i.Height));
    }

    [Fact]
    public void Gtin_types_reject_other_ais()
    {
        foreach (DataBarType type in new[] { DataBarType.Omnidirectional, DataBarType.Truncated, DataBarType.Stacked, DataBarType.StackedOmnidirectional })
        {
            Assert.Contains("only a GTIN", Assert.Throws<ArgumentException>(() => new DataBarBarcode(Gtin + "(10)ABC", type).Image).Message);
            Assert.Contains("only a GTIN", Assert.Throws<ArgumentException>(() => new DataBarBarcode("(00)106141411234567897", type).Image).Message);
        }
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void Invalid_gs1_data_is_an_error(DataBarType type)
    {
        Assert.Throws<ArgumentException>(() => new DataBarBarcode("(01)09506000134353", type).Image);   // wrong check digit
        Assert.Throws<ArgumentException>(() => new DataBarBarcode("ABC", type).Image);
        Assert.Throws<InvalidOperationException>(() => new DataBarBarcode("", type).Image);
        Assert.Throws<InvalidOperationException>(() => new DataBarBarcode(null, type).Image);
    }

    [Fact]
    public void Rules_between_ais_can_be_turned_off()
    {
        var barcode = new DataBarBarcode("(10)ABC", DataBarType.Expanded);
        Assert.Throws<ArgumentException>(() => barcode.Image);
        barcode.Gs1Rules = Gs1Validation.Relaxed;
        barcode.Image.Dispose();
    }

    // General Specifications 26.0, 5.5.2.3.3. The data given is in the recommended order already.
    [Theory]
    [InlineData("0190614141000015" + "17261231" + "3103001750", "0190614141000015" + "3103001750" + "17261231")]
    [InlineData("0190614141000015" + "17261231" + "3103001750" + "39221299" + Gs + "10A", "0190614141000015" + "39221299" + Gs + "17261231" + "3103001750" + "10A")]
    [InlineData("0190614141000015" + "17261231" + "39329781299", "0190614141000015" + "39329781299" + Gs + "17261231")]
    [InlineData("0190614141000015" + "17261231" + "39241299", "0190614141000015" + "17261231" + "39241299")]       // only 0 to 3 decimal places
    [InlineData("0109506000134352" + "17261231" + "39221299", "0109506000134352" + "17261231" + "39221299")]       // the GTIN does not start with 9
    [InlineData("00106141411234567897" + "10A", "00106141411234567897" + "10A")]
    [InlineData("0190614141000015" + "10A" + Gs + "10B" + Gs + "3103001750", "0190614141000015" + "3103001750" + "10A" + Gs + "10B")]    // relaxed rules: both values
    [InlineData("0190614141000015" + "10A(B" + Gs + "3103001750", "0190614141000015" + "3103001750" + "10A(B")]
    public void Compressed_ais_go_after_the_gtin(string data, string expected) => Assert.Equal(expected, DataBarBarcode.ToCompressedOrder(data));

    [Fact]
    public void Order_of_the_user_does_not_matter_unless_it_is_ignored()
    {
        const string given = "(17)261231(3103)001750(01)90614141000015", compressed = "(01)90614141000015(3103)001750(17)261231";
        var first = new DataBarBarcode(given, DataBarType.Expanded);
        var second = new DataBarBarcode(compressed, DataBarType.Expanded);
        Assert.Equal(Pixels(second), Pixels(first));
        Assert.Equal(given, first.ValueToEncode);

        first.Gs1Rules = second.Gs1Rules = Gs1Validation.All | Gs1Validation.IgnoreOrder;
        Assert.True(first.Image.Read(i => i.Width) > second.Image.Read(i => i.Width));
    }

    // GS after a value of predefined length is accepted, but it must not stop the compression.
    [Theory]
    [InlineData(Gs1Validation.All)]
    [InlineData(Gs1Validation.All | Gs1Validation.IgnoreOrder)]
    public void A_separator_that_is_not_needed_is_not_encoded(Gs1Validation rules)
    {
        var barcode = new DataBarBarcode("0190614141000015" + Gs + "3103001750", DataBarType.Expanded) { Gs1Rules = rules };
        Assert.Equal(Pixels(new DataBarBarcode("(01)90614141000015(3103)001750", DataBarType.Expanded)), Pixels(barcode));
    }

    [Fact]
    public void From_element_string_gives_the_same_barcode()
    {
        const string data = Gtin + "(10)ABC123";
        DataBarBarcode barcode = DataBarBarcode.FromElementString(Gs1ElementString.Parse(data), DataBarType.ExpandedStacked);
        Assert.Equal(DataBarType.ExpandedStacked, barcode.Type);
        Assert.Equal(Pixels(new DataBarBarcode(data, DataBarType.ExpandedStacked)), Pixels(barcode));
        Assert.Throws<ArgumentNullException>(() => DataBarBarcode.FromElementString(null, DataBarType.Expanded));
    }

    [Fact]
    public void Wrong_options_are_errors()
    {
        var barcode = new DataBarBarcode(Gtin, DataBarType.ExpandedStacked);
        foreach (int segments in new[] { 0, 3, 22, -2 }) Assert.Throws<ArgumentOutOfRangeException>(() => barcode.SegmentsPerRow = segments);
        Assert.Throws<ArgumentOutOfRangeException>(() => barcode.Rotation = (Rotation)45);
        Assert.Throws<ArgumentOutOfRangeException>(() => new DataBarBarcode(Gtin, (DataBarType)9));
    }

    [Fact]
    public void Tall_image_is_limited()
    {
        var barcode = new DataBarBarcode("(91)" + new string('1', 60), DataBarType.ExpandedStacked) { SegmentsPerRow = 2, ModuleSize = 100 };
        Assert.Contains("higher than 12000", Assert.Throws<InvalidOperationException>(() => barcode.Image).Message);
    }

    [Fact]
    public void Saved_file_has_the_dpi_and_the_colours()
    {
        string directory = TestHelpers.CreateTempDirectory();
        try
        {
            string path = Path.Combine(directory, "databar.png");
            new DataBarBarcode(Gtin, DataBarType.Stacked) { Dpi = 203, BarColor = SKColors.DarkBlue }.SaveToFile(path);
            byte[] file = File.ReadAllBytes(path);
            int phys = Enumerable.Range(0, file.Length - 4).First(i => file[i] == 'p' && file[i + 1] == 'H' && file[i + 2] == 'Y' && file[i + 3] == 's');
            Assert.Equal(7992, file[phys + 6] << 8 | file[phys + 7]);   // pixels per metre at 203 dpi
            using SKBitmap image = SKBitmap.Decode(path);
            Assert.Contains(SKColors.DarkBlue, image.Pixels);
        }
        finally { Directory.Delete(directory, true); }
    }
}
