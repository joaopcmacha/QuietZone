using SkiaSharp;
using System;

namespace QuietZone
{

    /// <summary>
    /// Settings of a linear barcode, and the values used in the last one that was generated. Get it from <see cref="LinearBarcode.Encoder"/>.
    /// </summary>
    public abstract class LinearEncoder
    {
        /// <summary>Sets the symbology, which does not change.</summary>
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
            string value = BarcodeValidator.Parse(barcodeValue ?? "", Symbology);
            if (string.IsNullOrEmpty(value))
                throw new Message("NothingToEncode", barcodeValue, Symbology).Argument();

            LinearEncoding.Clear();
            EncodedValue = value;
            Encode(EncodedValue);
        }

        /// <summary>
        /// Calculates the X-dimension and the height to use, from what the caller asked for and the minimum for the DPI and the data.
        /// </summary>
        /// <exception cref="InvalidOperationException">The image does not fit the target width.</exception>
        internal void SetSizes()
        {
            int minimumWidth = LinearEncoding.MinimumWidth;

            _xDimension = Math.Max(_requestedXDimension, (int)Math.Ceiling(Dpi * 0.0075));

            // The widest image that fits the target width, if there is one.
            if (TargetWidth > 0)
            {
                _xDimension = TargetWidth / minimumWidth;
                while (_xDimension > 0 && minimumWidth * _xDimension + 2 * LinearRenderer.GetQuietzone(this) > TargetWidth) _xDimension--;
                if (_xDimension == 0)
                {
                    _xDimension = 1;
                    throw new Message("TargetWidthTooSmall", TargetWidth, minimumWidth + 2 * LinearRenderer.GetQuietzone(this)).InvalidOperation();
                }
            }
            _xDimension = Math.Min(_xDimension, LinearRenderer.MaximumPixelWidth / minimumWidth);

            BarcodeWidth = minimumWidth * _xDimension;
            _barcodeHeight = LimitHeight(Math.Max(_requestedBarcodeHeight, (int)Math.Ceiling(MinimumHeight())));
            XDimensionChanged = _xDimension != _requestedXDimension;
            BarcodeHeightChanged = _barcodeHeight != _requestedBarcodeHeight;
        }

        /// <summary>Minimum height of <see cref="HeightRule"/>, in pixels, for the current X-dimension. The sources are in <see cref="BarcodeHeightRule"/>.</summary>
        private double MinimumHeight()
        {
            if (HeightRule == BarcodeHeightRule.None && _requestedBarcodeHeight > 0) return 0;
            if (HeightRule == BarcodeHeightRule.Default || HeightRule == BarcodeHeightRule.None) return Math.Max(BarcodeWidth * 0.15, Dpi * 0.25);

            if (LinearRenderer.IsEan(this))
                return (Symbology == Symbology.Ean8 ? 18.23 : 22.85) / 0.33 * Math.Max(_xDimension, 0.264 / 25.4 * Dpi);

            bool itf14 = (Symbology == Symbology.I2of5 || Symbology == Symbology.I2of5C) && EncodedValue.Length == 14;
            if (Symbology != Symbology.GS1128 && !itf14)
                throw new Message("HeightRuleNotApplicable", HeightRule, Symbology).InvalidOperation();

            switch (HeightRule)
            {
                case BarcodeHeightRule.Gs1: return Dpi * 1.25;
                // The standard counts the quiet zones, 10 modules on each side, which can be outside the image.
                case BarcodeHeightRule.Gs1SmallItem: return Math.Max((BarcodeWidth + 20 * _xDimension) * 0.15, Dpi * 0.5);
                default: return Dpi * 0.2;
            }
        }

        /// <summary>
        /// Internal Barcode Value that can be reached by the renderer.
        /// </summary>
        public string EncodedValue { get; internal set; }

        /// <summary>
        /// Barcode symbology.
        /// </summary>
        public Symbology Symbology { get; }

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
        /// Symbology specific validator.
        /// </summary>
        internal abstract ILinearValidator BarcodeValidator { get; }

        /// <summary>
        /// GS1-128 text for the human readable line (AIs in parentheses, no separators); null for the other symbologies.
        /// </summary>
        internal virtual string Gs1HumanReadable => null;

        /// <summary>
        /// Text of the label, when it is not the value of the barcode. The label of EAN and UPC, and the one with
        /// <see cref="HumanReadableSymbolAligned"/>, always shows the characters of the barcode: this text is an InvalidOperationException there.
        /// </summary>
        public string HumanReadableValue { get; set; } = "";

        /// <summary>
        /// Draws each character of the label under its own bars. Always on in EAN and UPC.
        /// </summary>
        public bool HumanReadableSymbolAligned { get; set; }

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
                throw new Message("UnknownPosition").OutOfRange(nameof(position), position);
            HumanReadablePosition = position;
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
        }

        private const int BarcodeHeightMin = 1;
        private const int BarcodeHeightMax = 2400;

        private static int LimitHeight(int height) => Math.Min(Math.Max(height, BarcodeHeightMin), BarcodeHeightMax);

        private int _requestedBarcodeHeight;   // 0: not set
        private int _barcodeHeight = 1;
        /// <summary>
        /// Sets the desired height in pixels for the barcode element of the image, up to 2400. The minimum is the one of <see cref="HeightRule"/>.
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
            }
        }
        
        private BarcodeHeightRule _heightRule = BarcodeHeightRule.Default;
        /// <summary>
        /// The rule for the minimum height of the bars, applied when <see cref="BarcodeHeight"/> is less than it. A GS1 rule in a symbology
        /// that is not of GS1 is an InvalidOperationException when the image is generated.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Value is not a defined rule (e.g. an integer cast to it).</exception>
        public BarcodeHeightRule HeightRule
        {
            get => _heightRule;
            set
            {
                if (!Enum.IsDefined(typeof(BarcodeHeightRule), value))
                    throw new Message("UnknownHeightRule").OutOfRange(nameof(value), value);
                _heightRule = value;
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
            }
        }

        private int _wideBarRatio = 3;
        /// <summary>
        /// Width of the wide bars and spaces of Code 39 and Interleaved 2 of 5, in multiples of the X-dimension: 3 (default) or 2.
        /// A larger value becomes 3 and a smaller one becomes 2. The other symbologies do not use it.
        /// </summary>
        public int WideBarRatio
        {
            get => _wideBarRatio;
            set
            {
                _wideBarRatio = value > 2? 3 : 2;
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
            }
        }

        /// <summary>
        /// Maximum width of the image in pixels, quiet zones included; 0 for none. The X-dimension becomes the largest one that fits,
        /// also when it is less than <see cref="XDimension"/> or than the minimum for the DPI (0.0075 inches): with a small target,
        /// check that the scanner reads the barcode. A target that is too small for the value is an InvalidOperationException.
        /// </summary>
        public int TargetWidth { get; set; }

        /// <summary>
        /// When true, will include a human readable label of the barcode encoding values
        /// for the corresponding part of the barcode. The position of this label will adjust
        /// top or bottom, dependent on the use of a human readable value and its position. Default is top.
        /// </summary>
        public bool ShowEncoding { get; set; }

        /// <summary>
        /// The font to be used for the encoding label if shown.
        /// Will default to the system default font, if not set.
        /// </summary>
        public SKTypeface EncodingFontFamily { get; private set; } = SKTypeface.Default;

        /// <summary>
        /// Font size of the encoding label, in points. The text is drawn smaller when it does not fit the width of its symbol.
        /// </summary>
        public float EncodingFontSize { get; private set; } = 10f;

        /// <summary>
        /// Sets the font of the encoding label.
        /// </summary>
        /// <param name="fontFamily">Name of the font. An unknown one gives the default font of the system.</param>
        /// <param name="fontSize">Size in points. The text is drawn smaller when it does not fit the width of its symbol.</param>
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
        }

        /// <summary>
        /// Adds a blank margin at the left and at the right of the bars, which the scanner needs to find them. Always on in EAN and UPC;
        /// off by default in the others: turn it on, unless the surroundings are blank already.
        /// </summary>
        public bool Quietzone { get; set; }

        /// <summary>
        /// Colour of the bars and the text. Many scanners use red light and see red, orange and yellow as white: use dark colours, such as black, dark blue or dark green.
        /// </summary>
        public SKColor BarColor { get; set; } = SKColors.Black;

        /// <summary>
        /// Colour of the background, quiet zones included. SKColors.Transparent gives a transparent PNG; JPEG has no transparency.
        /// </summary>
        public SKColor BackgroundColor { get; set; } = SKColors.White;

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
                    throw new Message("UnknownRotation").OutOfRange(nameof(value), value);
                }
                _rotation = value;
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
