using SkiaSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace QuietZone
{
    /// <summary>
    /// GS1 DataBar (ISO/IEC 24724), in one row or stacked. The image has no blank margin, because this barcode does not need one.
    /// There is no ZPL: print the image.
    /// </summary>
    public class DataBarBarcode
    {
        private int _moduleSize = 4;
        private int _dpi = 300;
        private int _segmentsPerRow = 4;
        private Rotation _rotation = Rotation.None;

        /// <summary>Creates a GS1 DataBar with this data. It is checked when the barcode is generated.</summary>
        /// <param name="valueToEncode">See <see cref="ValueToEncode"/>.</param>
        /// <param name="type">The first four types hold only a GTIN, AI (01).</param>
        /// <exception cref="ArgumentOutOfRangeException">Value is not a defined type (e.g. an integer cast to it).</exception>
        public DataBarBarcode(string valueToEncode, DataBarType type)
        {
            if (!Enum.IsDefined(typeof(DataBarType), type)) throw new Message("UnknownDataBarType").OutOfRange(nameof(type), type);
            ValueToEncode = valueToEncode;
            Type = type;
        }

        /// <summary>
        /// A GS1 DataBar that holds the element strings. The associations between AIs are checked when the barcode is generated, so
        /// <see cref="Gs1Rules"/> can still be changed.
        /// </summary>
        /// <exception cref="ArgumentException">A value has a wrong format or content.</exception>
        public static DataBarBarcode FromElementString(Gs1ElementString elements, DataBarType type)
        {
            if (elements == null) throw new ArgumentNullException(nameof(elements));
            return new DataBarBarcode(elements.ToFnc1String(), type);
        }

        /// <summary>
        /// A GS1 element string, with the AIs in parentheses ("(01)09506000134352(10)ABC123") or raw, with GS, (char)29, after each value of
        /// variable length. It is validated when the barcode is generated, with an ArgumentException that lists the errors.
        /// </summary>
        public string ValueToEncode { get; set; }

        /// <summary>The type of GS1 DataBar.</summary>
        public DataBarType Type { get; }

        /// <summary>
        /// The rules applied. Use <see cref="Gs1Validation.Relaxed"/> for internal labels.
        /// The AIs are encoded in the order that GS1 recommends, and in the one that gives a smaller Expanded barcode; add
        /// <see cref="Gs1Validation.IgnoreOrder"/> to keep the order given. The standard asks for AI (01) in the first position.
        /// </summary>
        public Gs1Validation Gs1Rules { get; set; } = Gs1Validation.All;

        /// <summary>
        /// Only for <see cref="DataBarType.ExpandedStacked"/>: how many characters each row can have, an even number from 2 to 20. A lower number gives a
        /// narrower and higher barcode. The width is at most 53 modules with 2, 102 with 4, and 49 more for each other 2; less when the data does not fill a row.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Another number.</exception>
        public int SegmentsPerRow
        {
            get => _segmentsPerRow;
            set
            {
                if (value < 2 || value > 20 || value % 2 != 0) throw new Message("SegmentsPerRow").OutOfRange(nameof(value), value);
                _segmentsPerRow = value;
            }
        }

        /// <summary>
        /// Pixels per module (whole pixels, so edges stay sharp). Minimum 1. An image wider or higher than 12000 pixels is an InvalidOperationException.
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

        /// <summary>
        /// Colour of the bars. Many scanners use red light and see red, orange and yellow as white: use dark colours, such as black, dark blue or dark green.
        /// </summary>
        public SKColor BarColor { get; set; } = SKColors.Black;

        /// <summary>Colour of the background. SKColors.Transparent gives a transparent PNG; JPEG has no transparency.</summary>
        public SKColor BackgroundColor { get; set; } = SKColors.White;

        /// <summary>Clockwise rotation of the image.</summary>
        public Rotation Rotation
        {
            get => _rotation;
            set
            {
                if (!Enum.IsDefined(typeof(Rotation), value)) throw new Message("UnknownRotation").OutOfRange(nameof(value), value);
                _rotation = value;
            }
        }

        /// <summary>Format that <see cref="SaveToFile"/> uses.</summary>
        public ImageFormat ImageCodec { get; set; } = ImageFormat.Png;

        /// <summary>
        /// A new image on every call; the caller disposes it. SKBitmap has no resolution, so use SaveToFile,
        /// SaveImageToFile or SaveImage to get an image that prints at Dpi.
        /// </summary>
        /// <exception cref="ArgumentException">The data is not valid, or this type cannot hold it.</exception>
        /// <exception cref="InvalidOperationException">No value, data too long, or an image too large.</exception>
        public SKBitmap Image => MatrixRenderer.Draw(Encode(), ModuleSize, 0, BarColor, BackgroundColor, Rotation);

        /// <summary>The bytes of the image file, with the DPI, in the given format.</summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public byte[] SaveImage(ImageFormat format)
        {
            using (SKBitmap bitmap = Image)
            {
                return ImageHelpers.Encode(bitmap, format, Dpi, BarColor, BackgroundColor);
            }
        }

        /// <summary>The bytes of the image file, with the DPI, in the format with this name: "PNG", "JPEG" or "JPG", in any case.</summary>
        /// <exception cref="ArgumentException">Unknown name.</exception>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public byte[] SaveImage(string codec)
        {
            if (codec == null) throw new ArgumentNullException(nameof(codec));
            return SaveImage(ImageHelpers.FindCodecInfo(codec));
        }

        /// <summary>Saves the image to a file, with the DPI, in the format of <see cref="ImageCodec"/>.</summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public void SaveToFile(string destinationPath) => SaveImageToFile(destinationPath, ImageCodec);

        /// <summary>Saves the image to a file, with the DPI, in the given format.</summary>
        /// <exception cref="InvalidOperationException">No value, or JPEG with a transparent colour.</exception>
        public void SaveImageToFile(string destinationPath, ImageFormat format) => File.WriteAllBytes(destinationPath, SaveImage(format));

        private bool[,] Encode()
        {
            if (string.IsNullOrEmpty(ValueToEncode)) throw new Message("NoValue").InvalidOperation();
            string data = Gs1ElementString.ToValidData(ValueToEncode, Gs1Rules);

            if (Type == DataBarType.Expanded || Type == DataBarType.ExpandedStacked)
            {
                // Raw data can have a GS that is not needed, which would stop the compression: ToFnc1String removes it.
                data = (Gs1Rules & Gs1Validation.IgnoreOrder) == 0 ? ToCompressedOrder(data) : Gs1ElementString.Parse(data).ToFnc1String();
                return DataBarExpandedEncoder.Encode(data, Type == DataBarType.Expanded ? 0 : SegmentsPerRow);
            }

            IReadOnlyList<KeyValuePair<string, string>> elements = Gs1ElementString.Parse(data).Elements;
            if (elements.Count != 1 || elements[0].Key != "01") throw new Message("DataBarOnlyGtin").Argument();
            return DataBarEncoder.EncodeGtin(elements[0].Value, Type);
        }

        /// <summary>
        /// General Specifications 26.0, 5.5.2.3.3: when the GTIN starts with 9, a price (392n or 393n, up to 3 decimal places) or a weight (310n or 320n)
        /// is compressed, but only right after the GTIN.
        /// </summary>
        internal static string ToCompressedOrder(string data)
        {
            List<KeyValuePair<string, string>> elements = Gs1ElementString.Parse(data).Elements.ToList();
            if (elements[0].Key == "01" && elements[0].Value[0] == '9')
            {
                int position = elements.FindIndex(e => (IsFamily(e.Key, "392") || IsFamily(e.Key, "393")) && e.Key[3] <= '3');
                if (position < 0) position = elements.FindIndex(e => IsFamily(e.Key, "310") || IsFamily(e.Key, "320"));
                if (position > 1)
                {
                    KeyValuePair<string, string> element = elements[position];
                    elements.RemoveAt(position);
                    elements.Insert(1, element);
                }
            }
            // As text, because Add would replace the value of a repeated AI, which the relaxed rules accept.
            return Gs1ElementString.Parse(string.Concat(elements.Select(e => "(" + e.Key + ")" + e.Value.Replace("(", "\\(")))).ToFnc1String();
        }

        private static bool IsFamily(string ai, string family) => ai.StartsWith(family, StringComparison.Ordinal);
    }
}
