using SkiaSharp;
using System;
using System.IO;

namespace QuietZone
{

    public abstract class LinearEncoder
    {
        protected LinearEncoder(Symbology symbology)
        {
            Symbology = symbology;
            // Initialize with default QuietZone.ImageFormat
            ImageCodec = ImageFormat.Png;
        }

        /// <summary>
        /// Encode the value using the barcode symbology selected.
        /// </summary>
        /// <param name="barcodeValue"></param>
        protected abstract void Encode(string barcodeValue);

        internal void Generate(string barcodeValue)
        {
            string value = BarcodeValidator.Parse(barcodeValue, Symbology);
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("\"" + barcodeValue + "\" has no characters that " + Symbology + " can encode.");

            LinearEncoding.Clear();
            EncodedValue = value;
            Encode(EncodedValue);
        }

        /// <summary>
        /// Calculates the X-dimension and the height to use, from what the caller asked for and the minimum for the DPI and the data.
        /// </summary>
        private void SetSizes()
        {
            int minimumWidth = LinearEncoding.MinimumWidth;

            _xDimension = Math.Max(_requestedXDimension, (int)Math.Ceiling(Dpi * 0.0075));
            int minimumHeight = (int)Math.Ceiling(Math.Max(minimumWidth * _xDimension * 0.15, Dpi * 0.25));
            _barcodeHeight = LimitHeight(Math.Max(_requestedBarcodeHeight, minimumHeight));

            // Get as close as possible to the target width (if set), without going over the maximum width.
            _xDimension = Math.Max(_xDimension, LinearRenderer.GetXDimensionForTargetWidth(TargetWidth, minimumWidth));
            _xDimension = Math.Min(_xDimension, LinearRenderer.GetXDimensionForTargetWidth(LinearRenderer.MaximumPixelWidth, minimumWidth));

            XDimensionChanged = _xDimension != _requestedXDimension;
            BarcodeHeightChanged = _barcodeHeight != _requestedBarcodeHeight;
        }

        /// <summary>
        /// Get the generated barcode as a bitmap image.
        /// </summary>
        /// <param name="barcodeValue"></param>
        /// <returns>Barcode image</returns>
        internal MemoryStream GetImage(string barcodeValue)
        {
            Generate(barcodeValue);
            SetSizes();
            return LinearRenderer.DrawImageMemoryStream(this);
        }


        /// <summary>
        /// Reset the Property Changed flag to false.
        /// </summary>
        internal void ResetPropertyChanged()
        {
            PropertyChanged = false;
        }

        /// <summary>
        /// Internal Barcode Value that can be reached by the renderer.
        /// </summary>
        public string EncodedValue { get; internal set; }

        /// <summary>
        /// Barcode symbology.
        /// </summary>
        public Symbology Symbology { get; set; }

        /// <summary>
        /// Encoder description.
        /// </summary>
        public string Description { get; internal set; }

        internal LinearEncoding LinearEncoding { get; } = new LinearEncoding();

        /// <summary>
        /// ZPL encoded string.
        /// </summary>
        internal string ZplEncode { get; set; }
        
        /// <summary>
        /// Used to detect if any properties have changed.
        /// </summary>
        public bool PropertyChanged { get; internal set; }

        /// <summary>
        /// Symbology specific validator.
        /// </summary>
        internal abstract ILinearValidator BarcodeValidator { get; }

        /// <summary>
        /// GS1-128 text for the human readable line (AIs in parentheses, no separators); null for the other symbologies.
        /// </summary>
        internal virtual string Gs1HumanReadable => null;

        private string _humanReadableValue = "";
        /// <summary>
        /// The human readable value.
        /// </summary>
        public string HumanReadableValue
        {
            get => _humanReadableValue;
            set
            {
                _humanReadableValue = value;
                PropertyChanged = true;
            }
        }

        private bool _humanReadableSymbolAligned;
        /// <summary>
        /// Sets the human readable label to align with associated barcode symbol
        /// </summary>
        public bool HumanReadableSymbolAligned
        {
            get => _humanReadableSymbolAligned;
            set
            {
                _humanReadableSymbolAligned = value;
                PropertyChanged = true;
            }
        }

        /// <summary>
        /// Sets the visibility and position of the human readable value.
        /// Hidden, Above, Below, Embedded
        /// </summary>
        public HumanReadablePosition HumanReadablePosition { get; private set; }

        /// <summary>
        /// Sets the visibility and position of the human readable value.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Value is not a defined position (e.g. an integer cast to it).</exception>
        public void SetHumanReadablePosition(HumanReadablePosition position)
        {
            if (!Enum.IsDefined(typeof(HumanReadablePosition), position))
                throw new ArgumentOutOfRangeException(nameof(position), position, "The position must be Hidden, Above, Below or Embedded.");
            HumanReadablePosition = position;
            PropertyChanged = true;
        }

        /// <summary>
        /// Same, from a name in any case: Hidden, Above (or Top), Below (or Bottom), Embedded.
        /// </summary>
        /// <exception cref="ArgumentException">Unknown name.</exception>
        public void SetHumanReadablePosition(string position)
        {
            if (string.Equals(position, "Top", StringComparison.OrdinalIgnoreCase)) position = "Above";
            if (string.Equals(position, "Bottom", StringComparison.OrdinalIgnoreCase)) position = "Below";
            SetHumanReadablePosition(LinearHelpers.ParseName<HumanReadablePosition>(position));
        }

        /// <summary>
        /// The font to be used for the human readable value, if shown.
        /// Will default to the system default font if not set.
        /// </summary>
        public SKTypeface HumanReadableFont { get; internal set; } = SKTypeface.Default;

        /// <summary>
        /// Font size of the human readable value, in points. The text is drawn smaller when it does not fit the width of the bars.
        /// </summary>
        public float HumanReadableFontSize { get; internal set; } = 12f;

        /// <summary>
        /// Set the font to be used for the human readable label.
        /// </summary>
        /// <param name="fontFamily"></param>
        /// <param name="pointSize">Size in points. The text is drawn smaller when it does not fit the width of the bars.</param>
        public void SetHumanReadableFont(string fontFamily, float pointSize)
        {
            if (pointSize < 1)
                pointSize = 12f;

            try
            {
                HumanReadableFont = SKTypeface.FromFamilyName(fontFamily)?? SKTypeface.Default;
            }
            catch (Exception)
            {
                HumanReadableFont = SKTypeface.Default;
            }

            HumanReadableFontSize = pointSize;
            PropertyChanged = true;
        }

        private const int BarcodeHeightMin = 1;
        private const int BarcodeHeightMax = 2400;

        private static int LimitHeight(int height) => Math.Min(Math.Max(height, BarcodeHeightMin), BarcodeHeightMax);

        private int _requestedBarcodeHeight = 1;
        private int _barcodeHeight = 1;
        /// <summary>
        /// Sets the desired height in pixels for the barcode element of the image.
        /// In EAN and UPC the guard bars are longer than this, by 5 times the X-dimension.
        /// After an image is generated, it returns the height that was used; the next image starts again from the desired one.
        /// </summary>
        public int BarcodeHeight
        {
            get => _barcodeHeight;
            set
            {
                _requestedBarcodeHeight = value;
                _barcodeHeight = LimitHeight(value);
                BarcodeHeightChanged = _barcodeHeight != value;
                PropertyChanged = true;
            }
        }
        
        private int _requestedXDimension = 1;
        private int _xDimension = 1;
        /// <summary>
        /// X-dimension is the width of the narrowest bar element in the barcode.
        /// All other bar and spaces widths in the barcode are a multiple of this value.
        /// After an image is generated, it returns the value that was used; the next image starts again from the one that was set.
        /// </summary>
        public int XDimension
        {
            get => _xDimension;
            set
            {
                _requestedXDimension = value;
                _xDimension = value;
                XDimensionChanged = false;
                PropertyChanged = true;
            }
        }

        private int _wideBarRatio = 3;
        /// <summary>
        /// X-dimension is the width of the narrowest bar element in the barcode.
        /// All other bar and spaces widths in the barcode are a multiple of this value.
        /// </summary>
        public int WideBarRatio
        {
            get => _wideBarRatio;
            set
            {
                _wideBarRatio = value > 2? 3 : 2;
                PropertyChanged = true;
            }
        }

        private const int DpiMin = 1;
        private const int DpiMax = 600;

        private int _dpi = 300;
        /// <summary>
        /// Sets the desired image dpi.
        /// </summary>
        public int Dpi
        {
            get => _dpi;
            set
            {
                _dpi = (value < DpiMin) ? DpiMin : (value > DpiMax) ? DpiMax : value;
                DpiChanged = _dpi != value;
                PropertyChanged = true;
            }
        }

        private int _targetWidth;
        /// <summary>
        /// Target pixel width for the barcode.
        /// If set, the encoder will attempt to get as close to this value without exceeding, when generating the barcode
        /// </summary>
        public int TargetWidth
        {
            get => _targetWidth;
            set
            {
                _targetWidth = value;
                PropertyChanged = true;
            }
        }

        private bool _showEncoding;
        /// <summary>
        /// When true, will include a human readable label of the barcode encoding values
        /// for the corresponding part of the barcode. The position of this label will adjust
        /// top or bottom, dependent on the use of a human readable value and its position. Default is top.
        /// </summary>
        public bool ShowEncoding
        {
            get => _showEncoding;
            set
            {
                _showEncoding = value;
                PropertyChanged = true;
            }
        }

        /// <summary>
        /// The font to be used for the encoding label if shown.
        /// Will default to the system default font, if not set.
        /// </summary>
        public SKTypeface EncodingFontFamily { get; private set; } = SKTypeface.Default;

        /// <summary>
        /// Font size of the encoding label, in points. The text is drawn smaller when it does not fit the width of its symbol.
        /// </summary>
        public float EncodingFontSize { get; private set; } = 10f;

        public void SetEncodingFontFamily(string fontFamily, float fontSize = 10f)
        {
            try
            {
                EncodingFontFamily = SKTypeface.FromFamilyName(fontFamily) ?? SKTypeface.Default;
            }
            catch (Exception)
            {
                EncodingFontFamily = SKTypeface.Default;
            }
            EncodingFontSize = fontSize < 1 ? 10f : fontSize;
            PropertyChanged = true;
        }

        private bool _quietzone;
        /// <summary>
        /// Sets the starting subset to "A" or "B", where an explicit subset is not required.
        /// Will default to "A" if not set.
        /// </summary>
        public bool Quietzone
        {
            get => _quietzone;
            set
            {
                _quietzone = value;
                PropertyChanged = true;
            }
        }

        private SKColor _barColor = SKColors.Black;
        /// <summary>
        /// Colour of the bars and the text. Many scanners use red light and see red, orange and yellow as white: use dark colours, such as black, dark blue or dark green.
        /// </summary>
        public SKColor BarColor
        {
            get => _barColor;
            set
            {
                _barColor = value;
                PropertyChanged = true;
            }
        }

        private SKColor _backgroundColor = SKColors.White;
        /// <summary>
        /// Colour of the background, quiet zones included. SKColors.Transparent gives a transparent PNG; JPEG has no transparency.
        /// </summary>
        public SKColor BackgroundColor
        {
            get => _backgroundColor;
            set
            {
                _backgroundColor = value;
                PropertyChanged = true;
            }
        }

        private Rotation _rotation = Rotation.None;
        /// <summary>
        /// Clockwise rotation of the image.
        /// Only the image is rotated; TargetWidth, BarcodeHeight, BarcodeWidth and Vectors refer to the unrotated barcode.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Value is not a defined Rotation (e.g. an integer cast to it).</exception>
        public Rotation Rotation
        {
            get => _rotation;
            set
            {
                // Casts and VB Option Strict Off still let any integer through; other angles would blur the bars.
                if (!Enum.IsDefined(typeof(Rotation), value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Rotation must be None, Rotate90, Rotate180 or Rotate270.");
                }
                _rotation = value;
                PropertyChanged = true;
            }
        }

        /// <summary>
        /// Gets or sets the image codec format using QuietZone.ImageFormat.
        /// </summary>
        public ImageFormat ImageCodec { get; set; } // Changed type to QuietZone.ImageFormat

        /// <summary>
        /// Gets or sets the image codec format using a string name: "PNG", "JPEG" or "JPG", in any case.
        /// </summary>
        /// <exception cref="ArgumentException">Unknown name.</exception>
        public string CodecName
        {
            get => ImageCodec.ToString();
            set
            {
                ImageCodec = ImageHelpers.FindCodecInfo(value);
                PropertyChanged = true;
            }
        }

        /// <summary>
        /// Width of the generated barcode.
        /// </summary>
        public int BarcodeWidth { get; internal set; }

        /// <summary>
        /// Indicates if the X-dimension was altered to accomodate symbology constraints.
        /// </summary>
        public bool XDimensionChanged { get; internal set; }

        /// <summary>
        /// Indicates if the barcode height was altered to accomodate symbology constraints.
        /// </summary>
        public bool BarcodeHeightChanged { get; internal set; }

        /// <summary>
        /// Indicates if DPI was adjusted to fit system set constraints.
        /// </summary>
        public bool DpiChanged { get; internal set; }

        /// <summary>
        /// Indicates if the human readable font size was changed to prevent text exceeding barcode width.
        /// </summary>
        public bool HumanReadableFontSizeChanged { get; internal set; }

    }
}
