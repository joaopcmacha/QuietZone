using System;
using System.Globalization;
using System.Linq;

namespace QuietZone
{
    /// <summary>The .NET type that the value of an AI can be read as. Each name is also the end of the name of the method that reads it.</summary>
    internal enum Gs1ValueKind { Value, Decimal, Amount, Int32, Date, DateTime, DateRange }

    /// <summary>Converts the text of a value to its .NET type. The text was already checked with <see cref="Gs1Validator"/>.</summary>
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
            if (time.Length == 0 || time == "9999") return null;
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

        private static int YearLength(string ai) => ai == "7250" || ai == "7251" ? 4 : 2;

        private static int Number(string digits, int start, int length) => int.Parse(digits.Substring(start, length), NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
