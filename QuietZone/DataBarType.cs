namespace QuietZone
{
    /// <summary>
    /// The types of GS1 DataBar. The first four hold only a GTIN; the Expanded ones hold any AIs. The sizes are in modules, width x height.
    /// </summary>
    public enum DataBarType
    {
        /// <summary>GTIN in one row, 96 x 33. Every scanner of a point of sale can read it, in any direction.</summary>
        Omnidirectional,
        /// <summary>GTIN in one low row, 96 x 13, for small items that are not scanned at a point of sale.</summary>
        Truncated,
        /// <summary>GTIN in two low rows, 50 x 13: the smallest, for small items that are not scanned at a point of sale.</summary>
        Stacked,
        /// <summary>GTIN in two rows, 50 x 69. It can be read in any direction, as <see cref="Omnidirectional"/>, and is narrower.</summary>
        StackedOmnidirectional,
        /// <summary>Any AIs in one row, 34 modules high and 102 to 543 wide. At most 74 digits, with a GTIN, or 41 characters with letters, AIs included.</summary>
        Expanded,
        /// <summary>The same data as <see cref="Expanded"/> in several rows, one above the other. See <see cref="DataBarBarcode.SegmentsPerRow"/>.</summary>
        ExpandedStacked
    }
}
