using System;
using System.Collections.Generic;

namespace Barcoded
{
    internal enum Gs1AiRole { Key, Qualifier, Attribute }

    /// <summary>Character sets of the GS1 Digital Link standard (5.1): digits, the 82-character set (X) and the 39-character set (Y).</summary>
    internal enum Gs1Chars { Digits, X, Y }

    /// <summary>A run of characters inside an AI value. Every run except the last one of a value must have Min == Max.</summary>
    internal struct Gs1Seg
    {
        public Gs1Seg(Gs1Chars chars, int min, int max)
        {
            Chars = chars;
            Min = min;
            Max = max;
        }

        public Gs1Chars Chars;
        public int Min;
        public int Max;

        public bool Allows(char c)
        {
            switch (Chars)
            {
                case Gs1Chars.Digits: return c >= '0' && c <= '9';
                case Gs1Chars.Y: return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || c == '-' || c == '#' || c == '/';
                default:
                    return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')
                        || (c >= 0x21 && c <= 0x22) || (c >= 0x25 && c <= 0x3F) || c == '_';
            }
        }
    }

    /// <summary>One Application Identifier: its role in a Digital Link URI and the rules its value must obey.</summary>
    internal sealed class Gs1Ai
    {
        public string Ai;
        public string Name;          // short name allowed in the URI, or null
        public Gs1AiRole Role;
        public Gs1Seg[] Segments;
        public int CheckPos;         // 0 = no check digit, -1 = last digit, n = 1-based position (computed over the digits before it)
        public Func<string, string> Extra;   // extra rule: error text or null
        public string[] Qualifiers;  // keys only: qualifier AIs allowed in the path, in the order they must appear

        /// <summary>Error text, or null when the value is valid.</summary>
        public string Validate(string v)
        {
            if (string.IsNullOrEmpty(v)) return "value is empty";
            int min = 0, max = 0;
            foreach (Gs1Seg s in Segments) { min += s.Min; max += s.Max; }
            if (v.Length < min || v.Length > max)
                return "length " + v.Length + ", expected " + (min == max ? min.ToString() : min + " to " + max);

            int pos = 0;
            for (int i = 0; i < Segments.Length; i++)
            {
                Gs1Seg s = Segments[i];
                int len = i == Segments.Length - 1 ? v.Length - pos : s.Min;
                for (int k = 0; k < len; k++)
                    if (!s.Allows(v[pos + k])) return "character '" + v[pos + k] + "' is not allowed";
                pos += len;
            }

            if (CheckPos != 0 && !CheckDigitOk(v, CheckPos)) return "wrong GS1 check digit";
            return Extra == null ? null : Extra(v);
        }

        /// <summary>GS1 mod-10 check digit: weights 3,1,3,... from the digit before the check digit going left.</summary>
        public static bool CheckDigitOk(string v, int pos)
        {
            if (pos < 0) pos = v.Length;
            int sum = 0, weight = 3;
            for (int i = pos - 2; i >= 0; i--)
            {
                sum += (v[i] - '0') * weight;
                weight = 4 - weight;
            }
            return (10 - sum % 10) % 10 == v[pos - 1] - '0';
        }
    }

    /// <summary>
    /// The AIs known to <see cref="Gs1DigitalLink"/>. To support another AI, add one row here; nothing else changes.
    /// shortcut: only the data attributes most used in labels (dates, weights, counts); the full list of 5.9 is not here yet.
    /// </summary>
    internal static class Gs1AiRegistry
    {
        private static readonly Dictionary<string, Gs1Ai> ById = new Dictionary<string, Gs1Ai>();
        private static readonly string[] ProductQualifiers = { "22", "10", "21" };

        static Gs1AiRegistry()
        {
            // Primary keys (5.2, 5.4, 5.8) and their check digits (7.3.1.3).
            Key("01", "gtin", -1, ProductQualifiers, Gtin, D(8, 14));
            Key("8006", "itip", 14, ProductQualifiers, null, D(14, 14), D(2, 2), D(2, 2));
            Key("8013", "gmn", 0, null, null, X(1, 30));
            Key("8010", "cpid", 0, new[] { "8011" }, null, new Gs1Seg(Gs1Chars.Y, 1, 30));
            Key("410", "shipTo", 13, null, null, D(13, 13));
            Key("411", "billTo", 13, null, null, D(13, 13));
            Key("412", "purchasedFrom", 13, null, null, D(13, 13));
            Key("413", "shipFor", 13, null, null, D(13, 13));
            Key("414", "gln", 13, new[] { "254" }, null, D(13, 13));
            Key("415", "payTo", 13, null, null, D(13, 13));
            Key("416", "glnProd", 13, null, null, D(13, 13));
            Key("417", "party", 13, null, null, D(13, 13));
            Key("8017", "gsrnp", 18, new[] { "8019" }, null, D(18, 18));
            Key("8018", "gsrn", 18, new[] { "8019" }, null, D(18, 18));
            Key("255", "gcn", 13, null, null, D(13, 13), D(1, 12));
            Key("00", "sscc", 18, null, null, D(18, 18));
            Key("253", "gdti", 13, null, null, D(13, 13), X(1, 17));
            Key("401", "ginc", 0, null, null, X(1, 30));
            Key("402", "gsin", 17, null, null, D(17, 17));
            Key("8003", "grai", 13, null, null, D(14, 14), X(1, 16));
            Key("8004", "giai", 0, null, null, X(1, 30));

            // Key qualifiers (5.3, 5.5).
            Add(Gs1AiRole.Qualifier, "22", "cpv", 0, null, null, X(1, 20));
            Add(Gs1AiRole.Qualifier, "10", "lot", 0, null, null, X(1, 20));
            Add(Gs1AiRole.Qualifier, "21", "ser", 0, null, null, X(1, 20));
            Add(Gs1AiRole.Qualifier, "8011", "cpsn", 0, null, null, D(1, 12));
            Add(Gs1AiRole.Qualifier, "254", "glnx", 0, null, null, X(1, 20));
            Add(Gs1AiRole.Qualifier, "8019", "srin", 0, null, null, D(1, 10));

            // Data attributes (5.9), in the query string.
            foreach (string ai in new[] { "11", "12", "13", "15", "16", "7006" }) Attr(ai, null, D(6, 6), Date);
            Attr("17", "exp", D(6, 6), Date);
            Attr("7003", "expdt", D(10, 10), DateTime10);
            Attr("02", null, D(14, 14), Gtin, -1);
            Attr("20", null, D(2, 2), null);
            Attr("30", null, D(1, 8), null);
            Attr("37", null, D(1, 8), null);
            foreach (int first in new[] { 3100, 3200, 3300, 3400 })
                for (int i = 0; i < 6; i++) Attr((first + i).ToString(), null, D(6, 6), null);
        }

        public static Gs1Ai Find(string idOrName, Gs1AiRole role)
        {
            Gs1Ai ai;
            return ById.TryGetValue(role + ":" + idOrName, out ai) ? ai : null;
        }

        private static Gs1Seg D(int min, int max) => new Gs1Seg(Gs1Chars.Digits, min, max);

        private static Gs1Seg X(int min, int max) => new Gs1Seg(Gs1Chars.X, min, max);

        private static void Key(string ai, string name, int check, string[] qualifiers, Func<string, string> extra, params Gs1Seg[] segs)
        {
            Add(Gs1AiRole.Key, ai, name, check, extra, qualifiers ?? new string[0], segs);
        }

        private static void Attr(string ai, string name, Gs1Seg seg, Func<string, string> extra, int check = 0)
        {
            Add(Gs1AiRole.Attribute, ai, name, check, extra, null, seg);
        }

        private static void Add(Gs1AiRole role, string ai, string name, int check, Func<string, string> extra, string[] qualifiers, params Gs1Seg[] segs)
        {
            for (int i = 0; i < segs.Length - 1; i++)
                if (segs[i].Min != segs[i].Max) throw new InvalidOperationException("Only the last run of AI " + ai + " can vary in length.");
            var def = new Gs1Ai { Ai = ai, Name = name, Role = role, Segments = segs, CheckPos = check, Extra = extra, Qualifiers = qualifiers };
            ById[role + ":" + ai] = def;
            if (name != null) ById[role + ":" + name] = def;
        }

        private static string Gtin(string v) =>
            v.Length == 8 || v.Length == 12 || v.Length == 13 || v.Length == 14 ? null : "a GTIN has 8, 12, 13 or 14 digits";

        // YYMMDD; day 00 is allowed by GS1 ("no specific day").
        private static string Date(string v)
        {
            int month = int.Parse(v.Substring(2, 2)), day = int.Parse(v.Substring(4, 2));
            if (month < 1 || month > 12) return "month must be 01 to 12";
            return day > 31 ? "day must be 00 to 31" : null;
        }

        // YYMMDDhhmm
        private static string DateTime10(string v)
        {
            string error = Date(v);
            if (error != null) return error;
            if (int.Parse(v.Substring(6, 2)) > 23) return "hour must be 00 to 23";
            return int.Parse(v.Substring(8, 2)) > 59 ? "minutes must be 00 to 59" : null;
        }
    }
}
