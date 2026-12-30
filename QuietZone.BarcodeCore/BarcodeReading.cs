using System;
using System.Collections.Generic;
using System.Linq;

namespace QuietZone
{
    /// <summary>
    /// A barcode that was read, from the text that the scanner sends. The type comes from the AIM identifier at the start of the text
    /// (such as "]C1") or from the program. Without both, it is deduced from the data (<see cref="IsDeduced"/>). When the barcode has GS1 data, <see cref="Has(string)"/>, <see cref="GetValue(string)"/> and the
    /// other methods give the values of its AIs.
    /// </summary>
    public sealed class BarcodeReading
    {
        private const string Code39Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";

        // The types that agree with each identifier; the first is the result when the program gives none (but see "]E0" in Parse). No types: rejected on purpose.
        // General Specifications, Table 5-2 and 7.2.7. The ones that GS1 does not use come from Docs/12-References/AIM-Identifiers.md.
        private static readonly Dictionary<string, BarcodeType[]> Identifiers = new Dictionary<string, BarcodeType[]>(StringComparer.Ordinal)
        {
            { "]E0", new[] { BarcodeType.Ean13, BarcodeType.UpcA, BarcodeType.UpcE } },
            { "]E1", new BarcodeType[0] }, { "]E2", new BarcodeType[0] }, { "]E3", new BarcodeType[0] },
            { "]E4", new[] { BarcodeType.Ean8 } },
            { "]I0", new[] { BarcodeType.Itf14, BarcodeType.Interleaved2of5 } },
            { "]I1", new[] { BarcodeType.Itf14, BarcodeType.Interleaved2of5 } },
            { "]I3", new[] { BarcodeType.Interleaved2of5 } },
            { "]C0", new[] { BarcodeType.Code128 } }, { "]C2", new[] { BarcodeType.Code128 } }, { "]C4", new[] { BarcodeType.Code128 } },
            { "]C1", new[] { BarcodeType.Gs1128, BarcodeType.Gs1DataBar, BarcodeType.Gs1Composite } },
            { "]e0", new[] { BarcodeType.Gs1DataBar, BarcodeType.Gs1Composite } },
            { "]e1", new BarcodeType[0] }, { "]e2", new BarcodeType[0] },
            { "]A0", new[] { BarcodeType.Code39 } }, { "]A1", new[] { BarcodeType.Code39 } }, { "]A2", new[] { BarcodeType.Code39 } },
            { "]A3", new[] { BarcodeType.Code39 } }, { "]A4", new[] { BarcodeType.Code39 } }, { "]A5", new[] { BarcodeType.Code39 } },
            { "]A7", new[] { BarcodeType.Code39 } },
            { "]d0", new[] { BarcodeType.DataMatrix } }, { "]d1", new[] { BarcodeType.DataMatrix } }, { "]d3", new[] { BarcodeType.DataMatrix } },
            { "]d4", new[] { BarcodeType.DataMatrix } }, { "]d6", new[] { BarcodeType.DataMatrix } },
            { "]d2", new[] { BarcodeType.Gs1DataMatrix } },
            { "]d5", new BarcodeType[0] },
            { "]Q0", new[] { BarcodeType.QrCode } }, { "]Q1", new[] { BarcodeType.QrCode } }, { "]Q2", new[] { BarcodeType.QrCode } },
            { "]Q5", new[] { BarcodeType.QrCode } }, { "]Q6", new[] { BarcodeType.QrCode } },
            { "]Q3", new[] { BarcodeType.Gs1QrCode } },
            { "]Q4", new BarcodeType[0] },
            { "]J1", new[] { BarcodeType.Gs1DotCode } }
        };

        // Rules of the GS1 dictionary that text without GS1 data rarely passes.
        private static readonly string[] StrongLinters = { "csum", "csumalpha", "yymmd0", "yymmdd", "yyyymmdd" };

        private readonly Gs1ElementString _elements;
        private readonly Func<Message> _noElements;   // why there are no AIs, or null. Called when the error happens, to have its language.

        private BarcodeReading(BarcodeType type, string text, string identifier, bool isDeduced)
        {
            Type = type;
            IsDeduced = isDeduced;
            Text = text;
            if (text.Length == 0) throw new Message("ReadingEmpty").Argument(nameof(text));
            _elements = Check(identifier, out _noElements);
        }

        /// <summary>The kind of barcode.</summary>
        public BarcodeType Type { get; }

        /// <summary>
        /// Whether the type was deduced from the data, because neither the text nor the program said it. It is the most likely type, not a
        /// certain one: GS1-128, GS1 DataMatrix and GS1 QR Code give the same text, and an order number can look like an EAN-13.
        /// </summary>
        public bool IsDeduced { get; }

        /// <summary>The data as the scanner sent it, without the identifier at the start and the end of line. It is not converted.</summary>
        public string Text { get; }

        /// <summary>Reads the text of a scanner. CR, LF and Tab at the end are ignored.</summary>
        /// <param name="text">The text, with or without the AIM identifier at the start.</param>
        /// <param name="type">
        /// The kind of barcode. Without it and without an identifier, it is deduced. With an identifier, it must agree with it: "]E0" is an
        /// EAN-13, a UPC-A or a UPC-E, and the result without a type is <see cref="BarcodeType.Ean13"/>, <see cref="BarcodeType.UpcA"/> when the
        /// data has 12 digits, or <see cref="BarcodeType.UpcE"/> when it has 8.
        /// </param>
        /// <exception cref="ArgumentException">The kind of barcode could not be identified, or the data is not valid for it.</exception>
        public static BarcodeReading Parse(string text, BarcodeType? type = null)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            string data = text.TrimEnd('\r', '\n', '\t');
            string identifier = IsIdentifier(data) ? data.Substring(0, 3) : null;
            if (identifier != null)
            {
                data = data.Substring(3);
                if (Identifiers.TryGetValue(identifier, out BarcodeType[] types))
                {
                    if (types.Length == 0) throw new Message("IdentifierNotSupported", identifier).Argument(nameof(text));
                    if (type != null && !types.Contains(type.Value))
                        throw new Message("IdentifierOfOtherType", identifier, type, types.Select(t => t.ToString()).Aggregate((list, item) => new Message("ListOr", list, item).ToString())).Argument(nameof(type));
                    // Some scanners send a UPC-A without the zero at the start, or the 8 digits of a UPC-E.
                    type = type ?? (identifier == "]E0" && data.Length == 12 ? BarcodeType.UpcA : identifier == "]E0" && data.Length == 8 ? BarcodeType.UpcE : types[0]);
                }
                else if (type == null) throw new Message("IdentifierUnknown", identifier).Argument(nameof(text));
            }
            bool isDeduced = type == null;
            type = type ?? Deduce(data);
            if (type == null) throw new Message("SymbologyNotIdentified").Argument(nameof(text));
            return new BarcodeReading(type.Value, data, identifier, isDeduced);
        }

        /// <summary>Like <see cref="Parse"/> without the exception; <paramref name="error"/> says what is wrong.</summary>
        public static bool TryParse(string text, out BarcodeReading reading, out string error, BarcodeType? type = null)
        {
            try
            {
                reading = Parse(text, type);
                error = null;
                return true;
            }
            catch (ArgumentException ex)
            {
                reading = null;
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Whether the AI is in the barcode. Always false in a barcode without AIs, such as an EAN-13. See <see cref="Gs1ElementString.Has(string)"/>.</summary>
        public bool Has(string ai) => _elements.Has(ai);

        /// <summary>Whether the AI is in the barcode. Always false in a barcode without AIs, such as an EAN-13. See <see cref="Gs1ElementString.Has(string)"/>.</summary>
        public bool Has(Gs1Ai ai) => _elements.Has(ai);

        /// <summary>The value of the AI as text, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetValue(string)"/>.</summary>
        public string GetValue(string ai) => _elements.GetValue(ai);

        /// <summary>The value of the AI as text, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetValue(string)"/>.</summary>
        public string GetValue(Gs1Ai ai) => _elements.GetValue(ai);

        /// <summary>The number of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetDecimal(string)"/>.</summary>
        public decimal? GetDecimal(string ai) => _elements.GetDecimal(ai);

        /// <summary>The number of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetDecimal(string)"/>.</summary>
        public decimal? GetDecimal(Gs1Ai ai) => _elements.GetDecimal(ai);

        /// <summary>The amount and the currency of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetAmount(string)"/>.</summary>
        public Gs1Amount? GetAmount(string ai) => _elements.GetAmount(ai);

        /// <summary>The amount and the currency of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetAmount(string)"/>.</summary>
        public Gs1Amount? GetAmount(Gs1Ai ai) => _elements.GetAmount(ai);

        /// <summary>The count of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetInt32(string)"/>.</summary>
        public int? GetInt32(string ai) => _elements.GetInt32(ai);

        /// <summary>The count of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetInt32(string)"/>.</summary>
        public int? GetInt32(Gs1Ai ai) => _elements.GetInt32(ai);

        /// <summary>The date of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetDate(string)"/>.</summary>
        public DateTime? GetDate(string ai) => _elements.GetDate(ai);

        /// <summary>The date of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetDate(string)"/>.</summary>
        public DateTime? GetDate(Gs1Ai ai) => _elements.GetDate(ai);

        /// <summary>The date and time of the AI, or null when the AI is not in the barcode or has no time. See <see cref="Gs1ElementString.GetDateTime(string)"/>.</summary>
        public DateTime? GetDateTime(string ai) => _elements.GetDateTime(ai);

        /// <summary>The date and time of the AI, or null when the AI is not in the barcode or has no time. See <see cref="Gs1ElementString.GetDateTime(string)"/>.</summary>
        public DateTime? GetDateTime(Gs1Ai ai) => _elements.GetDateTime(ai);

        /// <summary>The date or range of dates of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetDateRange(string)"/>.</summary>
        public Gs1DateRange? GetDateRange(string ai) => _elements.GetDateRange(ai);

        /// <summary>The date or range of dates of the AI, or null when the AI is not in the barcode. See <see cref="Gs1ElementString.GetDateRange(string)"/>.</summary>
        public Gs1DateRange? GetDateRange(Gs1Ai ai) => _elements.GetDateRange(ai);

        /// <summary>
        /// The GS1 data, to change it or to write it again: the AIs of a GS1 barcode, those of a GS1 Digital Link, or AI 01 for an EAN, a UPC
        /// or an ITF-14. The rules between AIs are not checked, because the AIs of one item can be in different barcodes.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// The data has no GS1 equivalent: another text, or a number that is not a GTIN (internal use, refunds and coupons).
        /// </exception>
        public Gs1ElementString ToGs1ElementString()
        {
            if (_noElements != null) throw _noElements().Argument();
            if (Type <= BarcodeType.Itf14) return new Gs1ElementString().Add("01", ToGtin());
            var copy = new Gs1ElementString();
            foreach (KeyValuePair<string, string> element in _elements.Elements) copy.Append(element.Key, element.Value);
            return copy;
        }

        /// <summary>The most likely type of data that nothing identifies, or null. The first rule that fits gives the type.</summary>
        private static BarcodeType? Deduce(string data)
        {
            if (IsWebAddress(data)) return BarcodeType.QrCode;
            if (data.Length == 13 && HasCheckDigit(data)) return BarcodeType.Ean13;
            if (data.Length == 12 && HasCheckDigit(data)) return BarcodeType.UpcA;
            if (data.Length == 14 && HasCheckDigit(data)) return BarcodeType.Itf14;
            if (data.Length == 8 && HasCheckDigit(data)) return BarcodeType.Ean8;
            if (data.Length == 8 && data[0] == '0' && HasCheckDigit(ExpandUpcE(data))) return BarcodeType.UpcE;

            // AIs such as 10, 21 and 91 accept almost any text, so valid AIs alone prove nothing.
            bool isGs1 = !data.StartsWith("(", StringComparison.Ordinal)
                && Gs1ElementString.TryParse(data, out Gs1ElementString elements, out _)
                && elements.Validate(Gs1Validation.Relaxed).IsValid
                && (data.IndexOf(Gs1ElementString.Gs) >= 0
                    || elements.Elements.Any(e => Gs1SyntaxDictionary.Find(e.Key).Components.Any(c => c.Linters.Any(StrongLinters.Contains))));
            return isGs1 ? BarcodeType.Gs1128 : (BarcodeType?)null;
        }

        private static bool HasCheckDigit(string data) => Gs1Linters.Find("csum")(data) == null;

        // A letter and a modifier in hexadecimal, so that data that only starts with "]" is not cut.
        private static bool IsIdentifier(string data) =>
            data.Length >= 3 && data[0] == ']' && (data[1] >= 'A' && data[1] <= 'Z' || data[1] >= 'a' && data[1] <= 'z')
            && (data[2] >= '0' && data[2] <= '9' || data[2] >= 'A' && data[2] <= 'F');

        /// <summary>Checks the data with the rules of the type, and gives its AIs. An EAN, UPC or ITF-14 has none.</summary>
        private Gs1ElementString Check(string identifier, out Func<Message> noElements)
        {
            noElements = null;
            switch (Type)
            {
                case BarcodeType.Ean13: RequireDigits(Text.Length == 13, new Message("DataDigits", 13)); break;
                case BarcodeType.Ean8: RequireDigits(Text.Length == 8, new Message("DataDigits", 8)); break;
                case BarcodeType.UpcA: RequireDigits(Text.Length == 12 || Text.Length == 13 && Text[0] == '0', new Message("UpcADigits")); break;
                case BarcodeType.UpcE:
                    RequireDigits(Text[0] == '0' && (Text.Length == 8 || Text.Length == 12 || Text.Length == 13 && Text[1] == '0'), new Message("UpcEDigits"));
                    break;
                case BarcodeType.Itf14: RequireDigits(Text.Length == 14, new Message("Itf14Digits", BarcodeType.Interleaved2of5)); break;

                case BarcodeType.Gs1128:
                case BarcodeType.Gs1DataBar:
                case BarcodeType.Gs1Composite:
                case BarcodeType.Gs1DataMatrix:
                case BarcodeType.Gs1QrCode:
                case BarcodeType.Gs1DotCode:
                    if (Text[0] == '(') Fail(new Message("ParenthesesInBarcode"));
                    Gs1ElementString elements = Gs1ElementString.Parse(Text);
                    elements.Validate(Gs1Validation.Relaxed).ThrowIfInvalid();
                    return elements;

                case BarcodeType.DataMatrix:
                case BarcodeType.QrCode:
                    if (TryParseLink(out Gs1DigitalLink link, out _)) return link.ToGs1ElementString();
                    noElements = () =>
                    {
                        if (!IsWebAddress(Text)) return new Message("NotMarkedAsGs1");
                        TryParseLink(out _, out string error);
                        return new Message("DataWithoutGs1Equivalent", error);
                    };
                    break;

                case BarcodeType.Code128:
                    if (Text.Any(c => c > 255)) Fail(new Message("CharacterNotInSymbology"));
                    noElements = () => new Message("NoGs1Equivalent", Type);
                    break;
                case BarcodeType.Code39:
                    // ]A0 to ]A3: without Full ASCII, which has the other ASCII characters.
                    bool isFullAscii = identifier == null || !Identifiers.ContainsKey(identifier) || identifier[2] >= '4';
                    if (Text.Any(c => isFullAscii ? c > 127 : Code39Characters.IndexOf(c) < 0)) Fail(new Message("CharacterNotInSymbology"));
                    noElements = () => new Message("NoGs1Equivalent", Type);
                    break;
                case BarcodeType.Interleaved2of5:
                    if (!Text.All(c => c >= '0' && c <= '9')) Fail(new Message("OnlyDigits"));
                    // Without these identifiers, the scanner can have removed the check digit.
                    if ((identifier == "]I0" || identifier == "]I1") && Text.Length % 2 != 0) Fail(new Message("EvenDigits"));
                    noElements = () => new Message("NoGs1Equivalent", Type);
                    break;
                default: throw new Message("UnknownType", (int)Type).OutOfRange("type");
            }
            if (Type <= BarcodeType.Itf14 && !IsGtin()) noElements = () => new Message("NotAGtin", Text);
            return new Gs1ElementString();
        }

        private static bool IsWebAddress(string data) =>
            data.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || data.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        private bool TryParseLink(out Gs1DigitalLink link, out string error) =>
            Gs1DigitalLink.TryParse(Text, out link, out error, Gs1Validation.All & ~Gs1Validation.Associations);

        private void RequireDigits(bool hasLength, Message expected)
        {
            if (!hasLength || !Text.All(c => c >= '0' && c <= '9')) Fail(expected);
            Message reason = Gs1Linters.Find("csum")(ToGtin());
            if (reason != null) Fail(reason);
        }

        private void Fail(Message reason) => throw new Message("InvalidBarcode", Type, reason).Argument();

        private string ToGtin() => (Type == BarcodeType.UpcE && Text.Length == 8 ? ExpandUpcE(Text) : Text).PadLeft(14, '0');

        /// <summary>The 12 digits that a UPC-E stands for: General Specifications, Table 5-7.</summary>
        private static string ExpandUpcE(string text)
        {
            char last = text[6];
            string number = last <= '2' ? text.Substring(0, 3) + last + "0000" + text.Substring(3, 3)
                : last == '3' ? text.Substring(0, 4) + "00000" + text.Substring(4, 2)
                : last == '4' ? text.Substring(0, 5) + "00000" + text[5]
                : text.Substring(0, 6) + "0000" + last;
            return number + text[7];
        }

        /// <summary>
        /// Whether the number is a GTIN, and not one for internal use, refunds or coupons: General Specifications, Tables 1-4 and 1-5, and
        /// 2.1.11.3 for the UPC-E.
        /// </summary>
        private bool IsGtin()
        {
            string number = ToGtin().Substring(1);   // without the packaging level of a GTIN-14
            // A GTIN-8 has its own prefixes, also when the scanner sends it with zeros at the start.
            if (number.StartsWith("00000", StringComparison.Ordinal)) return number[5] != '0' && number[5] != '2';
            if (Type == BarcodeType.UpcE && number[1] == '0' && number[2] == '0' && number[3] >= '1' && number[3] <= '7') return false;
            return !new[] { "02", "04", "2", "980", "981", "982", "983", "99" }.Any(prefix => number.StartsWith(prefix, StringComparison.Ordinal));
        }
    }
}
