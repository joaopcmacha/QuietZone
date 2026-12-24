/*
 * C# port of the linters of the GS1 Barcode Syntax Dictionary, github.com/gs1/gs1-syntax-dictionary, src/lint_*.c,
 * commit d8d212a56f1c11d50fdd1a43ed6bb5176f64554e. Modified: rewritten in C#, without error positions or lookup hooks.
 *
 * GS1 Barcode Syntax Dictionary. Copyright (c) 2022-2026 GS1 AISBL.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 *
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
using System;
using System.Collections.Generic;
using System.Linq;

namespace QuietZone
{
    /// <summary>
    /// The content rules that the GS1 Barcode Syntax Dictionary names after each component ("N14,csum,gcppos2").
    /// A linter receives the text of one component and returns null when it is valid, or the reason in English.
    /// </summary>
    internal static class Gs1Linters
    {
        private const string NonDigit = "A non-digit character was found where a digit is expected.";
        private const string NonCset82 = "A non-CSET 82 character was found where a CSET 82 character is expected.";
        private const string ZeroPrefix = "A zero prefix is not permitted.";
        private const string BadCheckPair = "The alphanumeric check-character pair are incorrect.";
        private const string BadSequence = "The data must have the format \"<pos>/<end>\".";

        private const string Cset32 = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        private const string Cset82 = "!\"%&'()*+,-./0123456789:;<=>?ABCDEFGHIJKLMNOPQRSTUVWXYZ_abcdefghijklmnopqrstuvwxyz";
        private const string Cset64 = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
        private const string Alphanumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        private static readonly int[] Primes =
        {
            2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47, 53, 59, 61, 67, 71, 73, 79, 83, 89, 97, 101, 103, 107, 109, 113,
            127, 131, 137, 139, 149, 151, 157, 163, 167, 173, 179, 181, 191, 193, 197, 199, 211, 223, 227, 229, 233, 239, 241, 251,
            257, 263, 269, 271, 277, 281, 283, 293, 307, 311, 313, 317, 331, 337, 347, 349, 353, 359, 367, 373, 379, 383, 389, 397,
            401, 409, 419, 421, 431, 433, 439, 443, 449, 457, 461, 463, 467, 479, 487, 491, 499, 503, 509
        };

        /// <summary>ISO 3166-1 "num-3" country codes.</summary>
        private static readonly HashSet<string> CountryNumbers = Codes(
            "004 008 010 012 016 020 024 028 031 032 036 040 044 048 050 051 052 056 060 064 068 070 072 074 076 084 086 090 092 096 100 104 " +
            "108 112 116 120 124 132 136 140 144 148 152 156 158 162 166 170 174 175 178 180 184 188 191 192 196 203 204 208 212 214 218 222 " +
            "226 231 232 233 234 238 239 242 246 248 250 254 258 260 262 266 268 270 275 276 288 292 296 300 304 308 312 316 320 324 328 332 " +
            "334 336 340 344 348 352 356 360 364 368 372 376 380 384 388 392 398 400 404 408 410 414 417 418 422 426 428 430 434 438 440 442 " +
            "446 450 454 458 462 466 470 474 478 480 484 492 496 498 499 500 504 508 512 516 520 524 528 531 533 534 535 540 548 554 558 562 " +
            "566 570 574 578 580 581 583 584 585 586 591 598 600 604 608 612 616 620 624 626 630 634 638 642 643 646 652 654 659 660 662 663 " +
            "666 670 674 678 682 686 688 690 694 702 703 704 705 706 710 716 724 728 729 732 740 744 748 752 756 760 762 764 768 772 776 780 " +
            "784 788 792 795 796 798 800 804 807 818 826 831 832 833 834 840 850 854 858 860 862 876 882 887 894");

        /// <summary>ISO 3166-1 "alpha-2" country codes.</summary>
        private static readonly HashSet<string> CountryLetters = Codes(
            "AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ CA CC CD CF CG CH " +
            "CI CK CL CM CN CO CR CU CV CW CX CY CZ DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN " +
            "GP GQ GR GS GT GU GW GY HK HM HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI " +
            "LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM " +
            "PA PE PF PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ TC TD " +
            "TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS YE YT ZA ZM ZW");

        /// <summary>ISO 4217 numeric currency codes.</summary>
        private static readonly HashSet<string> Currencies = Codes(
            "008 012 032 036 044 048 050 051 052 060 064 068 072 084 090 096 104 108 116 124 132 136 144 152 156 170 174 188 192 203 208 214 " +
            "222 230 232 238 242 262 270 292 320 324 328 332 340 344 348 352 356 360 364 368 376 388 392 396 398 400 404 408 410 414 417 418 " +
            "422 426 430 434 446 454 458 462 480 484 496 498 504 512 516 524 532 533 548 554 558 566 578 586 590 598 600 604 608 634 643 646 " +
            "654 682 690 702 704 706 710 728 748 752 756 760 764 776 780 784 788 800 807 818 826 834 840 858 860 882 886 901 924 925 926 927 " +
            "928 929 930 933 934 936 938 940 941 943 944 946 947 948 949 950 951 952 953 955 956 957 958 959 960 961 962 963 964 965 967 968 " +
            "969 970 971 972 973 975 976 977 978 979 980 981 984 985 986 990 994 997 999");

        /// <summary>GS1 PackageTypeCode values.</summary>
        private static readonly HashSet<string> PackageTypes = Codes(
            "1A 1B 1D 1F 1G 1W 200 201 202 203 204 205 206 210 211 212 2C 3A 3H 43 44 4A 4B 4C 4D 4F 4G 4H 5H 5L 5M 6H 6P 7A 7B 8 8A 8B 8C 9 AA " +
            "AB AC AD AF AG AH AI AJ AL AM AP APE AT AV B4 BB BC BD BE BF BG BGE BH BI BJ BK BL BM BME BN BO BP BQ BR BRI BS BT BU BV BW BX BY " +
            "BZ CA CB CBL CC CCE CD CE CF CG CH CI CJ CK CL CM CN CO CP CQ CR CS CT CU CV CW CX CY CZ DA DB DC DG DH DI DJ DK DL DM DN DP DPE " +
            "DR DS DT DU DV DW DX DY E1 E2 E3 EC ED EE EF EG EH EI EN FB FC FD FE FI FL FO FOB FP FPE FR FT FW FX GB GI GL GR GU GY GZ HA HB HC " +
            "HG HN HR IA IB IC ID IE IF IG IH IK IL IN IZ JB JC JG JR JT JY KG KI LAB LE LG LT LU LV LZ MA MB MC ME MPE MR MS MT MW MX NA NE NF " +
            "NG NS NT NU NV OA OB OC OD OE OF OK OPE OT OU P2 PA PAE PB PC PD PE PF PG PH PI PJ PK PL PLP PN PO POP PP PPE PR PT PU PUE PV PX " +
            "PY PZ QA QB QC QD QF QG QH QJ QK QL QM QN QP QQ QR QS RB1 RB2 RB3 RCB RD RG RJ RK RL RO RT RZ S1 SA SB SC SD SE SEC SH SI SK SL SM " +
            "SO SP SS ST STL SU SV SW SX SY SZ T1 TB TC TD TE TEV TG THE TI TK TL TN TO TR TRE TS TT TTE TU TV TW TWE TY TZ UC UN UUE VA VG VI " +
            "VK VL VN VO VP VQ VR VS VY WA WB WC WD WF WG WH WJ WK WL WM WN WP WQ WR WRP WS WT WU WV WW WX WY WZ X11 X12 X15 X16 X17 X18 X19 " +
            "X20 X3 XA XB XC XD XF XG XH XJ XK YA YB YC YD YF YG YH YJ YK YL YM YN YP YQ YR YS YT YV YW YX YY YZ ZA ZB ZC ZD ZF ZG ZH ZJ ZK ZL " +
            "ZM ZN ZP ZQ ZR ZS ZT ZU ZV ZW ZX ZY ZZ");

        // Declared after the tables: static fields are initialised in the order of the text.
        private static readonly Dictionary<string, Func<string, string>> ByName = new Dictionary<string, Func<string, string>>(StringComparer.Ordinal)
        {
            { "couponcode", CouponCode },
            { "couponposoffer", CouponPositiveOffer },
            { "csum", CheckDigit },
            { "csumalpha", CheckPair },
            { "gcppos1", CompanyPrefix },
            { "gcppos2", data => CompanyPrefix(data.Length == 0 ? data : data.Substring(1)) },
            { "hasnondigit", data => AllDigits(data) ? "A non-digit character is required." : null },
            { "hh", data => TwoDigits(data, 23, "hour", "HH", "hour") },
            { "hhmi", HourMinute },
            { "hyphen", data => data.Length > 0 && data.All(c => c == '-') ? null : "Only hyphens are permitted." },
            { "iban", Iban },
            { "importeridx", ImporterIndex },
            { "iso3166", data => CountryNumbers.Contains(data) ? null : "A valid ISO 3166 three-digit country code is required." },
            { "iso3166999", data => data == "999" || CountryNumbers.Contains(data) ? null : "A valid ISO 3166 three-digit country code or \"999\" is required." },
            { "iso3166alpha2", data => CountryLetters.Contains(data) ? null : "A valid ISO 3166 two-character country code is required." },
            { "iso4217", data => Currencies.Contains(data) ? null : "A valid ISO 4217 three-digit currency code is required." },
            { "iso5218", data => IsOneOf(data, "0129") ? null : "A valid ISO/IEC 5218 biological sex code required." },
            { "latitude", data => Coordinate(data, "latitude", "1800000000") },
            { "longitude", data => Coordinate(data, "longitude", "3600000000") },
            { "mediatype", MediaType },
            { "mi", data => TwoDigits(data, 59, "minute", "MI", "minute") },
            { "nonzero", data => !AllDigits(data) ? NonDigit : AllZeros(data) ? "A non-zero value is required." : null },
            { "nozeroprefix", data => data.StartsWith("0", StringComparison.Ordinal) ? ZeroPrefix : AllDigits(data) ? null : NonDigit },
            { "packagetype", data => PackageTypes.Contains(data) ? null : "A valid PackageTypeCode is required." },
            { "pcenc", PercentEncoding },
            { "pieceoftotal", PieceOfTotal },
            { "posinseqslash", PositionInSequence },
            { "ss", data => TwoDigits(data, 59, "second", "SS", "seconds") },
            { "winding", data => IsOneOf(data, "019") ? null : "The winding direction must be either \"0\", \"1\" or \"9\"." },
            { "yesno", data => IsOneOf(data, "01") ? null : "A \"0\" or \"1\" is required." },
            { "yymmd0", data => ShortDate(data, true) },
            { "yymmdd", data => ShortDate(data, false) },
            { "yyyymmdd", data => Date(data, false) },
            { "zero", data => data.Length > 0 && AllZeros(data) ? null : "A zero is required." }
        };

        /// <returns>The linter, or null when the name is not known.</returns>
        public static Func<string, string> Find(string name) => ByName.TryGetValue(name, out Func<string, string> linter) ? linter : null;

        /// <returns>The linter for the characters of a component type: N, X, Y or Z.</returns>
        public static Func<string, string> CharacterSet(char type)
        {
            switch (type)
            {
                case 'N': return data => AllDigits(data) ? null : NonDigit;
                case 'X': return data => data.All(c => Cset82.IndexOf(c) >= 0) ? null : NonCset82;
                case 'Y': return data => data.All(c => Alphanumeric.IndexOf(c) >= 0 || c == '#' || c == '-' || c == '/') ? null
                    : "A non-CSET 39 character was found where a CSET 39 character is expected.";
                case 'Z': return Base64Url;
                default: throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        private static HashSet<string> Codes(string list) => new HashSet<string>(list.Split(' '), StringComparer.Ordinal);

        // char.IsDigit also accepts the digits of other scripts.
        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        private static bool AllDigits(string data) => data.All(IsDigit);

        private static bool AllZeros(string data) => data.All(c => c == '0');

        private static bool IsOneOf(string data, string allowed) => data.Length == 1 && allowed.IndexOf(data[0]) >= 0;

        private static string Base64Url(string data)
        {
            string text = data.TrimEnd('=');
            int pads = data.Length - text.Length;
            if (pads > 2 || pads > 0 && data.Length % 4 != 0) return "Incorrect number of CSET 64 pad characters.";
            if (text.Any(c => Cset64.IndexOf(c) < 0)) return "A non-CSET 64 character was found where a CSET 64 character is expected.";
            int rest = text.Length % 4;
            if (rest == 1) return "The CSET 64 data has a length that no encoding produces.";
            // With 2 or 3 characters left, the last one carries 4 or 2 bits that belong to no byte.
            return rest == 0 || (Cset64.IndexOf(text[text.Length - 1]) & (rest == 2 ? 15 : 3)) == 0 ? null
                : "The final CSET 64 character has unused bits that are not zero.";
        }

        private static string CheckDigit(string data)
        {
            if (data.Length == 0) return "The component is too short to perform a numeric check digit calculation.";
            if (!AllDigits(data)) return NonDigit;
            int sum = 0;
            for (int i = 0; i < data.Length; i++) sum += (data[data.Length - 1 - i] - '0') * (i % 2 == 0 ? 1 : 3);
            return sum % 10 == 0 ? null : "The numeric check digit is incorrect.";
        }

        private static string CheckPair(string data)
        {
            int length = data.Length - 2;
            if (length > Primes.Length) return "The component is too long to perform an alphanumeric check character pair calculation.";
            if (length < 0) return "The component is too short to perform an alphanumeric check character pair calculation.";
            int sum = 0;
            for (int i = 0; i < length; i++)
            {
                int weight = Cset82.IndexOf(data[i]);
                if (weight < 0) return NonCset82;
                sum += weight * Primes[length - 1 - i];
            }
            sum %= 1021;
            return data[length] == Cset32[sum >> 5] && data[length + 1] == Cset32[sum & 31] ? null : BadCheckPair;
        }

        /// <summary>Only the shape is checked (the shortest prefix has four digits); whether GS1 issued the prefix is not known here.</summary>
        private static string CompanyPrefix(string data)
        {
            if (data.Length < 4) return "The component is shorter than the minimum length GS1 Company Prefix.";
            return AllDigits(data.Substring(0, 4)) ? null : "The GS1 Company Prefix is invalid.";
        }

        private static string TwoDigits(string data, int max, string unit, string format, string illegal)
        {
            if (data.Length != 2) return "The " + unit + " is too " + (data.Length < 2 ? "short" : "long") + " for " + format + " format.";
            if (!AllDigits(data)) return NonDigit;
            return Number(data, 0) <= max ? null : "The time contains an illegal " + illegal + ".";
        }

        private static string HourMinute(string data)
        {
            if (data.Length != 4) return "The hour with minute is too " + (data.Length < 4 ? "short" : "long") + " for HHMI format.";
            return Find("hh")(data.Substring(0, 2)) ?? Find("mi")(data.Substring(2));
        }

        private static int Number(string data, int start) => (data[start] - '0') * 10 + data[start + 1] - '0';

        // Every year that two digits can mean (1972 to 2071) has the same leap years as 20YY.
        private static string ShortDate(string data, bool dayZero) => WrongDateLength(data, 6) ?? Date("20" + data, dayZero);

        private static string WrongDateLength(string data, int length) =>
            data.Length == length ? null : "The date is too " + (data.Length < length ? "short." : "long.");

        private static string Date(string data, bool dayZero)
        {
            if (data.Length != 8) return WrongDateLength(data, 8);
            if (!AllDigits(data)) return NonDigit;
            int year = Number(data, 0) * 100 + Number(data, 2), month = Number(data, 4), day = Number(data, 6);
            if (month < 1 || month > 12) return "The date contains an illegal month of the year.";
            // The calendar repeats every 400 years; this keeps year 0000 valid, as in the reference linter.
            return day <= DateTime.DaysInMonth(2000 + year % 400, month) && (day > 0 || dayZero) ? null : "The date contains an illegal day of the month.";
        }

        private static string Iban(string data)
        {
            if (data.Length < 4) return "The IBAN is too short.";
            if (!CountryLetters.Contains(data.Substring(0, 2))) return "The IBAN must start with a valid ISO 3166 two-character country code.";
            if (data.Length > 34) return "The IBAN is too long.";
            if (data.Length <= 10) return "The IBAN is too short.";
            int remainder = 0;
            foreach (char c in data.Substring(4) + data.Substring(0, 4))
            {
                int value = Alphanumeric.IndexOf(c);
                if (value < 0) return "The IBAN contains an invalid character.";
                remainder = (remainder * (value < 10 ? 10 : 100) + value) % 97;
            }
            return remainder == 1 ? null : "The IBAN is invalid since the check characters are incorrect.";
        }

        private static string ImporterIndex(string data)
        {
            if (data.Length != 1) return "The Importer Index must be a single character.";
            char c = data[0];
            return IsDigit(c) || c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c == '-' || c == '_' ? null : "The Importer Index is an invalid character.";
        }

        private static string Coordinate(string data, string name, string max)
        {
            if (data.Length != 10) return "The " + name + " must be 10 digits.";
            if (!AllDigits(data)) return NonDigit;
            return string.CompareOrdinal(data, max) <= 0 ? null : "The " + name + " is outside of the range \"0000000000\" to \"" + max + "\".";
        }

        /// <summary>AIDC media types assigned by ICCBBA (01 to 10) or left for local use (80 to 99).</summary>
        private static string MediaType(string data)
        {
            int type = data.Length == 2 && AllDigits(data) ? Number(data, 0) : 0;
            return type >= 1 && type <= 10 || type >= 80 ? null : "A valid AIDC media type is required.";
        }

        private static string PercentEncoding(string data)
        {
            for (int i = data.IndexOf('%'); i >= 0; i = data.IndexOf('%', i + 3))
                if (i + 2 >= data.Length || !Uri.IsHexDigit(data[i + 1]) || !Uri.IsHexDigit(data[i + 2]))
                    return "The input contains an invalid percent hex-encoding \"%hh\" sequence.";
            return null;
        }

        private static string PieceOfTotal(string data)
        {
            if (!AllDigits(data)) return NonDigit;
            if (data.Length == 0 || data.Length % 2 != 0) return "The piece with total must have an even length, having equal-length components.";
            string piece = data.Substring(0, data.Length / 2), total = data.Substring(data.Length / 2);
            if (AllZeros(piece)) return "The piece number must not have a value of zero.";
            if (AllZeros(total)) return "The piece total must not have a value of zero.";
            return string.CompareOrdinal(piece, total) <= 0 ? null : "The piece number must not exceed the piece total.";
        }

        private static string PositionInSequence(string data)
        {
            string[] parts = data.Split('/');
            if (parts.Length != 2 || parts.Any(part => part.Length == 0 || !AllDigits(part))) return BadSequence;
            if (parts.Any(part => part[0] == '0')) return ZeroPrefix;
            int longer = parts[0].Length - parts[1].Length;
            return longer < 0 || longer == 0 && string.CompareOrdinal(parts[0], parts[1]) <= 0 ? null : "The position number must not exceed the end number.";
        }

        /// <summary>North American coupon (AI 8110).</summary>
        private static string CouponCode(string data)
        {
            if (!AllDigits(data)) return NonDigit;
            var coupon = new CouponReader(data);
            bool valid = coupon.CompanyPrefix("primary GS1 Company Prefix", "0123456", "\"0\" to \"6\"")
                && coupon.OfferCode()
                && coupon.Sized("Save Value", "12345", "\"1\" to \"5\"", 0)
                && coupon.Purchase("primary")
                && (!coupon.Field('1')
                    || coupon.Code("Additional Purchase Rules Code", "0123", "\"0\" to \"3\"")
                    && coupon.Purchase("second")
                    && coupon.CompanyPrefix("second purchase GS1 Company Prefix", "01234569", "\"0\" to \"6\" or \"9\""))
                && (!coupon.Field('2')
                    || coupon.Purchase("third")
                    && coupon.CompanyPrefix("third purchase GS1 Company Prefix", "01234569", "\"0\" to \"6\" or \"9\""));

            string expiration = null, start = null;
            valid = valid
                && (!coupon.Field('3') || coupon.Date("expiration date", "for", out expiration))
                && (!coupon.Field('4') || coupon.Date("start date", "to", out start));
            if (valid && expiration != null && start != null && string.CompareOrdinal(start, expiration) > 0)
                return "The coupon's expiration date precede the start date.";

            valid = valid
                && (!coupon.Field('5') || coupon.SerialNumber())
                && (!coupon.Field('6') || coupon.CompanyPrefix("Retailer GCP/GLN", "1234567", "\"1\" to \"7\""))
                && (!coupon.Field('9')
                    || coupon.Code("Save Value Code", "01256", "\"0\", \"1\", \"2\", \"5\" or \"6\"")
                    && coupon.Code("Save Value Applies to Item", "012", "\"0\" to \"2\"")
                    && coupon.Code("Store Coupon Flag", "0123456789", "")
                    && coupon.Code("Don't Multiply Flag", "01", "\"0\" or \"1\""))
                && coupon.End();
            return coupon.Error;
        }

        /// <summary>North American positive offer file coupon (AI 8112).</summary>
        private static string CouponPositiveOffer(string data)
        {
            if (!AllDigits(data)) return NonDigit;
            var coupon = new CouponReader(data);
            bool valid = coupon.Code("Format Code", "01", "\"0\" or \"1\"")
                && coupon.Sized("Funder", "0123456", "\"0\" to \"6\"", 6)
                && coupon.OfferCode()
                && coupon.SerialNumber()
                && coupon.End();
            return coupon.Error;
        }

        /// <summary>Reads the fields of a coupon in order. Each method returns false, and sets Error, at the first problem.</summary>
        private sealed class CouponReader
        {
            private readonly string _data;
            private int _next;
            private string _last;

            public CouponReader(string data) => _data = data;

            public string Error { get; private set; }

            private bool Fail(string reason)
            {
                Error = "The coupon" + reason;
                return false;
            }

            private bool Take(int length, string reasonWhenShort)
            {
                if (_data.Length - _next < length) return Fail(reasonWhenShort);
                _last = _data.Substring(_next, length);
                _next += length;
                return true;
            }

            /// <summary>Consumes the digit that starts an optional field, when it is the next one.</summary>
            public bool Field(char id)
            {
                if (_next == _data.Length || _data[_next] != id) return false;
                _next++;
                return true;
            }

            public bool Code(string name, string allowed, string allowedText) =>
                Take(1, "'s " + name + " is missing.")
                && (allowed.Contains(_last) || Fail("'s " + name + " must be " + allowedText + "."));

            /// <summary>A field whose first digit (VLI), plus <paramref name="extra"/>, gives its length.</summary>
            public bool Sized(string name, string allowed, string allowedText, int extra) =>
                Code(name + " VLI", allowed, allowedText)
                && Take(_last[0] - '0' + extra, "'s " + name + " is shorter than what is indicated by its VLI.");

            public bool CompanyPrefix(string name, string allowed, string allowedText)
            {
                // A length digit "9" means that there is no company prefix.
                if (allowed.IndexOf('9') >= 0 && Field('9')) return true;
                if (!Sized(name, allowed, allowedText, 6)) return false;
                Error = Gs1Linters.CompanyPrefix(_last);
                return Error == null;
            }

            public bool OfferCode() => Take(6, "'s Offer Code is shorter than the required six digits.");

            public bool SerialNumber() => Sized("Serial Number", "0123456789", "", 6);

            public bool Purchase(string which) =>
                Sized(which + " purchase Requirement", "12345", "\"1\" to \"5\"", 0)
                && Code(which + " purchase Requirement Code", "012349", "\"0\" to \"4\" or \"9\"")
                && Take(3, "'s " + which + " purchase Family Code is shorter than the required three digits.");

            public bool Date(string name, string preposition, out string date)
            {
                bool valid = Take(6, "'s " + name + " is too short " + preposition + " YYMMDD format.")
                    && (ShortDate(_last, false) == null || Fail("'s " + name + " is invalid."));
                date = _last;
                return valid;
            }

            public bool End() => _next == _data.Length || Fail(" contains excess data after the recognised optional fields.");
        }
    }
}
