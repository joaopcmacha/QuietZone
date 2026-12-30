using SkiaSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace QuietZone
{
    /// <summary>
    /// Linear (one-dimensional) barcode.
    /// </summary>
    public class LinearBarcode
    {
        /// <summary>
        /// Value to encode. For <see cref="Symbology.GS1128"/> it is a GS1 element string, with the AIs in parentheses
        /// ("(01)09506000134352(10)ABC123") or raw, with GS, (char)29, after each value of variable length. It is validated when
        /// the barcode is generated, with an ArgumentException that lists the errors. A GS1-128 barcode holds at most 48 characters
        /// (GS1 General Specifications 5.4.4.3), counting the AIs and the GS separators but not the parentheses.
        /// </summary>
        public string ValueToEncode { get; set; }

        /// <summary>
        /// The rules applied to <see cref="Symbology.GS1128"/>. Use <see cref="Gs1Validation.Relaxed"/> for internal labels.
        /// The AIs are encoded in the order that GS1 recommends; add <see cref="Gs1Validation.IgnoreOrder"/> to keep the order given.
        /// </summary>
        public Gs1Validation Gs1Rules { get; set; } = Gs1Validation.All;

        private const int Gs1128MaxLength = 48;

        private string DataToEncode()
        {
            if (string.IsNullOrWhiteSpace(ValueToEncode)) throw new Message("NoValue").InvalidOperation();
            if (Symbology != Symbology.GS1128) return ValueToEncode;

            string data = Gs1ElementString.ToValidData(ValueToEncode, Gs1Rules);
            if (data.Length > Gs1128MaxLength)
                throw new Message("Gs1128TooLong", data.Length, Gs1128MaxLength).Argument();
            return data;
        }

        private void Generate()
        {
            Encoder.Generate(DataToEncode());
            Encoder.SetSizes();
        }

        /// <summary>
        /// Barcode symbology.
        /// </summary>
        public Symbology Symbology { get; }

        /// <summary>
        /// Barcode image: a new one on every call, which the caller disposes. Keep it in a "using" variable while it is read: the garbage
        /// collector can free a temporary image, as in "barcode.Image.Pixels", during the read.
        /// </summary>
        /// <remarks>
        /// SKBitmap has no resolution, so re-encoding this image (e.g. Image.Encode) loses the Dpi metadata.
        /// Use SaveToFile, SaveImageToFile or SaveImage to get an image that prints at Encoder.Dpi.
        /// </remarks>
        public SKBitmap Image
        {
            get
            {
                Generate();
                return LinearRenderer.Draw(Encoder);
            }
        }

        /// <summary>
        /// Barcode vectors.
        /// </summary>
        public LinearVectors Vectors
        {
            get
            {
                Generate();
                return new LinearVectors(Encoder);
            }
        }

        /// <summary>
        /// Minimum point width for the given encoding value.
        /// </summary>
        public int MinimumPointWidth
        {
            get
            {
                Encoder.Generate(DataToEncode());
                return Encoder.LinearEncoding.MinimumWidth;
            }
        }

        /// <summary>
        /// Content for the ^FD field of the Zebra command of this symbology (^BC, ^B3, ^B2, ^BE, ^BU or ^B8). The printer draws the barcode itself.
        /// </summary>
        public string ZplEncode
        {
            get
            {
                Encoder.Generate(DataToEncode());
                return Encoder.ZplEncode;
            }
        }

        /// <summary>
        /// Barcode symbology encoder.
        /// </summary>
        public LinearEncoder Encoder { get; }

        /// <summary>
        /// Creates a barcode image from the declared value and desired symbology.
        /// </summary>
        /// <param name="barcodeValue">Barcode value string.</param>
        /// <param name="symbology">Barcode symbology string, in any case: one of <see cref="GetSymbologies"/>.</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentException">Unknown symbology name.</exception>
        public LinearBarcode(string barcodeValue, string symbology) : this(barcodeValue, LinearHelpers.ParseName<Symbology>(symbology))
        {
        }

        /// <summary>
        /// Creates a barcode image from the declared value and desired symbology.
        /// </summary>
        /// <param name="barcodeValue">Barcode value string.</param>
        /// <param name="symbology">Barcode symbology</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentOutOfRangeException">Value is not a defined symbology (e.g. an integer cast to it).</exception>
        public LinearBarcode(string barcodeValue, Symbology symbology)
        {
            this.ValueToEncode = barcodeValue ?? throw new ArgumentNullException(nameof(barcodeValue));
            Symbology = symbology;

            switch (symbology)
            {
                case Symbology.Code128ABC:
                case Symbology.Code128BAC:
                case Symbology.Code128AB:
                case Symbology.Code128BA:
                case Symbology.GS1128:
                    Encoder = new Code128Encoder(symbology);
                    break;
                case Symbology.Code39:
                case Symbology.Code39C:
                case Symbology.Code39Full:
                case Symbology.Code39FullC:
                    Encoder = new Code39Encoder(symbology);
                    break;
                case Symbology.I2of5:
                case Symbology.I2of5C:
                    Encoder = new Interleaved2Of5Encoder(symbology);
                    break;
                case Symbology.Ean13:
                case Symbology.UpcA:
                case Symbology.Ean8:
                    Encoder = new Ean138Encoder(symbology);
                    break;
                default:
                    throw new Message("UnknownSymbology").OutOfRange(nameof(symbology), symbology);
            }
        }

        /// <summary>
        /// Get a list of available barcode symbologies.
        /// </summary>
        /// <returns>Returns barcode symbology text list.</returns>
        public static List<string> GetSymbologies()
        {
            List<string> symbologies = Enum.GetValues(typeof(Symbology))
                .Cast<Symbology>()
                .Select(v => v.ToString())
                .ToList();

            return symbologies;
        }

        /// <summary>
        /// Get a list of available human readable text positions.
        /// </summary>
        /// <returns>Returns human readable text list.</returns>
        public static List<string> GetHumanReadablePositions()
        {
            List<string> humanReadablePositions = Enum.GetValues(typeof(HumanReadablePosition))
                .Cast<HumanReadablePosition>()
                .Select(v => v.ToString())
                .ToList();

            return humanReadablePositions;
        }

        /// <summary>
        /// Provides a byte array version of the barcode image in the declared format for saving to file.
        /// </summary>
        /// <param name="codec">Codec for the image format to be saved: "PNG", "JPEG" or "JPG", in any case.</param>
        /// <returns>Byte array of the barcode image.</returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentException">Unknown format, or a value that the symbology cannot encode.</exception>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public byte[] SaveImage(string codec)
        {
            if (codec == null) throw new ArgumentNullException(nameof(codec));
            return SaveImage(ImageHelpers.FindCodecInfo(codec));
        }

        /// <summary>
        /// The bytes of the image file, with the DPI, in the given format.
        /// </summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public byte[] SaveImage(ImageFormat format)
        {
            using (SKBitmap image = Image)
            {
                return ImageHelpers.Encode(image, format, Encoder.Dpi, Encoder.BarColor, Encoder.BackgroundColor);
            }
        }

        /// <summary>
        /// Saves the image to a file, with the DPI, in the format of <see cref="LinearEncoder.ImageCodec"/>.
        /// </summary>
        public void SaveToFile(string destinationPath) => SaveImageToFile(destinationPath, Encoder.ImageCodec);

        /// <summary>
        /// Saves the image to a file, with the DPI, in the given format.
        /// </summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public void SaveImageToFile(string destinationPath, ImageFormat format) => File.WriteAllBytes(destinationPath, SaveImage(format));
    }
}
