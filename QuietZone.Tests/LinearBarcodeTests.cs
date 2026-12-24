using QuietZone;
using SkiaSharp;

namespace QuietZone.Tests;

/// <summary>Input checks, and one object used for several barcodes: it must give the same result as a new one.</summary>
public class LinearBarcodeTests
{
    private static string Encoded(string value, Symbology symbology)
    {
        var barcode = new LinearBarcode(value, symbology);
        _ = barcode.ZplEncode;
        return barcode.Encoder.EncodedValue;
    }

    [Theory]
    [InlineData(Symbology.Ean13, "05601234567892", "5601234567892")]   // GTIN-14 with a zero in front
    [InlineData(Symbology.Ean13, "0036000291452", "0036000291452")]    // UPC-A as 13 digits
    [InlineData(Symbology.Ean13, "978-0-306-40615-7", "9780306406157")]
    [InlineData(Symbology.UpcA, "0036000291452", "036000291452")]
    [InlineData(Symbology.UpcA, "036000291452", "036000291452")]
    [InlineData(Symbology.Ean8, "00000073513537", "73513537")]
    [InlineData(Symbology.Ean8, "123", "00001236")]                    // short values still get zeros in front
    public void Ean_and_upc_keep_the_product_number(Symbology symbology, string value, string expected)
    {
        Assert.Equal(expected, Encoded(value, symbology));
    }

    [Theory]
    [InlineData(Symbology.Ean13, "5901234123450")]    // wrong check digit
    [InlineData(Symbology.UpcA, "036000291453")]
    [InlineData(Symbology.Ean8, "73513538")]
    [InlineData(Symbology.Ean13, "15601234567899")]   // GTIN-14 of a case: does not fit
    [InlineData(Symbology.UpcA, "5901234123457")]
    [InlineData(Symbology.Ean8, "5901234123457")]
    public void Ean_and_upc_reject_a_wrong_check_digit_or_too_many_digits(Symbology symbology, string value)
    {
        Assert.Throws<ArgumentException>(() => Encoded(value, symbology));
    }

    // ZplEncode goes first: before the fix, Image never returned for I2of5.
    [Theory]
    [InlineData(Symbology.I2of5)]
    [InlineData(Symbology.I2of5C)]
    [InlineData(Symbology.Ean13)]
    [InlineData(Symbology.UpcA)]
    [InlineData(Symbology.Ean8)]
    public void Value_without_digits_is_rejected(Symbology symbology)
    {
        var barcode = new LinearBarcode("N/A", symbology);

        Assert.Throws<ArgumentException>(() => barcode.ZplEncode);
        Assert.Throws<ArgumentException>(() => barcode.MinimumPointWidth);
        Assert.Throws<ArgumentException>(() => barcode.Image);
    }

    [Theory]
    [InlineData("EAN-13")]
    [InlineData("11")]
    [InlineData("Code39,Code39C")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_symbology_name_is_rejected(string name)
    {
        Assert.Throws<ArgumentException>(() => new LinearBarcode("5901234123457", name));
    }

    [Fact]
    public void Every_listed_name_is_accepted()
    {
        Assert.All(LinearBarcode.GetSymbologies(), n => Assert.Equal(n, new LinearBarcode("1", n).Symbology.ToString()));

        var encoder = new LinearBarcode("1", Symbology.Code39).Encoder;
        Assert.All(LinearBarcode.GetHumanReadablePositions(), n =>
        {
            encoder.SetHumanReadablePosition(n);
            Assert.Equal(n, encoder.HumanReadablePosition.ToString());
        });
    }

    [Theory]
    [InlineData("top", HumanReadablePosition.Above)]
    [InlineData("Bottom", HumanReadablePosition.Below)]
    [InlineData("embedded", HumanReadablePosition.Embedded)]
    public void Label_position_accepts_other_names_and_any_case(string name, HumanReadablePosition expected)
    {
        var encoder = new LinearBarcode("1", Symbology.Code39).Encoder;
        encoder.SetHumanReadablePosition(name);

        Assert.Equal(expected, encoder.HumanReadablePosition);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("Under")]
    [InlineData(null)]
    public void Unknown_label_position_is_rejected(string name)
    {
        var encoder = new LinearBarcode("1", Symbology.Code39).Encoder;

        Assert.Throws<ArgumentException>(() => encoder.SetHumanReadablePosition(name));
    }

    [Fact]
    public void Undefined_label_position_is_rejected()
    {
        var encoder = new LinearBarcode("1", Symbology.Code39).Encoder;

        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SetHumanReadablePosition((HumanReadablePosition)9));
        encoder.SetHumanReadablePosition(HumanReadablePosition.Below);
        Assert.Equal(HumanReadablePosition.Below, encoder.HumanReadablePosition);
    }

    [Theory]
    [InlineData("GIF")]
    [InlineData("BMP")]
    [InlineData("2")]
    public void Unknown_image_format_is_rejected(string name)
    {
        Assert.Throws<ArgumentException>(() => new LinearBarcode("ABC", Symbology.Code39).SaveImage(name));
    }

    [Theory]
    [InlineData("jpg")]
    [InlineData("JPEG")]
    public void Jpeg_has_two_names(string name)
    {
        Assert.Equal(new byte[] { 0xFF, 0xD8 }, new LinearBarcode("ABC", Symbology.Code39).SaveImage(name).Take(2));
    }

    [Fact]
    public void Every_image_format_can_be_saved()
    {
        Assert.All(Enum.GetNames(typeof(ImageFormat)), n => Assert.NotEmpty(new LinearBarcode("ABC", Symbology.Code39).SaveImage(n)));
    }

    [Fact]
    public void Label_follows_the_value()
    {
        var reused = WithLabel("ABC");
        _ = reused.Image;
        reused.ValueToEncode = "XYZ";

        Assert.Equal(WithLabel("XYZ").SaveImage("png"), reused.SaveImage("png"));
        Assert.Equal("", reused.Encoder.HumanReadableValue);
    }

    [Theory]
    [InlineData("target width")]
    [InlineData("value")]
    [InlineData("dpi")]
    [InlineData("ratio")]
    [InlineData("height")]
    public void Reused_object_gives_the_same_image_as_a_new_one(string setting)
    {
        void First(LinearBarcode b)
        {
            if (setting == "target width") b.Encoder.TargetWidth = 1000;
            if (setting == "value") b.ValueToEncode = "A MUCH LONGER VALUE 1234567890";
            if (setting == "dpi") b.Encoder.Dpi = 600;
            if (setting == "ratio") b.Encoder.WideBarRatio = 3;
            if (setting == "height") b.Encoder.BarcodeHeight = 500;
        }
        void Second(LinearBarcode b)
        {
            if (setting == "target width") b.Encoder.TargetWidth = 300;
            if (setting == "value") b.ValueToEncode = "ABC";
            if (setting == "dpi") b.Encoder.Dpi = 200;
            if (setting == "ratio") b.Encoder.WideBarRatio = 2;
            if (setting == "height") b.Encoder.BarcodeHeight = 1;
        }

        foreach (Symbology symbology in new[] { Symbology.Code39, Symbology.Code128BAC })
        {
            var reused = new LinearBarcode("ABC", symbology);
            First(reused);
            byte[] before = reused.SaveImage("png");
            Second(reused);
            var fresh = new LinearBarcode("ABC", symbology);
            Second(fresh);

            Assert.Equal(fresh.SaveImage("png"), reused.SaveImage("png"));
            if (setting != "ratio" || symbology == Symbology.Code39) Assert.NotEqual(before, reused.SaveImage("png"));
        }
    }

    [Fact]
    public void Wide_bar_ratio_can_change_in_interleaved_2_of_5()
    {
        var barcode = new LinearBarcode("1234", Symbology.I2of5);
        int wide = barcode.MinimumPointWidth;
        barcode.Encoder.WideBarRatio = 2;

        // Each digit has 2 wide elements, and the stop pattern has 1.
        Assert.Equal(wide - 9, barcode.MinimumPointWidth);
    }

    [Fact]
    public void Changed_flags_compare_the_last_request_with_the_value_used()
    {
        var barcode = new LinearBarcode("ABC", Symbology.Code39);
        var encoder = barcode.Encoder;
        _ = barcode.Image;
        Assert.True(encoder.XDimensionChanged);
        Assert.True(encoder.BarcodeHeightChanged);

        encoder.XDimension = 5;
        encoder.BarcodeHeight = 400;
        encoder.Dpi = 1000;
        Assert.True(encoder.DpiChanged);
        encoder.Dpi = 300;
        _ = barcode.Image;

        Assert.False(encoder.XDimensionChanged);
        Assert.False(encoder.BarcodeHeightChanged);
        Assert.False(encoder.DpiChanged);
        Assert.Equal(5, encoder.XDimension);
        Assert.Equal(400, encoder.BarcodeHeight);
    }

    [Fact]
    public void Reading_the_zpl_or_the_width_does_not_change_the_size_of_the_image()
    {
        var barcode = new LinearBarcode("ABC", Symbology.Code39);
        barcode.Encoder.TargetWidth = 1000;
        int width = barcode.Image.Width;
        int x = barcode.Encoder.XDimension;
        _ = barcode.ZplEncode;
        _ = barcode.MinimumPointWidth;

        Assert.Equal(x, barcode.Encoder.XDimension);
        Assert.Equal(width, barcode.Image.Width);
    }

    [Theory]
    [InlineData(Symbology.Code128BAC)]
    [InlineData(Symbology.Ean13)]
    public void Label_font_size_is_in_points(Symbology symbology)
    {
        // The height of the image grows with the label. 6 and 12 points are 25 and 50 pixels at 300 dpi.
        int Height(float points)
        {
            var barcode = WithLabel("5901234123457", symbology);
            barcode.Encoder.XDimension = 10;
            barcode.Encoder.SetHumanReadableFont("Arial", points);
            int height = barcode.Image.Height - barcode.Encoder.BarcodeHeight;
            Assert.Equal(points, barcode.Encoder.HumanReadableFontSize);
            Assert.False(barcode.Encoder.HumanReadableFontSizeChanged);
            return height;
        }
        float LineHeight(float pixels)
        {
            using var font = new SKFont(SKTypeface.FromFamilyName("Arial"), pixels);
            return font.Metrics.Descent - font.Metrics.Ascent;
        }

        Assert.InRange(Height(6), LineHeight(25), LineHeight(25) + 2);
        Assert.InRange(Height(12), LineHeight(50), LineHeight(50) + 2);
    }

    [Fact]
    public void Label_too_wide_for_the_bars_gets_smaller_and_sets_the_flag()
    {
        var barcode = WithLabel("ABC");
        barcode.Encoder.SetHumanReadableFont("Arial", 200);
        var image = barcode.Image;

        Assert.True(barcode.Encoder.HumanReadableFontSizeChanged);
        Assert.Equal(barcode.Encoder.BarcodeWidth, image.Width);

        barcode.Encoder.SetHumanReadableFont("Arial", 6);
        _ = barcode.Image;
        Assert.False(barcode.Encoder.HumanReadableFontSizeChanged);
    }

    [Fact]
    public void Encoding_row_font_size_is_used()
    {
        int Height(float points)
        {
            var barcode = new LinearBarcode("ABC", Symbology.Code128BAC);
            barcode.Encoder.XDimension = 10;
            barcode.Encoder.ShowEncoding = true;
            barcode.Encoder.SetEncodingFontFamily("Arial", points);
            return barcode.Image.Height;
        }

        Assert.True(Height(4) < Height(8));
    }

    /// <summary>Middle of the pixels of one colour in an area, in x.</summary>
    private static double InkCentre(SKBitmap image, int left, int right, int top, int bottom, bool dark)
    {
        var columns = Enumerable.Range(left, right - left)
            .Where(x => Enumerable.Range(top, bottom - top).Any(y => image.GetPixel(x, y).Red < 128 == dark)).ToList();
        Assert.NotEmpty(columns);
        return (columns.First() + columns.Last() + 1) / 2.0;
    }

    [Theory]
    [InlineData(Symbology.Ean13, "5901234123457", 6)]
    [InlineData(Symbology.Ean8, "73513537", 4)]
    public void Digits_are_centred_below_their_bars(Symbology symbology, string value, int digitsPerSide)
    {
        const int x = 10;
        var barcode = WithLabel(value, symbology);
        barcode.Encoder.XDimension = x;
        var image = barcode.Image;
        int left = (image.Width - barcode.Encoder.BarcodeWidth) / 2;

        for (int digit = 0; digit < digitsPerSide * 2; digit++)
        {
            // Start pattern of 3 modules, 7 modules for each digit, and 5 modules in the middle.
            int cell = left + (3 + digit * 7 + (digit >= digitsPerSide ? 5 : 0)) * x;
            // The font has 50 pixels. A digit is not always in the middle of its own width, but it is close.
            Assert.InRange(InkCentre(image, cell - x, cell + 8 * x, barcode.Encoder.BarcodeHeight, image.Height, dark: true) - (cell + 3.5 * x), -5, 5);
        }
    }

    [Fact]
    public void Characters_of_the_encoding_row_are_centred()
    {
        const int x = 10;
        var barcode = new LinearBarcode("HHH", Symbology.Code128BA);
        barcode.Encoder.XDimension = x;
        barcode.Encoder.ShowEncoding = true;
        var image = barcode.Image;
        int bottom = image.Height - barcode.Encoder.BarcodeHeight;

        // The start symbol has 11 modules, with white text on black. The next one has black text inside a border.
        Assert.InRange(InkCentre(image, 0, 11 * x, 0, bottom, dark: false), 5.5 * x - 4, 5.5 * x + 4);
        Assert.InRange(InkCentre(image, 11 * x + 3, 22 * x - 3, 3, bottom - 3, dark: true), 16.5 * x - 4, 16.5 * x + 4);
    }

    // GS1 General Specifications: the smallest quiet zones, in modules. The image has the same margin on both sides, so the largest one counts.
    [Theory]
    [InlineData(Symbology.Ean13, "5901234123457", 11)]
    [InlineData(Symbology.UpcA, "036000291452", 9)]
    [InlineData(Symbology.Ean8, "73513537", 7)]
    [InlineData(Symbology.GS1128, "(01)09506000134352", 10)]
    public void Quiet_zone_is_large_enough(Symbology symbology, string value, int modules)
    {
        foreach (int dpi in new[] { 96, 203, 300, 600 })
        {
            foreach (int x in new[] { 1, 4, 7, 12 })
            {
                var barcode = new LinearBarcode(value, symbology);
                barcode.Encoder.SetHumanReadablePosition("Hidden");
                barcode.Encoder.Dpi = dpi;
                barcode.Encoder.XDimension = x;
                barcode.Encoder.Quietzone = true;
                var image = barcode.Image;
                int required = modules * barcode.Encoder.XDimension;

                Assert.True(Enumerable.Range(0, required).All(i => image.GetPixel(i, 0).Red > 128 && image.GetPixel(image.Width - 1 - i, 0).Red > 128),
                    symbology + " at " + dpi + " dpi, X " + barcode.Encoder.XDimension);
            }
        }
    }

    private static LinearBarcode WithLabel(string value, Symbology symbology = Symbology.Code128BAC)
    {
        var barcode = new LinearBarcode(value, symbology);
        barcode.Encoder.SetHumanReadablePosition("Below");
        return barcode;
    }
}
