using QuietZone;
using SkiaSharp;
using ZXing;
using ZXing.Common;

namespace QuietZone.Tests;

internal static class TestHelpers
{
    public static string CreateTempDirectory() =>
        Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "quietzone-tests-" + Guid.NewGuid().ToString("N"))).FullName;

    /// <summary>Barcode com parametros que um leitor consegue ler (X-dimension 2, zona de silencio, altura suficiente).</summary>
    public static LinearBarcode Create(string value, Symbology symbology)
    {
        var barcode = new LinearBarcode(value, symbology);
        barcode.Encoder.XDimension = 2;
        barcode.Encoder.BarcodeHeight = 100;
        barcode.Encoder.Quietzone = true;
        return barcode;
    }

    /// <summary>
    /// Reads something from an image and disposes it. Without this, on .NET Framework the garbage collector can free a temporary
    /// image ("barcode.Image.Pixels") while SkiaSharp is still reading it.
    /// </summary>
    public static T Read<T>(this SKBitmap image, Func<SKBitmap, T> read)
    {
        using (image) return read(image);
    }

    /// <summary>Descodifica a imagem gerada com o ZXing (leitor independente da biblioteca).</summary>
    public static Result Decode(LinearBarcode barcode, BarcodeFormat format, bool assumeGs1 = false)
    {
        var hints = new Dictionary<DecodeHintType, object>
        {
            [DecodeHintType.POSSIBLE_FORMATS] = new List<BarcodeFormat> { format },
            [DecodeHintType.TRY_HARDER] = true,
        };
        if (assumeGs1) hints[DecodeHintType.ASSUME_GS1] = true;

        var result = new MultiFormatReader().decode(ToBinaryBitmap(barcode), hints);
        Assert.NotNull(result);
        return result;
    }

    public static BinaryBitmap ToBinaryBitmap(LinearBarcode barcode) => barcode.Image.Read(ToBinaryBitmap);

    public static BinaryBitmap ToBinaryBitmap(SKBitmap image)
    {
        return new BinaryBitmap(new HybridBinarizer(ToSource(image)));
    }

    /// <summary>Descodifica um QR Code com o ZXing. Para os testes de QR (ver QrCodeTests), quando a biblioteca os gerar.</summary>
    public static Result DecodeQr(SKBitmap image) => DecodeMatrix(image, BarcodeFormat.QR_CODE);

    public static Result DecodeMatrix(SKBitmap image, BarcodeFormat format)
    {
        var hints = new Dictionary<DecodeHintType, object>
        {
            [DecodeHintType.POSSIBLE_FORMATS] = new List<BarcodeFormat> { format },
            [DecodeHintType.TRY_HARDER] = true,
        };
        // O HybridBinarizer falha por vezes em imagens sinteticas perfeitas (depende do tamanho do modulo); tenta os dois.
        var result = new MultiFormatReader().decode(ToBinaryBitmap(image), hints) ?? new MultiFormatReader().decode(ToGlobalBitmap(image), hints);
        Assert.NotNull(result);
        return result;
    }

    /// <summary>A copy with a white margin, which ZXing needs and GS1 DataBar does not have.</summary>
    public static SKBitmap WithMargin(SKBitmap image, int pixels)
    {
        var result = new SKBitmap(image.Width + 2 * pixels, image.Height + 2 * pixels, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.White);
        canvas.DrawBitmap(image, pixels, pixels);
        return result;
    }

    private static BinaryBitmap ToGlobalBitmap(SKBitmap image)
    {
        return new BinaryBitmap(new GlobalHistogramBinarizer(ToSource(image)));
    }

    // Reads the pixels in place: in SkiaSharp 3.119.0, SKBitmap.Copy crashes on .NET Framework when the garbage collector runs during the copy.
    private static RGBLuminanceSource ToSource(SKBitmap image) => new(image.Bytes, image.Width, image.Height, image.ColorType switch
    {
        SKColorType.Bgra8888 => RGBLuminanceSource.BitmapFormat.BGRA32,
        SKColorType.Rgba8888 => RGBLuminanceSource.BitmapFormat.RGBA32,
        _ => throw new NotSupportedException(image.ColorType.ToString()),
    });

    /// <summary>Digito de controlo mod-10 GS1 (EAN/UPC/ITF), calculado aqui de forma independente da biblioteca.</summary>
    public static int Mod10CheckDigit(string digits)
    {
        int sum = 0;
        for (int i = 0; i < digits.Length; i++)
        {
            int d = digits[digits.Length - 1 - i] - '0';
            sum += i % 2 == 0 ? d * 3 : d;
        }
        return (10 - sum % 10) % 10;
    }
}
