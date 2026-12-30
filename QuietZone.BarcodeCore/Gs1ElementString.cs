using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace QuietZone
{
    /// <summary>
    /// The GS1 element strings of one item: a list of Application Identifiers (AI) and values, for example
    /// "(01)09506000134352(10)ABC123(17)261231". Build it with <see cref="Add"/> or read it with <see cref="Parse"/>, check it
    /// with <see cref="Validate"/>, ask for a value with <see cref="GetValue(string)"/>, and encode it with <c>QrCodeBarcode.FromElementString</c> (project QuietZone).
    /// </summary>
    public sealed class Gs1ElementString
    {
        /// <summary>Separates a value of variable length from the next AI in raw data (it stands for FNC1).</summary>
        public const char Gs = (char)29;

        private readonly List<KeyValuePair<string, string>> _elements = new List<KeyValuePair<string, string>>();

        /// <summary>The AIs and their values, in the order of the data.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Elements => _elements.AsReadOnly();

        /// <summary>
        /// Adds an AI and its value at the end. When the AI is already there, the new value replaces the one before, in the same position.
        /// It is the same as <see cref="Set(string, string)"/>, except that 3102 is an error when 3103 is there, and does not replace it.
        /// Nothing else is checked until <see cref="Validate"/> or the encoding.
        /// </summary>
        /// <exception cref="ArgumentException">
        /// The AI is written as "310n", or it is already there with another number of decimal places. The data does not change.
        /// </exception>
        public Gs1ElementString Add(string ai, string value)
        {
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            RequireDecimalPlaces(ai);
            string other = _elements.Select(e => e.Key).FirstOrDefault(present => present != ai && Matches(present, Family(ai)));
            if (other != null) new Gs1ValidationResult(new[] { new Gs1Error(ai, Gs1ErrorCode.Excluded, new Message("AiExcluded", other)) }).ThrowIfInvalid();
            return Set(ai, value);
        }

        /// <summary>Adds an AI that was read. A repeated one stays, so that <see cref="Validate"/> can say that the values are different.</summary>
        internal void Append(string ai, string value) => _elements.Add(new KeyValuePair<string, string>(ai, value));

        /// <summary>
        /// Whether the AI is present. "310n" means any of 3100 to 3105, and the same for the other AIs whose last digit is the number of
        /// decimal places.
        /// </summary>
        public bool Has(string ai)
        {
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            return _elements.Any(e => Matches(e.Key, ai));
        }

        /// <summary>Whether the AI is present.</summary>
        public bool Has(Gs1Ai ai) => Has(ToText(ai));

        /// <summary>The value of the AI as text, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">
        /// The AI is repeated with different values, or it is written as "310n": the text means nothing without the number of decimal places.
        /// </exception>
        public string GetValue(string ai)
        {
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            if (IsFamily(ai)) throw new Message("DecimalPlacesToRead", ai, IsAmountFamily(ai) ? "GetAmount" : "GetDecimal").Argument(nameof(ai));
            string[] values = _elements.Where(e => e.Key == ai).Select(e => e.Value).Distinct().ToArray();
            if (values.Length > 1) throw new Message("AiRepeatedInData", ai).Argument(nameof(ai));
            return values.Length == 0 ? null : values[0];
        }

        /// <summary>The value of the AI as text, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">The AI is repeated with different values, or it needs the number of decimal places.</exception>
        public string GetValue(Gs1Ai ai) => GetValue(ToText(ai));

        /// <summary>
        /// The number of an AI with decimal places (such as 3103, 3922 or 3940) or of a temperature (4330 to 4333), or null when the AI is
        /// not present. "310n" reads any of 3100 to 3105. The decimal places are kept: (3103)001500 is 1.500.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is not of this type, its value is not valid, or it is there more than once with different values.</exception>
        public decimal? GetDecimal(string ai) =>
            Find(ai, Gs1ValueKind.Decimal, out string exact, out string value) ? Gs1TypedValue.ToDecimal(exact, value) : (decimal?)null;

        /// <summary>The number of the AI, or null when the AI is not present. The decimal places are kept: (3103)001500 is 1.500.</summary>
        /// <exception cref="ArgumentException">See <see cref="GetDecimal(string)"/>.</exception>
        public decimal? GetDecimal(Gs1Ai ai) => GetDecimal(ToText(ai));

        /// <summary>The amount and the currency of 391n or 393n, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, its value is not valid, or it is there more than once with different values.</exception>
        public Gs1Amount? GetAmount(string ai) =>
            Find(ai, Gs1ValueKind.Amount, out string exact, out string value) ? Gs1TypedValue.ToAmount(exact, value) : (Gs1Amount?)null;

        /// <summary>The amount and the currency of the AI, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">See <see cref="GetAmount(string)"/>.</exception>
        public Gs1Amount? GetAmount(Gs1Ai ai) => GetAmount(ToText(ai));

        /// <summary>The count of AI 30 or 37, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, its value is not valid, or it is there more than once with different values.</exception>
        public int? GetInt32(string ai) =>
            Find(ai, Gs1ValueKind.Int32, out _, out string value) ? int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture) : (int?)null;

        /// <summary>The count of the AI, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">See <see cref="GetInt32(string)"/>.</exception>
        public int? GetInt32(Gs1Ai ai) => GetInt32(ToText(ai));

        /// <summary>
        /// The date of the AI, or null when the AI is not present. An AI with date and time gives only the date. Day 00 is the last day of the
        /// month. A year of two digits is between 49 years before the current one and 50 years after it.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is not of this type, its value is not valid, or it is there more than once with different values.</exception>
        public DateTime? GetDate(string ai) =>
            Find(ai, Gs1ValueKind.Date, out string exact, out string value) ? Gs1TypedValue.ToDate(exact, value, DateTime.Now.Year) : (DateTime?)null;

        /// <summary>The date of the AI, without the time, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">See <see cref="GetDate(string)"/>.</exception>
        public DateTime? GetDate(Gs1Ai ai) => GetDate(ToText(ai));

        /// <summary>
        /// The date and time of the AI, in local time as the standard says. Null when the AI is not present, and also when its value has no
        /// time; <see cref="GetDate(string)"/> gives the date in that case.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is not of this type, its value is not valid, or it is there more than once with different values.</exception>
        public DateTime? GetDateTime(string ai) =>
            Find(ai, Gs1ValueKind.DateTime, out string exact, out string value) ? Gs1TypedValue.ToDateTime(exact, value, DateTime.Now.Year) : null;

        /// <summary>The date and time of the AI, or null when the AI is not present or its value has no time.</summary>
        /// <exception cref="ArgumentException">See <see cref="GetDateTime(string)"/>.</exception>
        public DateTime? GetDateTime(Gs1Ai ai) => GetDateTime(ToText(ai));

        /// <summary>The harvest date or range of dates (AI 7007), or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, its value is not valid, or it is there more than once with different values.</exception>
        public Gs1DateRange? GetDateRange(string ai) =>
            Find(ai, Gs1ValueKind.DateRange, out string exact, out string value) ? Gs1TypedValue.ToDateRange(exact, value, DateTime.Now.Year) : (Gs1DateRange?)null;

        /// <summary>The date or range of dates of the AI, or null when the AI is not present.</summary>
        /// <exception cref="ArgumentException">See <see cref="GetDateRange(string)"/>.</exception>
        public Gs1DateRange? GetDateRange(Gs1Ai ai) => GetDateRange(ToText(ai));

        /// <summary>Finds the only value of an AI that has the type asked for, and checks it.</summary>
        private bool Find(string ai, Gs1ValueKind asked, out string exact, out string value)
        {
            Definition(ai, asked, "Get");
            KeyValuePair<string, string>[] found = _elements.Where(e => Matches(e.Key, ai)).Distinct().ToArray();
            if (found.Length > 1) throw new Message("AiRepeatedInData", ai).Argument(nameof(ai));
            Gs1Validator.Validate(found, Gs1Validation.Relaxed).ThrowIfInvalid();
            exact = found.Select(e => e.Key).FirstOrDefault();
            value = found.Select(e => e.Value).FirstOrDefault();
            return found.Length == 1;
        }

        /// <summary>
        /// Replaces the value of the AI in the same position, or adds the AI at the end. Only one is left when the AI is repeated, or when
        /// there is another one of its family: 3102 replaces 3103. A GTIN of 8, 12 or 13 digits is filled with zeros to 14.
        /// Nothing else is checked until <see cref="Validate"/> or the encoding.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is written as "310n". Give the exact one, such as "3102".</exception>
        public Gs1ElementString Set(string ai, string value)
        {
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            RequireDecimalPlaces(ai);
            if (value == null) throw new ArgumentNullException(nameof(value));

            string family = Family(ai);
            int position = _elements.FindIndex(e => Matches(e.Key, family));
            Remove(family);
            _elements.Insert(position < 0 ? _elements.Count : position, new KeyValuePair<string, string>(ai, FillGtin(ai, value)));
            return this;
        }

        /// <summary>Replaces the value of the AI in the same position, or adds the AI at the end. See <see cref="Set(string, string)"/>.</summary>
        /// <exception cref="ArgumentException">The AI needs the number of decimal places.</exception>
        public Gs1ElementString Set(Gs1Ai ai, string value) => Set(ToText(ai), value);

        /// <summary>
        /// Writes the number of an AI with decimal places, or of a temperature (4330 to 4333), in the same position or at the end. The last
        /// digit of the AI is the number of decimal places: 12.5 in "3102" is 001250. Nothing is rounded.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDecimal(string ai, decimal value) => Write(ai, Gs1ValueKind.Decimal, def => Gs1TypedValue.FromDecimal(def, value));

        /// <summary>
        /// Writes the number of the AI. <paramref name="decimals"/> is the number of decimal places, and is mandatory except in temperatures,
        /// which always have two: 12.5 in <see cref="Gs1Ai.NetWeightKg"/> with 2 is (3102)001250.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDecimal(Gs1Ai ai, decimal value, int? decimals = null) => SetDecimal(ToText(ai, decimals), value);

        /// <summary>
        /// Writes an amount and its currency (391n or 393n), in the same position or at the end. The last digit of the AI is the number of
        /// decimal places. The currency is the ISO 4217 code in three digits: "978" is the euro. Nothing is rounded.
        /// </summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetAmount(string ai, decimal value, string currency) => Write(ai, Gs1ValueKind.Amount, def => Gs1TypedValue.FromAmount(def, value, currency));

        /// <summary>Writes an amount and its currency, with this number of decimal places. See <see cref="SetAmount(string, decimal, string)"/>.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetAmount(Gs1Ai ai, decimal value, string currency, int decimals) => SetAmount(ToText(ai, decimals), value, currency);

        /// <summary>Writes the count of AI 30 or 37, in the same position or at the end.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetInt32(string ai, int value) => Write(ai, Gs1ValueKind.Int32, def => Gs1TypedValue.FromInt32(def, value));

        /// <summary>Writes the count of AI 30 or 37, in the same position or at the end. See <see cref="SetInt32(string, int)"/>.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetInt32(Gs1Ai ai, int value) => SetInt32(ToText(ai), value);

        /// <summary>Writes a date, in the same position or at the end. In 4324, 4325 and 7011 it says that there is
        /// no time. A date with a time is an error, and so is a year that two digits cannot hold (49 years back to 50 years ahead).</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDate(string ai, DateTime date) => Write(ai, Gs1ValueKind.Date, def => Gs1TypedValue.FromDate(def, date, DateTime.Now.Year));

        /// <summary>Writes a date, in the same position or at the end. See <see cref="SetDate(string, DateTime)"/>.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDate(Gs1Ai ai, DateTime date) => SetDate(ToText(ai), date);

        /// <summary>Writes a date and time, in the same position or at the end. The time is written up to the minutes, or up to
        /// the seconds in 8008. A value with more precision is an error. The time zone is not used.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDateTime(string ai, DateTime value) => Write(ai, Gs1ValueKind.DateTime, def => Gs1TypedValue.FromDateTime(def, value, DateTime.Now.Year));

        /// <summary>Writes a date and time, in the same position or at the end. See <see cref="SetDateTime(string, DateTime)"/>.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDateTime(Gs1Ai ai, DateTime value) => SetDateTime(ToText(ai), value);

        /// <summary>Writes the harvest date or range of dates (AI 7007), in the same position or at the end. The same day twice is
        /// written once, as the standard asks.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDateRange(string ai, DateTime start, DateTime end) => Write(ai, Gs1ValueKind.DateRange, def => Gs1TypedValue.FromDateRange(def, start, end, DateTime.Now.Year));

        /// <summary>Writes the harvest date or range of dates (AI 7007), in the same position or at the end. See <see cref="SetDateRange(string, DateTime, DateTime)"/>.</summary>
        /// <exception cref="ArgumentException">The AI is not of this type, or the value does not fit. The data does not change.</exception>
        public Gs1ElementString SetDateRange(Gs1Ai ai, DateTime start, DateTime end) => SetDateRange(ToText(ai), start, end);

        /// <summary>Replaces the value only after the new one was converted and checked, so that an error leaves the data as it was.</summary>
        private Gs1ElementString Write(string ai, Gs1ValueKind asked, Func<Gs1AiDefinition, string> convert)
        {
            Gs1AiDefinition def = Definition(ai, asked, "Set");
            RequireDecimalPlaces(ai);
            string value = convert(def);
            Gs1Validator.Validate(new[] { new KeyValuePair<string, string>(ai, value) }, Gs1Validation.Relaxed).ThrowIfInvalid();
            return Set(ai, value);
        }

        /// <summary>The definition of an AI, or of the first one of a family, that has the type asked for.</summary>
        private static Gs1AiDefinition Definition(string ai, Gs1ValueKind asked, string prefix)
        {
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            Gs1AiDefinition def = Gs1SyntaxDictionary.Find(IsFamily(ai) ? ai.Substring(0, 3) + "0" : ai) ?? throw new Message("AiDoesNotExist", ai).Argument(nameof(ai));
            Gs1ValueKind kind = Gs1TypedValue.KindOf(def);
            if (kind != asked && !(kind == Gs1ValueKind.DateTime && asked == Gs1ValueKind.Date))
                throw (prefix == "Get" ? new Message("WrongGetMethod", ai, prefix + asked, prefix + kind)
                    : new Message("WrongSetMethod", ai, prefix + asked, kind == Gs1ValueKind.Value ? "Set" : prefix + kind)).Argument(nameof(ai));
            return def;
        }

        private static void RequireDecimalPlaces(string ai)
        {
            if (IsFamily(ai)) throw new Message("DecimalPlacesToWrite", ai, ai.Substring(0, 3) + "2", IsAmountFamily(ai) ? "SetAmount" : "SetDecimal").Argument(nameof(ai));
        }

        private static bool IsAmountFamily(string ai) => Gs1SyntaxDictionary.Find(ai.Substring(0, 3) + "0")?.Components.Length == 2;

        /// <summary>Removes the AI, repeated or not. Nothing happens when it is not present. "310n" removes any of 3100 to 3105.</summary>
        public Gs1ElementString Remove(string ai)
        {
            if (ai == null) throw new ArgumentNullException(nameof(ai));
            _elements.RemoveAll(e => Matches(e.Key, ai));
            return this;
        }

        /// <summary>Removes the AI, repeated or not. Nothing happens when it is not present.</summary>
        public Gs1ElementString Remove(Gs1Ai ai) => Remove(ToText(ai));

        // Every AI of four digits that starts with 3 has the number of decimal places in the last digit, and no other AI does.
        internal static bool IsFamilyMember(string ai) => ai.Length == 4 && ai[0] == '3';

        /// <summary>"310n" for 3102, and the same AI when it has no decimal places.</summary>
        internal static string Family(string ai) => IsFamilyMember(ai) ? ai.Substring(0, 3) + "n" : ai;

        /// <summary>Whether the AI is written as "310n".</summary>
        private static bool IsFamily(string ai) => IsFamilyMember(ai) && ai[3] == 'n';

        internal static bool Matches(string present, string ai) =>
            present == ai || IsFamily(ai) && IsFamilyMember(present) && string.CompareOrdinal(present, 0, ai, 0, 3) == 0;

        /// <summary>The AI as text: "01" for 1, and "310n" for 310.</summary>
        internal static string ToText(Gs1Ai ai)
        {
            string digits = ((int)ai).ToString("00", CultureInfo.InvariantCulture);
            return digits.Length == 3 && digits[0] == '3' ? digits + "n" : digits;
        }

        /// <summary>The AI as text with the number of decimal places: "3102" for 310 and 2.</summary>
        private static string ToText(Gs1Ai ai, int? decimals)
        {
            string text = ToText(ai);
            if (decimals == null) return text;
            if (!IsFamily(text)) throw new Message("DecimalsNotAllowed", text).Argument(nameof(decimals));
            if (decimals < 0 || decimals > 9) throw new Message("DecimalPlacesOutOfRange").OutOfRange(nameof(decimals));
            return text.Substring(0, 3) + decimals.Value.ToString(CultureInfo.InvariantCulture);
        }

        // General Specifications, 3.3.2 to 3.3.4. AI 03 does not accept a GTIN-8.
        internal static string FillGtin(string ai, string value)
        {
            bool isGtin = ai == "01" || ai == "02" || ai == "03";
            bool isShort = value.Length == 12 || value.Length == 13 || value.Length == 8 && ai != "03";
            return isGtin && isShort && value.All(c => c >= '0' && c <= '9') ? value.PadLeft(14, '0') : value;
        }

        /// <summary>
        /// Splits a text into AIs and values. A text that starts with "(" has each AI in parentheses, and a "(" inside a value
        /// is written "\(". Any other text is raw data: no parentheses, and GS, (char)29, after each value of variable length.
        /// Only what is needed to split the text is checked; call <see cref="Validate"/> for the rest.
        /// </summary>
        /// <exception cref="ArgumentException">The text cannot be split into AIs and values.</exception>
        public static Gs1ElementString Parse(string text)
        {
            string raw = (text ?? "").Trim(Gs);
            if (raw.Length == 0) throw new Message("ElementStringEmpty").Argument(nameof(text));
            return text[0] == '(' ? ParseParentheses(text) : ParseRaw(raw);
        }

        /// <summary>Like <see cref="Parse"/> without the exception; <paramref name="error"/> says what is wrong.</summary>
        public static bool TryParse(string text, out Gs1ElementString elements, out string error)
        {
            try
            {
                elements = Parse(text);
                error = null;
                return true;
            }
            catch (ArgumentException ex)
            {
                elements = null;
                error = ex.Message;
                return false;
            }
        }

        private static Gs1ElementString ParseParentheses(string text)
        {
            var result = new Gs1ElementString();
            for (int i = 0; i < text.Length;)
            {
                int close = text.IndexOf(')', i);
                string ai = close < 0 ? text.Substring(i + 1) : text.Substring(i + 1, close - i - 1);
                if (close < 0 || ai.Length < 2 || ai.Length > 4 || ai.Any(c => c < '0' || c > '9'))
                    throw new Message("AiInParentheses", ai).Argument(nameof(text));

                var value = new StringBuilder();
                for (i = close + 1; i < text.Length && text[i] != '('; i++)
                {
                    if (text[i] == '\\' && i + 1 < text.Length && text[i + 1] == '(') i++;
                    value.Append(text[i]);
                }
                result.Append(ai, value.ToString());
            }
            return result;
        }

        private static Gs1ElementString ParseRaw(string text)
        {
            var result = new Gs1ElementString();
            for (int i = 0; i < text.Length;)
            {
                // No AI is the beginning of another one, so at most one length matches.
                Gs1AiDefinition def = null;
                for (int length = 2; length <= 4 && def == null && i + length <= text.Length; length++)
                    def = Gs1SyntaxDictionary.Find(text.Substring(i, length));
                if (def == null)
                    throw new Message("NoAiAtPosition", i + 1, text.Substring(i, Math.Min(4, text.Length - i))).Argument(nameof(text));

                i += def.Ai.Length;
                int end = text.IndexOf(Gs, i);
                if (end < 0) end = text.Length;
                if (def.FixedLength) end = Math.Min(end, i + def.Components.Sum(c => c.Max));
                result.Append(def.Ai, text.Substring(i, end - i));
                // A GS after a value of predefined length is not needed, but it is allowed.
                i = end < text.Length && text[end] == Gs ? end + 1 : end;
            }
            return result;
        }

        /// <summary>
        /// Checks a text with or without parentheses and returns the raw data to encode. The AIs are in the order
        /// that GS1 recommends, except with <see cref="Gs1Validation.IgnoreOrder"/>. Raw data that is already in order is returned as it is,
        /// without the GS at the start and at the end. The format and the content of each AI are checked with any <paramref name="rules"/>.
        /// </summary>
        /// <exception cref="ArgumentException">The text is null or empty, cannot be split into AIs and values, or the data is not valid.</exception>
        public static string ToValidData(string text, Gs1Validation rules)
        {
            Gs1ElementString elements = Parse(text);
            elements.Validate(rules).ThrowIfInvalid();
            if ((rules & Gs1Validation.IgnoreOrder) == 0)
            {
                KeyValuePair<string, string>[] ordered = elements._elements.OrderBy(e => OrderGroup(e.Key)).ToArray();
                if (!ordered.SequenceEqual(elements._elements))
                {
                    elements._elements.Clear();
                    elements._elements.AddRange(ordered);
                    return elements.ToFnc1String();
                }
            }
            return text[0] == '(' ? elements.ToFnc1String() : text.Trim(Gs);
        }

        // General Specifications 26.0: 3.5.4 (AI 235 before the GTIN), 3.1 (the key first) and 7.8.6.3 (predefined lengths before the others).
        private static int OrderGroup(string ai)
        {
            switch (ai)
            {
                case "235": return 0;
                case "01": return 1;
                case "00":
                case "02":
                case "03": return 2;
                default: return Gs1SyntaxDictionary.Find(ai).FixedLength ? 3 : 4;
            }
        }

        /// <summary>Checks the data. <see cref="Gs1Validation.UriStructure"/> does not apply here.</summary>
        public Gs1ValidationResult Validate(Gs1Validation rules = Gs1Validation.All) => Gs1Validator.Validate(_elements, rules);

        /// <summary>
        /// The same data as a GS1 Digital Link URI. The key is the first AI that can be one. The rules between AIs are checked when the
        /// link is converted to text.
        /// </summary>
        /// <exception cref="ArgumentException">There is no data, a value is not valid, or an AI cannot be used in the URI.</exception>
        public Gs1DigitalLink ToDigitalLink(string domain = Gs1DigitalLink.DefaultDomain, Gs1Validation validation = Gs1Validation.All)
        {
            if (_elements.Count == 0) throw new Message("ElementStringEmpty").Argument();
            int key = Math.Max(0, _elements.FindIndex(e => Gs1SyntaxDictionary.Find(e.Key)?.KeyQualifiers != null));
            var link = new Gs1DigitalLink(_elements[key].Key, _elements[key].Value, domain) { Validation = validation };
            foreach (KeyValuePair<string, string> element in _elements) link.SetOnce(element.Key, element.Value);
            return link;
        }

        /// <summary>The text with each AI in parentheses, as <see cref="Parse"/> reads it.</summary>
        public override string ToString() => string.Concat(_elements.Select(e => "(" + e.Key + ")" + e.Value.Replace("(", "\\(")));

        /// <summary>
        /// The raw data to encode in a barcode: no parentheses, and GS, (char)29, after each value of variable length that is not the last.
        /// </summary>
        /// <exception cref="ArgumentException">A value has a wrong format or content, so the data could be read back as something else.</exception>
        public string ToFnc1String()
        {
            Validate(Gs1Validation.Relaxed).ThrowIfInvalid();
            var sb = new StringBuilder();
            for (int i = 0; i < _elements.Count; i++)
            {
                sb.Append(_elements[i].Key).Append(_elements[i].Value);
                if (i < _elements.Count - 1 && !Gs1SyntaxDictionary.Find(_elements[i].Key).FixedLength) sb.Append(Gs);
            }
            return sb.ToString();
        }
    }
}
