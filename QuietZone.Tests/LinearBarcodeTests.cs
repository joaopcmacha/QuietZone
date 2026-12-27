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
        int width = barcode.Image.Read(i => i.Width);
        int x = barcode.Encoder.XDimension;
        _ = barcode.ZplEncode;
        _ = barcode.MinimumPointWidth;

        Assert.Equal(x, barcode.Encoder.XDimension);
        Assert.Equal(width, barcode.Image.Read(i => i.Width));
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
            int longBars = symbology == Symbology.Ean13 ? 50 : 0;
            int height = barcode.Image.Read(i => i.Height) - barcode.Encoder.BarcodeHeight - longBars;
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
        using var image = barcode.Image;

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
            return barcode.Image.Read(i => i.Height);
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
        using var image = barcode.Image;
        int left = (image.Width - barcode.Encoder.BarcodeWidth) / 2;

        for (int digit = 0; digit < digitsPerSide * 2; digit++)
        {
            // Start pattern of 3 modules, 7 modules for each digit, and 5 modules in the middle.
            int cell = left + (3 + digit * 7 + (digit >= digitsPerSide ? 5 : 0)) * x;
            // The font has 50 pixels. A digit is not always in the middle of its own width, but it is close.
            Assert.InRange(InkCentre(image, cell - x, cell + 8 * x, barcode.Encoder.BarcodeHeight + 5 * x, image.Height, dark: true) - (cell + 3.5 * x), -5, 5);
        }
    }

    // GS1 General Specifications 5.2.3.2: the guard bars go down 5 modules more than the others. In UPC-A, the first and last digits too.
    // The modules are counted from the first bar.
    [Theory]
    [InlineData(Symbology.Ean13, "5901234123457", new[] { 0, 2, 46, 48, 92, 94 }, false)]
    [InlineData(Symbology.Ean8, "96385074", new[] { 0, 2, 32, 34, 64, 66 }, false)]
    [InlineData(Symbology.UpcA, "036000291452", new[] { 0, 2, 46, 48, 92, 94 }, true)]
    public void Guard_bars_are_5_modules_longer(Symbology symbology, string value, int[] guards, bool withOuterDigits)
    {
        foreach (var position in new[] { HumanReadablePosition.Embedded, HumanReadablePosition.Below, HumanReadablePosition.Above, HumanReadablePosition.Hidden })
        {
            const int x = 6;
            var barcode = new LinearBarcode(value, symbology);
            barcode.Encoder.XDimension = x;
            barcode.Encoder.BarcodeHeight = 200;
            barcode.Encoder.SetHumanReadablePosition(position);
            using var image = barcode.Image;
            int left = (image.Width - barcode.Encoder.BarcodeWidth) / 2;
            int modules = barcode.Encoder.BarcodeWidth / x;
            bool Dark(int module, int y) => image.GetPixel(left + module * x + x / 2, y).Red < 128;
            int top = Enumerable.Range(0, image.Height).First(y => Dark(0, y) && Dark(modules - 1, y));

            var bars = Enumerable.Range(0, modules).Where(m => Dark(m, top)).ToList();
            var longBars = bars.Where(m => guards.Contains(m) || (withOuterDigits && (m is >= 3 and <= 9 or >= 85 and <= 91))).ToList();
            Assert.Equal(guards, longBars.Intersect(guards));
            Assert.All(bars, m => Assert.True(Dark(m, top + 199)));
            Assert.Equal(longBars, Enumerable.Range(0, modules).Where(m => Dark(m, top + 200)));
            Assert.All(longBars, m => Assert.True(Dark(m, top + 200 + 5 * x - 1)));
            if (position is HumanReadablePosition.Hidden or HumanReadablePosition.Above) Assert.Equal(top + 200 + 5 * x, image.Height);
            else Assert.All(guards, m => Assert.False(Dark(m, top + 200 + 5 * x)));
        }
    }

    [Theory]
    [InlineData(Symbology.Ean13, "5901234123457", ZXing.BarcodeFormat.EAN_13)]
    [InlineData(Symbology.Ean8, "96385074", ZXing.BarcodeFormat.EAN_8)]
    [InlineData(Symbology.UpcA, "036000291452", ZXing.BarcodeFormat.UPC_A)]
    public void Digits_do_not_touch_the_guard_bars(Symbology symbology, string value, ZXing.BarcodeFormat format)
    {
        foreach (int x in new[] { 3, 6, 12 })
        {
            var barcode = new LinearBarcode(value, symbology);
            barcode.Encoder.XDimension = x;
            barcode.Encoder.SetHumanReadableFont("Arial", 100); // as large as it fits
            using var image = barcode.Image;
            int left = (image.Width - barcode.Encoder.BarcodeWidth) / 2;
            int middle = (barcode.Encoder.BarcodeWidth / x) / 2;

            // The spaces on each side of the three guard patterns stay white.
            foreach (int module in new[] { -1, 1, middle, barcode.Encoder.BarcodeWidth / x - 2, barcode.Encoder.BarcodeWidth / x })
            {
                Assert.All(Enumerable.Range(barcode.Encoder.BarcodeHeight, 5 * x), y => Assert.True(image.GetPixel(left + module * x + x / 2, y).Red > 128));
            }
            Assert.Equal(value, TestHelpers.Decode(barcode, format).Text);
        }
    }

    // GS1 General Specifications 5.2.5: the first and last digits have at most 4 modules, are 5 modules away from the bars and end at
    // the same line as the others. All the digits are 0 here, so their pixels can be compared.
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(12)]
    public void First_and_last_digits_of_upc_a_are_smaller(int x)
    {
        var barcode = new LinearBarcode("000000000000", Symbology.UpcA);
        barcode.Encoder.XDimension = x;
        using var image = barcode.Image;
        int left = (image.Width - barcode.Encoder.BarcodeWidth) / 2;
        int right = left + barcode.Encoder.BarcodeWidth;
        int top = barcode.Encoder.BarcodeHeight;

        (int Left, int Right, int Top, int Bottom) Ink(int start, int end)
        {
            var dark = (from px in Enumerable.Range(start, end - start) from py in Enumerable.Range(top, image.Height - top)
                        where image.GetPixel(px, py).Red < 128 select (px, py)).ToList();
            Assert.NotEmpty(dark);
            return (dark.Min(d => d.px), dark.Max(d => d.px) + 1, dark.Min(d => d.py), dark.Max(d => d.py) + 1);
        }
        var first = Ink(0, left);
        var last = Ink(right, image.Width);
        var second = Ink(left + 10 * x, left + 17 * x); // after the start pattern (3) and the first digit (7)

        foreach (var outer in new[] { first, last })
        {
            Assert.InRange(outer.Right - outer.Left, 1, 4 * x);
            Assert.InRange(outer.Bottom, second.Bottom - 1, second.Bottom + 1);
            Assert.InRange((outer.Bottom - outer.Top) / (double)(second.Bottom - second.Top), 0.5, 0.65); // 4 / 7 = 0.57
        }
        Assert.InRange(left - first.Right, 5 * x, 6 * x);
        Assert.InRange(last.Left - right, 5 * x, 6 * x);
        Assert.True(second.Top - top >= 0.5 * x);
    }

    [Fact]
    public void Characters_of_the_encoding_row_are_centred()
    {
        const int x = 10;
        var barcode = new LinearBarcode("HHH", Symbology.Code128BA);
        barcode.Encoder.XDimension = x;
        barcode.Encoder.ShowEncoding = true;
        using var image = barcode.Image;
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
                using var image = barcode.Image;
                int required = modules * barcode.Encoder.XDimension;

                Assert.True(Enumerable.Range(0, required).All(i => image.GetPixel(i, 0).Red > 128 && image.GetPixel(image.Width - 1 - i, 0).Red > 128),
                    symbology + " at " + dpi + " dpi, X " + barcode.Encoder.XDimension);
            }
        }
    }

    [Theory]
    [InlineData(2000, 296)]    // 1972 pixels of bars
    [InlineData(100, 75)]      // thin bars: 0.25 inches
    public void Minimum_height_uses_the_width_that_TargetWidth_gives(int targetWidth, int height)
    {
        var barcode = new LinearBarcode("123456", Symbology.Code128BAC);
        barcode.Encoder.XDimension = 20;
        barcode.Encoder.TargetWidth = targetWidth;
        using var image = barcode.Image;
        Assert.Equal(height, barcode.Encoder.BarcodeHeight);
    }

    // GS1 General Specifications 26.0, 5.12.3. At 300 dpi, 31.75 mm is 375 pixels, 12.70 mm is 150 and 5.08 mm is 60.
    [Theory]
    [InlineData(Symbology.GS1128, "(00)106141411234567897", BarcodeHeightRule.Gs1, 5, 375)]
    [InlineData(Symbology.GS1128, "(00)106141411234567897", BarcodeHeightRule.Gs1SmallItem, 5, 150)]
    [InlineData(Symbology.GS1128, "(00)106141411234567897", BarcodeHeightRule.Gs1Minimum, 5, 60)]
    [InlineData(Symbology.I2of5, "09506000134352", BarcodeHeightRule.Gs1, 5, 375)]
    [InlineData(Symbology.I2of5C, "0950600013435", BarcodeHeightRule.Gs1Minimum, 5, 60)]
    [InlineData(Symbology.Ean13, "5901234123457", BarcodeHeightRule.Gs1, 6, 416)]          // 69.24 X
    [InlineData(Symbology.Ean13, "5901234123457", BarcodeHeightRule.Gs1Minimum, 6, 416)]   // cannot be reduced
    [InlineData(Symbology.UpcA, "036000291452", BarcodeHeightRule.Gs1, 3, 216)]            // 18.28 mm
    [InlineData(Symbology.Ean8, "73513537", BarcodeHeightRule.Gs1, 6, 332)]                // 55.24 X
    [InlineData(Symbology.Ean8, "73513537", BarcodeHeightRule.Gs1SmallItem, 3, 173)]       // 14.58 mm
    public void Height_rule_gives_the_minimum_of_GS1(Symbology symbology, string value, BarcodeHeightRule rule, int x, int expected)
    {
        foreach (int wanted in new[] { 1, 1000 })
        {
            var barcode = new LinearBarcode(value, symbology);
            barcode.Encoder.HeightRule = rule;
            barcode.Encoder.XDimension = x;
            barcode.Encoder.BarcodeHeight = wanted;
            _ = barcode.Vectors;
            Assert.Equal(Math.Max(wanted, expected), barcode.Encoder.BarcodeHeight);
        }
    }

    [Theory]
    [InlineData(Symbology.Code128BAC, "123456")]
    [InlineData(Symbology.GS1128, "(00)106141411234567897")]
    [InlineData(Symbology.I2of5, "09506000134352")]
    [InlineData(Symbology.Ean13, "5901234123457")]
    public void Without_a_height_rule_the_height_is_the_one_that_was_set(Symbology symbology, string value)
    {
        var barcode = new LinearBarcode(value, symbology);
        int Height(int? wanted)
        {
            if (wanted != null) barcode.Encoder.BarcodeHeight = wanted.Value;
            using var image = barcode.Image;
            Assert.True(image.Height >= barcode.Encoder.BarcodeHeight);
            return barcode.Encoder.BarcodeHeight;
        }

        int minimum = Height(null);   // the one of Default
        Assert.True(minimum >= 75);
        barcode.Encoder.HeightRule = BarcodeHeightRule.None;
        Assert.Equal(minimum, Height(null));   // not set
        foreach (int wanted in new[] { 1, 20, 1000 })
        {
            Assert.Equal(wanted, Height(wanted));
            Assert.False(barcode.Encoder.BarcodeHeightChanged);
        }
        Assert.Equal(2400, Height(5000));
        Assert.Equal(minimum, Height(0));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Small_item_rule_counts_the_quiet_zones_also_when_they_are_not_drawn(bool quietzone)
    {
        var barcode = new LinearBarcode("(01)09506000134352", Symbology.GS1128);
        barcode.Encoder.HeightRule = BarcodeHeightRule.Gs1SmallItem;
        barcode.Encoder.XDimension = 10;
        barcode.Encoder.Quietzone = quietzone;
        _ = barcode.Vectors;
        Assert.Equal((int)Math.Ceiling((barcode.Encoder.BarcodeWidth + 200) * 0.15), barcode.Encoder.BarcodeHeight);
        Assert.True(barcode.Encoder.BarcodeHeight > 150);
    }

    [Fact]
    public void Height_rule_of_GS1_is_an_error_in_other_barcodes()
    {
        foreach (var barcode in new[] { new LinearBarcode("ABC", Symbology.Code128BAC), new LinearBarcode("ABC", Symbology.Code39), new LinearBarcode("123456", Symbology.I2of5) })
        {
            barcode.Encoder.HeightRule = BarcodeHeightRule.Gs1;
            Assert.Contains("ITF-14", Assert.Throws<InvalidOperationException>(() => barcode.Image).Message);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => new LinearBarcode("1", Symbology.Code39).Encoder.HeightRule = (BarcodeHeightRule)9);
    }

    private static LinearBarcode WithLabel(string value, Symbology symbology = Symbology.Code128BAC)
    {
        var barcode = new LinearBarcode(value, symbology);
        barcode.Encoder.SetHumanReadablePosition("Below");
        return barcode;
    }
}
