using System;
using System.Collections.Generic;

namespace QuietZone
{
    /// <summary>
    /// Interleaved 2 of 5 barcode encoder.
    /// </summary>
    internal class Interleaved2Of5Encoder : LinearEncoder
    {
        private readonly bool _useCheckDigit;

        public Interleaved2Of5Encoder(Symbology symbology) : base(symbology)
        {
            switch (Symbology)
            {
                case Symbology.I2of5:
                    // Interleaved 2 of 5
                    _useCheckDigit = false;
                    Description = "Interleaved 2 of 5";
                    break;

                case Symbology.I2of5C:
                    // Interleaved 2 of 5 with check digit
                    _useCheckDigit = true;
                    Description = "Interleaved 2 of 5 With Check Digit";
                    break;

                default:
                    // Interleaved 2 of 5 with check digit
                    _useCheckDigit = true;
                    Description = "Interleaved 2 of 5 With Check Digit";
                    break;
            }
        }

        internal override ILinearValidator BarcodeValidator { get; } = new Interleaved2Of5Validator();

        protected override void Encode(string barcodeValue)
        {
            Dictionary<string, LinearPattern> patterns = Patterns[WideBarRatio - 2];

            // Add check digit to barcode value.
            if (_useCheckDigit)
            {
                int checkDigit = LinearHelpers.GetUpcCheckDigit(barcodeValue);
                barcodeValue += checkDigit;
                EncodedValue = barcodeValue;
            }
            EncodedValue = barcodeValue;
            ZplEncode = EncodedValue;

            for (int encodePosition = 0; encodePosition <= barcodeValue.Length - 1; encodePosition += 2)
            {
                // Check if first or last character in barcode and insert start/stop symbol
                if (encodePosition == 0)
                {
                    LinearEncoding.Add("*", 1, patterns["START"]);
                }

                string digitPair = barcodeValue.Substring(encodePosition, 2);
                LinearEncoding.Add(digitPair, 0, patterns[digitPair]);


                if (encodePosition == barcodeValue.Length - 2)
                {
                    LinearEncoding.Add("*", 1, patterns["STOP"]);
                }
            }
        }

        // One set for each WideBarRatio: 2 and 3.
        private static readonly Dictionary<string, LinearPattern>[] Patterns = { CreatePatterns(2), CreatePatterns(3) };

        private static Dictionary<string, LinearPattern> CreatePatterns(int wideBarRatio)
        {
            return new Dictionary<string, LinearPattern>
            {
                {"00", new LinearPattern("NNNNWWWWNN", ModuleType.Bar, wideBarRatio)},
                {"01", new LinearPattern("NWNNWNWNNW", ModuleType.Bar, wideBarRatio)},
                {"02", new LinearPattern("NNNWWNWNNW", ModuleType.Bar, wideBarRatio)},
                {"03", new LinearPattern("NWNWWNWNNN", ModuleType.Bar, wideBarRatio)},
                {"04", new LinearPattern("NNNNWWWNNW", ModuleType.Bar, wideBarRatio)},
                {"05", new LinearPattern("NWNNWWWNNN", ModuleType.Bar, wideBarRatio)},
                {"06", new LinearPattern("NNNWWWWNNN", ModuleType.Bar, wideBarRatio)},
                {"07", new LinearPattern("NNNNWNWWNW", ModuleType.Bar, wideBarRatio)},
                {"08", new LinearPattern("NWNNWNWWNN", ModuleType.Bar, wideBarRatio)},
                {"09", new LinearPattern("NNNWWNWWNN", ModuleType.Bar, wideBarRatio)},
                {"10", new LinearPattern("WNNNNWNWWN", ModuleType.Bar, wideBarRatio)},
                {"11", new LinearPattern("WWNNNNNNWW", ModuleType.Bar, wideBarRatio)},
                {"12", new LinearPattern("WNNWNNNNWW", ModuleType.Bar, wideBarRatio)},
                {"13", new LinearPattern("WWNWNNNNWN", ModuleType.Bar, wideBarRatio)},
                {"14", new LinearPattern("WNNNNWNNWW", ModuleType.Bar, wideBarRatio)},
                {"15", new LinearPattern("WWNNNWNNWN", ModuleType.Bar, wideBarRatio)},
                {"16", new LinearPattern("WNNWNWNNWN", ModuleType.Bar, wideBarRatio)},
                {"17", new LinearPattern("WNNNNNNWWW", ModuleType.Bar, wideBarRatio)},
                {"18", new LinearPattern("WWNNNNNWWN", ModuleType.Bar, wideBarRatio)},
                {"19", new LinearPattern("WNNWNNNWWN", ModuleType.Bar, wideBarRatio)},
                {"20", new LinearPattern("NNWNNWNWWN", ModuleType.Bar, wideBarRatio)},
                {"21", new LinearPattern("NWWNNNNNWW", ModuleType.Bar, wideBarRatio)},
                {"22", new LinearPattern("NNWWNNNNWW", ModuleType.Bar, wideBarRatio)},
                {"23", new LinearPattern("NWWWNNNNWN", ModuleType.Bar, wideBarRatio)},
                {"24", new LinearPattern("NNWNNWNNWW", ModuleType.Bar, wideBarRatio)},
                {"25", new LinearPattern("NWWNNWNNWN", ModuleType.Bar, wideBarRatio)},
                {"26", new LinearPattern("NNWWNWNNWN", ModuleType.Bar, wideBarRatio)},
                {"27", new LinearPattern("NNWNNNNWWW", ModuleType.Bar, wideBarRatio)},
                {"28", new LinearPattern("NWWNNNNWWN", ModuleType.Bar, wideBarRatio)},
                {"29", new LinearPattern("NNWWNNNWWN", ModuleType.Bar, wideBarRatio)},
                {"30", new LinearPattern("WNWNNWNWNN", ModuleType.Bar, wideBarRatio)},
                {"31", new LinearPattern("WWWNNNNNNW", ModuleType.Bar, wideBarRatio)},
                {"32", new LinearPattern("WNWWNNNNNW", ModuleType.Bar, wideBarRatio)},
                {"33", new LinearPattern("WWWWNNNNNN", ModuleType.Bar, wideBarRatio)},
                {"34", new LinearPattern("WNWNNWNNNW", ModuleType.Bar, wideBarRatio)},
                {"35", new LinearPattern("WWWNNWNNNN", ModuleType.Bar, wideBarRatio)},
                {"36", new LinearPattern("WNWWNWNNNN", ModuleType.Bar, wideBarRatio)},
                {"37", new LinearPattern("WNWNNNNWNW", ModuleType.Bar, wideBarRatio)},
                {"38", new LinearPattern("WWWNNNNWNN", ModuleType.Bar, wideBarRatio)},
                {"39", new LinearPattern("WNWWNNNWNN", ModuleType.Bar, wideBarRatio)},
                {"40", new LinearPattern("NNNNWWNWWN", ModuleType.Bar, wideBarRatio)},
                {"41", new LinearPattern("NWNNWNNNWW", ModuleType.Bar, wideBarRatio)},
                {"42", new LinearPattern("NNNWWNNNWW", ModuleType.Bar, wideBarRatio)},
                {"43", new LinearPattern("NWNWWNNNWN", ModuleType.Bar, wideBarRatio)},
                {"44", new LinearPattern("NNNNWWNNWW", ModuleType.Bar, wideBarRatio)},
                {"45", new LinearPattern("NWNNWWNNWN", ModuleType.Bar, wideBarRatio)},
                {"46", new LinearPattern("NNNWWWNNWN", ModuleType.Bar, wideBarRatio)},
                {"47", new LinearPattern("NNNNWNNWWW", ModuleType.Bar, wideBarRatio)},
                {"48", new LinearPattern("NWNNWNNWWN", ModuleType.Bar, wideBarRatio)},
                {"49", new LinearPattern("NNNWWNNWWN", ModuleType.Bar, wideBarRatio)},
                {"50", new LinearPattern("WNNNWWNWNN", ModuleType.Bar, wideBarRatio)},
                {"51", new LinearPattern("WWNNWNNNNW", ModuleType.Bar, wideBarRatio)},
                {"52", new LinearPattern("WNNWWNNNNW", ModuleType.Bar, wideBarRatio)},
                {"53", new LinearPattern("WWNWWNNNNN", ModuleType.Bar, wideBarRatio)},
                {"54", new LinearPattern("WNNNWWNNNW", ModuleType.Bar, wideBarRatio)},
                {"55", new LinearPattern("WWNNWWNNNN", ModuleType.Bar, wideBarRatio)},
                {"56", new LinearPattern("WNNWWWNNNN", ModuleType.Bar, wideBarRatio)},
                {"57", new LinearPattern("WNNNWNNWNW", ModuleType.Bar, wideBarRatio)},
                {"58", new LinearPattern("WWNNWNNWNN", ModuleType.Bar, wideBarRatio)},
                {"59", new LinearPattern("WNNWWNNWNN", ModuleType.Bar, wideBarRatio)},
                {"60", new LinearPattern("NNWNWWNWNN", ModuleType.Bar, wideBarRatio)},
                {"61", new LinearPattern("NWWNWNNNNW", ModuleType.Bar, wideBarRatio)},
                {"62", new LinearPattern("NNWWWNNNNW", ModuleType.Bar, wideBarRatio)},
                {"63", new LinearPattern("NWWWWNNNNN", ModuleType.Bar, wideBarRatio)},
                {"64", new LinearPattern("NNWNWWNNNW", ModuleType.Bar, wideBarRatio)},
                {"65", new LinearPattern("NWWNWWNNNN", ModuleType.Bar, wideBarRatio)},
                {"66", new LinearPattern("NNWWWWNNNN", ModuleType.Bar, wideBarRatio)},
                {"67", new LinearPattern("NNWNWNNWNW", ModuleType.Bar, wideBarRatio)},
                {"68", new LinearPattern("NWWNWNNWNN", ModuleType.Bar, wideBarRatio)},
                {"69", new LinearPattern("NNWWWNNWNN", ModuleType.Bar, wideBarRatio)},
                {"70", new LinearPattern("NNNNNWWWWN", ModuleType.Bar, wideBarRatio)},
                {"71", new LinearPattern("NWNNNNWNWW", ModuleType.Bar, wideBarRatio)},
                {"72", new LinearPattern("NNNWNNWNWW", ModuleType.Bar, wideBarRatio)},
                {"73", new LinearPattern("NWNWNNWNWN", ModuleType.Bar, wideBarRatio)},
                {"74", new LinearPattern("NNNNNWWNWW", ModuleType.Bar, wideBarRatio)},
                {"75", new LinearPattern("NWNNNWWNWN", ModuleType.Bar, wideBarRatio)},
                {"76", new LinearPattern("NNNWNWWNWN", ModuleType.Bar, wideBarRatio)},
                {"77", new LinearPattern("NNNNNNWWWW", ModuleType.Bar, wideBarRatio)},
                {"78", new LinearPattern("NWNNNNWWWN", ModuleType.Bar, wideBarRatio)},
                {"79", new LinearPattern("NNNWNNWWWN", ModuleType.Bar, wideBarRatio)},
                {"80", new LinearPattern("WNNNNWWWNN", ModuleType.Bar, wideBarRatio)},
                {"81", new LinearPattern("WWNNNNWNNW", ModuleType.Bar, wideBarRatio)},
                {"82", new LinearPattern("WNNWNNWNNW", ModuleType.Bar, wideBarRatio)},
                {"83", new LinearPattern("WWNWNNWNNN", ModuleType.Bar, wideBarRatio)},
                {"84", new LinearPattern("WNNNNWWNNW", ModuleType.Bar, wideBarRatio)},
                {"85", new LinearPattern("WWNNNWWNNN", ModuleType.Bar, wideBarRatio)},
                {"86", new LinearPattern("WNNWNWWNNN", ModuleType.Bar, wideBarRatio)},
                {"87", new LinearPattern("WNNNNNWWNW", ModuleType.Bar, wideBarRatio)},
                {"88", new LinearPattern("WWNNNNWWNN", ModuleType.Bar, wideBarRatio)},
                {"89", new LinearPattern("WNNWNNWWNN", ModuleType.Bar, wideBarRatio)},
                {"90", new LinearPattern("NNWNNWWWNN", ModuleType.Bar, wideBarRatio)},
                {"91", new LinearPattern("NWWNNNWNNW", ModuleType.Bar, wideBarRatio)},
                {"92", new LinearPattern("NNWWNNWNNW", ModuleType.Bar, wideBarRatio)},
                {"93", new LinearPattern("NWWWNNWNNN", ModuleType.Bar, wideBarRatio)},
                {"94", new LinearPattern("NNWNNWWNNW", ModuleType.Bar, wideBarRatio)},
                {"95", new LinearPattern("NWWNNWWNNN", ModuleType.Bar, wideBarRatio)},
                {"96", new LinearPattern("NNWWNWWNNN", ModuleType.Bar, wideBarRatio)},
                {"97", new LinearPattern("NNWNNNWWNW", ModuleType.Bar, wideBarRatio)},
                {"98", new LinearPattern("NWWNNNWWNN", ModuleType.Bar, wideBarRatio)},
                {"99", new LinearPattern("NNWWNNWWNN", ModuleType.Bar, wideBarRatio)},
                {"START", new LinearPattern("NNNN", ModuleType.Bar, wideBarRatio)},
                {"STOP", new LinearPattern("WNN", ModuleType.Bar, wideBarRatio)}
            };
        }
    }
}
