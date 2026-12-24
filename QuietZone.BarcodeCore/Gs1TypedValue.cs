using System;
using System.Globalization;
using System.Linq;

namespace QuietZone
{
    /// <summary>The .NET type that the value of an AI can be read as. Each name is also the end of the names of its Get and Set methods.</summary>
    internal enum Gs1ValueKind { Value, Decimal, Amount, Int32, Date, DateTime, DateRange }

    /// <summary>
    /// Converts the text of a value to its .NET type, and back. The text to read was already checked with <see cref="Gs1Validator"/>, and the
    /// text written is checked with it afterwards.
    /// </summary>
    internal static class Gs1TypedValue
    {
        private static readonly string[] DateLinters = { "yymmd0", "yymmdd", "yyyymmdd" };

        public static Gs1ValueKind KindOf(Gs1AiDefinition def)
        {
            if (Gs1ElementString.IsFamilyMember(def.Ai)) return def.Components.Length == 1 ? Gs1ValueKind.Decimal : Gs1ValueKind.Amount;
            if (IsTemperature(def.Ai)) return Gs1ValueKind.Decimal;
            if (def.Ai == "30" || def.Ai == "37") return Gs1ValueKind.Int32;
            if (!IsDate(def.Components[0])) return Gs1ValueKind.Value;
            return def.Components.Length == 1 ? Gs1ValueKind.Date : IsDate(def.Components[1]) ? Gs1ValueKind.DateRange : Gs1ValueKind.DateTime;
        }

        private static bool IsTemperature(string ai) => ai.Length == 4 && ai.StartsWith("433", StringComparison.Ordinal);

        private static bool IsDate(Gs1Component component) => component.Linters.Any(DateLinters.Contains);

        public static decimal ToDecimal(string ai, string value)
        {
            if (!IsTemperature(ai)) return ImpliedDecimal(ai, value, ai[3] - '0');
            decimal temperature = ImpliedDecimal(ai, value.TrimEnd('-'), 2);
            return temperature != 0 && value.EndsWith("-", StringComparison.Ordinal) ? -temperature : temperature;
        }

        public static Gs1Amount ToAmount(string ai, string value) => new Gs1Amount(ImpliedDecimal(ai, value.Substring(3), ai[3] - '0'), value.Substring(0, 3));

        // General Specifications, 7.8.7. The point goes into the text so that the decimal keeps the zeros at the end: 1.500.
        private static decimal ImpliedDecimal(string ai, string digits, int decimals)
        {
            if (digits.Length <= decimals)
                throw new ArgumentException("AI " + ai + ": A number with " + decimals + " decimal places needs at least " + (decimals + 1) + " digits.");
            return decimal.Parse(digits.Insert(digits.Length - decimals, "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        }

        /// <summary>The date at the start of the value, without the time. Day 00 is the last day of the month.</summary>
        public static DateTime ToDate(string ai, string value, int currentYear)
        {
            int yearLength = YearLength(ai);
            int year = Number(value, 0, yearLength), month = Number(value, yearLength, 2), day = Number(value, yearLength + 2, 2);
            if (yearLength == 2) year = FullYear(year, currentYear);
            if (year == 0) throw new ArgumentException("AI " + ai + ": The year 0000 is not a date.");
            return new DateTime(year, month, day == 0 ? DateTime.DaysInMonth(year, month) : day);
        }

        /// <summary>The date and time, or null when the value has no time.</summary>
        public static DateTime? ToDateTime(string ai, string value, int currentYear)
        {
            string time = value.Substring(YearLength(ai) + 4);
            if (time.Length == 0 || time == NoTime) return null;
            time = time.PadRight(6, '0');   // 8008 can leave out the minutes and the seconds
            return ToDate(ai, value, currentYear) + new TimeSpan(Number(time, 0, 2), Number(time, 2, 2), Number(time, 4, 2));
        }

        public static Gs1DateRange ToDateRange(string ai, string value, int currentYear)
        {
            DateTime start = ToDate(ai, value, currentYear);
            if (value.Length == 6) return new Gs1DateRange(start, start);
            DateTime end = ToDate(ai, value.Substring(6), currentYear);
            if (end <= start) throw new ArgumentException("AI " + ai + ": The end of the range must be after the start.");
            return new Gs1DateRange(start, end);
        }

        /// <summary>General Specifications, 7.12: from 49 years before the current year to 50 years after it.</summary>
        public static int FullYear(int twoDigits, int currentYear)
        {
            int first = currentYear - 49;
            return first + (twoDigits + 100 - first % 100) % 100;
        }

        public static string FromDecimal(Gs1AiDefinition def, decimal value)
        {
            if (!IsTemperature(def.Ai)) return Digits(def, def.Components[0], value, def.Ai[3] - '0');
            return Digits(def, def.Components[0], Math.Abs(value), 2) + (value < 0 ? "-" : "");
        }

        public static string FromAmount(Gs1AiDefinition def, decimal value, string currency)
        {
            if (currency == null) throw new ArgumentNullException(nameof(currency));
            // The validator would take the first digits of the amount as part of a shorter code.
            if (currency.Length != 3) throw new ArgumentException("AI " + def.Ai + ": The currency must be an ISO 4217 code in three digits, such as 978 for the euro.", nameof(currency));
            return currency + Digits(def, def.Components[1], value, def.Ai[3] - '0');
        }

        public static string FromInt32(Gs1AiDefinition def, int value) => Digits(def, def.Components[0], value, 0);

        private static string Digits(Gs1AiDefinition def, Gs1Component component, decimal value, int decimals)
        {
            if (value < 0) throw new ArgumentException("AI " + def.Ai + ": The value cannot be negative.", nameof(value));
            if (decimal.Round(value, decimals) != value)
                throw new ArgumentException("AI " + def.Ai + ": The value has more than " + decimals + " decimal places. It is not rounded.", nameof(value));
            string digits = value.ToString("F" + decimals, CultureInfo.InvariantCulture).Replace(".", "").PadLeft(component.Min, '0');
            if (digits.Length > component.Max)
                throw new ArgumentException("AI " + def.Ai + ": The value does not fit in " + component.Max + " digits, " + decimals + " of them decimal places.", nameof(value));
            return digits;
        }

        public static string FromDate(Gs1AiDefinition def, DateTime date, int currentYear)
        {
            string text = DateText(def.Ai, date, currentYear);
            if (def.Components.Length == 1 || def.Components[1].Optional && KindOf(def) == Gs1ValueKind.DateTime) return text;
            if (AcceptsNoTime(def.Ai)) return text + NoTime;
            throw new ArgumentException("AI " + def.Ai + " needs a time. Use SetDateTime.", nameof(date));
        }

        public static string FromDateTime(Gs1AiDefinition def, DateTime value, int currentYear)
        {
            bool hasSeconds = def.Ai == "8008";
            if (value.Ticks % (hasSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute) != 0)
                throw new ArgumentException("AI " + def.Ai + ": The time can only have " + (hasSeconds ? "hours, minutes and seconds." : "hours and minutes."), nameof(value));
            return DateText(def.Ai, value.Date, currentYear) + value.ToString(hasSeconds ? "HHmmss" : "HHmm", CultureInfo.InvariantCulture);
        }

        public static string FromDateRange(Gs1AiDefinition def, DateTime start, DateTime end, int currentYear)
        {
            string from = DateText(def.Ai, start, currentYear), to = DateText(def.Ai, end, currentYear);
            if (end < start) throw new ArgumentException("AI " + def.Ai + ": The end of the range is before the start.", nameof(end));
            return end == start ? from : from + to;
        }

        private static string DateText(string ai, DateTime date, int currentYear)
        {
            if (date.TimeOfDay != TimeSpan.Zero) throw new ArgumentException("AI " + ai + ": The date has a time, which would be lost.", nameof(date));
            if (YearLength(ai) == 4) return date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            if (FullYear(date.Year % 100, currentYear) != date.Year)
                throw new ArgumentException("AI " + ai + ": The year must be between " + (currentYear - 49) + " and " + (currentYear + 50) + ", because it is written with two digits.", nameof(date));
            return date.ToString("yyMMdd", CultureInfo.InvariantCulture);
        }

        /// <summary>General Specifications, 3.7.45 and 3.7.46: in 4324 and 4325, a time of nines means that there is no time.</summary>
        public static bool AcceptsNoTime(string ai) => ai == "4324" || ai == "4325";

        public const string NoTime = "9999";

        private static int YearLength(string ai) => ai == "7250" || ai == "7251" ? 4 : 2;

        private static int Number(string digits, int start, int length) => int.Parse(digits.Substring(start, length), NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
