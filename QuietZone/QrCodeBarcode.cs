using SkiaSharp;
using System;
using System.IO;
using System.Text;

namespace QuietZone
{
    /// <summary>QR Code error correction level (about 7%, 15%, 25% and 30% of the symbol can be damaged).</summary>
    public enum QrErrorCorrection
    {
        /// <summary>About 7%: the smallest barcode.</summary>
        L,
        /// <summary>About 15%.</summary>
        M,
        /// <summary>About 25%.</summary>
        Q,
        /// <summary>About 30%: the largest barcode.</summary>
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
        private QrErrorCorrection _errorCorrection;

        /// <summary>Creates a QR Code with this text.</summary>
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

        /// <summary>
        /// A GS1 QR Code (<see cref="Gs1"/> on) that holds the element strings. The associations between AIs are checked when the
        /// barcode is generated, so <see cref="Gs1Rules"/> can still be changed.
        /// </summary>
        /// <exception cref="ArgumentException">A value has a wrong format or content.</exception>
        public static QrCodeBarcode FromElementString(Gs1ElementString elements, QrErrorCorrection errorCorrection = QrErrorCorrection.M)
        {
            if (elements == null) throw new ArgumentNullException(nameof(elements));
            return new QrCodeBarcode(elements.ToFnc1String(), errorCorrection) { Gs1 = true };
        }

        /// <summary>Text to encode.</summary>
        public string ValueToEncode { get; set; }

        /// <summary>How much of the barcode can be damaged. A higher level gives a larger barcode.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Value is not a defined level (e.g. an integer cast to it).</exception>
        public QrErrorCorrection ErrorCorrection
        {
            get => _errorCorrection;
            set
            {
                if (!Enum.IsDefined(typeof(QrErrorCorrection), value))
                    throw new Message("UnknownErrorCorrection").OutOfRange(nameof(value), value);
                _errorCorrection = value;
            }
        }

        /// <summary>
        /// GS1 QR Code: adds the FNC1 indicator. ValueToEncode is a GS1 element string, with the AIs in parentheses
        /// ("(01)09506000134352(10)ABC123") or raw, with GS, (char)29, after each value of variable length. It is validated when
        /// the barcode is generated, with an ArgumentException that lists the errors.
        /// </summary>
        public bool Gs1 { get; set; }

        /// <summary>
        /// The rules applied when <see cref="Gs1"/> is on. Use <see cref="Gs1Validation.Relaxed"/> for internal labels.
        /// The AIs are encoded in the order that GS1 recommends; add <see cref="Gs1Validation.IgnoreOrder"/> to keep the order given.
        /// </summary>
        public Gs1Validation Gs1Rules { get; set; } = Gs1Validation.All;

        /// <summary>
        /// Pixels per module (whole pixels, so edges stay sharp). Minimum 1. An image wider than 12000 pixels is an InvalidOperationException.
        /// </summary>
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

        /// <summary>
        /// Colour of the dark modules. Many scanners use red light and see red, orange and yellow as white: use dark colours, such as black, dark blue or dark green.
        /// </summary>
        public SKColor BarColor { get; set; } = SKColors.Black;

        /// <summary>
        /// Colour of the background, quiet zone included. SKColors.Transparent gives a transparent PNG; JPEG has no transparency.
        /// </summary>
        public SKColor BackgroundColor { get; set; } = SKColors.White;

        /// <summary>Clockwise rotation of the image.</summary>
        public Rotation Rotation
        {
            get => _rotation;
            set
            {
                if (!Enum.IsDefined(typeof(Rotation), value))
                    throw new Message("UnknownRotation").OutOfRange(nameof(value), value);
                _rotation = value;
            }
        }

        /// <summary>Format that <see cref="SaveToFile"/> uses.</summary>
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
        /// Data with "^" or "~", which start the commands of the printer, is an InvalidOperationException.
        /// So is data that does not fit in the QR Code of <see cref="Image"/>, also when the printer could fit it by mixing modes.
        /// shortcut: the ">8" separator and its position after the "MA," switches are not checked on a printer; test on hardware.
        /// </summary>
        public string ZplEncode
        {
            get
            {
                string data = DataToEncode();
                if (data.IndexOfAny(new[] { '^', '~' }) >= 0)
                    throw new Message("ZplCommandInData").InvalidOperation();
                if (Gs1 && data.Contains(">8")) throw new Message("ZplSeparatorInData").InvalidOperation();
                QrEncoder.Encode(data, ErrorCorrection, Gs1);   // Only for its errors: the printer does not say that the data does not fit.
                if (!Gs1) return ErrorCorrection + "A," + data;
                return ErrorCorrection + "A,>8" + data.Replace(Gs1ElementString.Gs.ToString(), ">8");
            }
        }

        /// <summary>Saves the image to a file, with the DPI, in the format of <see cref="ImageCodec"/>.</summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public void SaveToFile(string destinationPath) => SaveImageToFile(destinationPath, ImageCodec);

        /// <summary>Saves the image to a file, with the DPI, in the given format.</summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public void SaveImageToFile(string destinationPath, ImageFormat format)
        {
            using (SKBitmap bitmap = Render())
            {
                File.WriteAllBytes(destinationPath, ImageHelpers.Encode(bitmap, format, Dpi, BarColor, BackgroundColor));
            }
        }

        private string DataToEncode()
        {
            if (string.IsNullOrEmpty(ValueToEncode))
                throw new Message("NoValue").InvalidOperation();
            if (Gs1) return Gs1ElementString.ToValidData(ValueToEncode, Gs1Rules);
            try { new UTF8Encoding(false, true).GetByteCount(ValueToEncode); }
            catch (EncoderFallbackException ex) { throw new Message("HalfCharacter", ex.Index + 1).Argument(null, ex); }
            return ValueToEncode;
        }

        private SKBitmap Render()
        {
            bool[,] qr = QrEncoder.Encode(DataToEncode(), ErrorCorrection, Gs1);
            {
                int quiet = Quietzone ? 4 : 0;
                int modules = qr.GetLength(0);
                int largest = LinearRenderer.MaximumPixelWidth / (modules + 2 * quiet);
                if (ModuleSize > largest)
                    throw new Message("ModuleSizeTooLarge", LinearRenderer.MaximumPixelWidth, largest).InvalidOperation();
                int size = (modules + 2 * quiet) * ModuleSize;

                var bitmap = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
                using (var canvas = new SKCanvas(bitmap))
                using (var paint = new SKPaint { Color = BarColor, IsAntialias = false })
                {
                    canvas.Clear(BackgroundColor);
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
