using SkiaSharp;
using System;
using System.IO;

namespace Barcoded
{
    /// <summary>QR Code error correction level (about 7%, 15%, 25% and 30% of the symbol can be damaged).</summary>
    public enum QrErrorCorrection
    {
        L,
        M,
        Q,
        H
    }

    /// <summary>
    /// QR Code (ISO 18004, model 2); the version is chosen automatically. Text outside ASCII is encoded as UTF-8
    /// (with an ECI header), or as GS1 QR Code when <see cref="Gs1"/> is set.
    /// </summary>
    public class QrCodeBarcode
    {
        private int _moduleSize = 4;
        private int _dpi = 300;
        private Rotation _rotation = Rotation.None;

        public QrCodeBarcode(string valueToEncode, QrErrorCorrection errorCorrection = QrErrorCorrection.M)
        {
            ValueToEncode = valueToEncode;
            ErrorCorrection = errorCorrection;
        }

        /// <summary>
        /// A GS1 Digital Link QR Code: a normal QR Code (leave <see cref="Gs1"/> off) that holds the validated URI.
        /// </summary>
        public static QrCodeBarcode FromDigitalLink(Gs1DigitalLink link, QrErrorCorrection errorCorrection = QrErrorCorrection.M)
        {
            if (link == null) throw new ArgumentNullException(nameof(link));
            return new QrCodeBarcode(link.ToString(), errorCorrection);
        }

        /// <summary>
        /// Same, from an existing URI: it is checked with <see cref="Gs1DigitalLink.Parse"/> (ArgumentException if invalid)
        /// and encoded in its normalized form (numeric AIs, 14-digit GTIN, sorted query).
        /// </summary>
        public static QrCodeBarcode FromDigitalLink(string uri, QrErrorCorrection errorCorrection = QrErrorCorrection.M)
            => FromDigitalLink(Gs1DigitalLink.Parse(uri), errorCorrection);

        /// <summary>Text to encode.</summary>
        public string ValueToEncode { get; set; }

        public QrErrorCorrection ErrorCorrection { get; set; }

        /// <summary>
        /// GS1 QR Code: adds the FNC1 indicator. ValueToEncode is the plain AI element string without parentheses,
        /// for example "0109506000134352" + GS + "10ABC123", where GS is (char)29 after a variable-length AI.
        /// ASCII only. A "%" in text made only of digits, capitals and the 9 symbols QR alphanumeric mode allows
        /// would be read as a separator, so avoid it there.
        /// </summary>
        public bool Gs1 { get; set; }

        /// <summary>Pixels per module (whole pixels, so edges stay sharp). Minimum 1.</summary>
        public int ModuleSize
        {
            get => _moduleSize;
            set => _moduleSize = value < 1 ? 1 : value;
        }

        /// <summary>Image resolution, 1 to 600. Only affects the DPI metadata of saved images.</summary>
        public int Dpi
        {
            get => _dpi;
            set => _dpi = value < 1 ? 1 : value > 600 ? 600 : value;
        }

        /// <summary>Adds the 4-module quiet zone the standard requires. Turn off only if the surroundings are blank already.</summary>
        public bool Quietzone { get; set; } = true;

        /// <summary>Clockwise rotation of the image.</summary>
        public Rotation Rotation
        {
            get => _rotation;
            set
            {
                if (!Enum.IsDefined(typeof(Rotation), value))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Rotation must be None, Rotate90, Rotate180 or Rotate270.");
                _rotation = value;
            }
        }

        public ImageFormat ImageCodec { get; set; } = ImageFormat.Png;

        /// <summary>
        /// A new image on every call; the caller disposes it. SKBitmap has no resolution, so use SaveToFile
        /// or SaveImageToFile to get an image that prints at Dpi.
        /// </summary>
        public SKBitmap Image => Render();

        /// <summary>
        /// Content for the ^FD field of a Zebra ^BQ command: error level, automatic input mode, then the data
        /// (for example "MA,Hello"). The printer draws the QR itself; send ^CI28 first for non-ASCII text.
        /// GS1: the data starts with ">8" (FNC1) and each GS becomes ">8"; needs Link-OS 6.6 or later.
        /// shortcut: the ">8" separator and its position after the "MA," switches are not checked on a printer; test on hardware.
        /// </summary>
        public string ZplEncode
        {
            get
            {
                RequireValue();
                if (Gs1) return ErrorCorrection + "A,>8" + ValueToEncode.Trim((char)29).Replace(((char)29).ToString(), ">8");
                return ErrorCorrection + "A," + ValueToEncode;
            }
        }

        public void SaveToFile(string destinationPath) => SaveImageToFile(destinationPath, ImageCodec);

        public void SaveImageToFile(string destinationPath, ImageFormat format)
        {
            using (SKBitmap bitmap = Render())
            using (SKImage skImage = SKImage.FromBitmap(bitmap))
            using (SKData data = skImage.Encode(ImageHelpers.ToSkiaImageFormat(format), 100))
            {
                File.WriteAllBytes(destinationPath, ImageDpiInjector.InjectDpi(data.ToArray(), Dpi, format));
            }
        }

        private void RequireValue()
        {
            if (string.IsNullOrEmpty(ValueToEncode))
                throw new InvalidOperationException("No BarcodeValue set");
        }

        private SKBitmap Render()
        {
            RequireValue();

            bool[,] qr = QrEncoder.Encode(ValueToEncode, ErrorCorrection, Gs1);
            {
                int quiet = Quietzone ? 4 : 0;
                int modules = qr.GetLength(0);
                int size = (modules + 2 * quiet) * ModuleSize;

                var bitmap = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
                using (var canvas = new SKCanvas(bitmap))
                using (var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false })
                {
                    canvas.Clear(SKColors.White);
                    for (int y = 0; y < modules; y++)
                        for (int x = 0; x < modules; x++)
                            if (qr[y, x])
                                canvas.DrawRect((x + quiet) * ModuleSize, (y + quiet) * ModuleSize, ModuleSize, ModuleSize, paint);
                }

                SKBitmap rotated = LinearRenderer.Rotate(bitmap, (int)Rotation);
                if (rotated == null) return bitmap;
                bitmap.Dispose();
                return rotated;
            }
        }
    }
}
