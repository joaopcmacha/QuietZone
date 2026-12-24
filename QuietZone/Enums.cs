namespace QuietZone
{
    /// <summary>Type of linear barcode.</summary>
    public enum Symbology
    {
        /// <summary>Code 128: prefers subset A to B, and uses C for pairs of digits.</summary>
        Code128ABC,
        /// <summary>Code 128: prefers subset B to A, and uses C for pairs of digits. The usual choice.</summary>
        Code128BAC,
        /// <summary>Code 128: prefers subset A to B, and does not use C.</summary>
        Code128AB,
        /// <summary>Code 128: prefers subset B to A, and does not use C.</summary>
        Code128BA,
        /// <summary>GS1-128: Code 128 with GS1 data, which is validated.</summary>
        GS1128,
        /// <summary>Code 39: digits, upper case letters, space and - . $ / + %.</summary>
        Code39,
        /// <summary>Code 39 with all the ASCII characters. The scanner must have full ASCII on.</summary>
        Code39Full,
        /// <summary>Code 39 with check digit.</summary>
        Code39C,
        /// <summary>Code 39 with all the ASCII characters and check digit.</summary>
        Code39FullC,
        /// <summary>Interleaved 2 of 5: an even number of digits.</summary>
        I2of5,
        /// <summary>Interleaved 2 of 5 with check digit.</summary>
        I2of5C,
        /// <summary>EAN-13: 12 digits and the check digit.</summary>
        Ean13,
        /// <summary>UPC-A: 11 digits and the check digit.</summary>
        UpcA,
        /// <summary>EAN-8: 7 digits and the check digit.</summary>
        Ean8
    };

    /// <summary>Position of the label.</summary>
    public enum HumanReadablePosition
    {
        /// <summary>No label.</summary>
        Hidden,
        /// <summary>Above the bars.</summary>
        Above,
        /// <summary>Below the bars.</summary>
        Below,
        /// <summary>Over the bottom of the bars. In EAN and UPC, between the long bars.</summary>
        Embedded
    };

    /// <summary>
    /// Clockwise image rotation; the value is the angle in degrees.
    /// </summary>
    public enum Rotation
    {
        /// <summary>No rotation.</summary>
        None = 0,
        /// <summary>90 degrees clockwise.</summary>
        Rotate90 = 90,
        /// <summary>180 degrees.</summary>
        Rotate180 = 180,
        /// <summary>270 degrees clockwise.</summary>
        Rotate270 = 270
    };

    /// <summary>Character set of Code 128.</summary>
    public enum Code128Subset
    {
        /// <summary>Upper case letters, digits and control characters.</summary>
        A,
        /// <summary>Upper and lower case letters and digits.</summary>
        B,
        /// <summary>Pairs of digits.</summary>
        C,
        /// <summary>No subset.</summary>
        Null
    }

    /// <summary>Type of a <see cref="LinearModule"/>.</summary>
    public enum ModuleType
    {
        /// <summary>Dark.</summary>
        Bar,
        /// <summary>Light.</summary>
        Space
    };

    /// <summary>
    /// Specifies the encoded image format.
    /// </summary>
    public enum ImageFormat
    {
        /// <summary>
        /// Specifies the Joint Photographic Experts Group (JPEG) image format.
        /// </summary>
        Jpeg,
        /// <summary>
        /// Specifies the W3C Portable Network Graphics (PNG) image format.
        /// </summary>
        Png,
    }

}
