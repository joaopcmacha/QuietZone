namespace QuietZone
{
    /// <summary>The kind of barcode of a <see cref="BarcodeReading"/>.</summary>
    public enum BarcodeType
    {
        /// <summary>EAN-13: 13 digits.</summary>
        Ean13,
        /// <summary>EAN-8: 8 digits.</summary>
        Ean8,
        /// <summary>UPC-A: 12 digits, or 13 with a zero at the start.</summary>
        UpcA,
        /// <summary>UPC-E: 8 digits, or the 12 or 13 digits of the UPC-A that it stands for.</summary>
        UpcE,
        /// <summary>ITF-14: a GTIN of 14 digits in an Interleaved 2 of 5.</summary>
        Itf14,
        /// <summary>GS1-128.</summary>
        Gs1128,
        /// <summary>GS1 DataBar.</summary>
        Gs1DataBar,
        /// <summary>GS1 Composite.</summary>
        Gs1Composite,
        /// <summary>GS1 DataMatrix.</summary>
        Gs1DataMatrix,
        /// <summary>GS1 QR Code.</summary>
        Gs1QrCode,
        /// <summary>GS1 DotCode.</summary>
        Gs1DotCode,
        /// <summary>Code 128 without GS1 data.</summary>
        Code128,
        /// <summary>Code 39, also with the characters of Full ASCII.</summary>
        Code39,
        /// <summary>Interleaved 2 of 5 that is not an ITF-14.</summary>
        Interleaved2of5,
        /// <summary>Data Matrix without GS1 AIs. It can have a GS1 Digital Link.</summary>
        DataMatrix,
        /// <summary>QR Code without GS1 AIs. It can have a GS1 Digital Link.</summary>
        QrCode
    }
}
