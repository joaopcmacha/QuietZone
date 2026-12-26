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
    /// A linter receives the text of one component and returns null when it is valid, or the reason.
    /// </summary>
    internal static class Gs1Linters
    {
        private static Message NonDigit => new Message("DigitExpected");
        private static Message NonCset82 => new Message("Cset82Expected");
        private static Message ZeroPrefix => new Message("ZeroPrefix");
        private static Message BadCheckPair => new Message("CheckPairWrong");
        private static Message BadSequence => new Message("SequenceFormat");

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
        private static readonly Dictionary<string, Func<string, Message>> ByName = new Dictionary<string, Func<string, Message>>(StringComparer.Ordinal)
        {
            { "couponcode", CouponCode },
            { "couponposoffer", CouponPositiveOffer },
            { "csum", CheckDigit },
            { "csumalpha", CheckPair },
            { "gcppos1", CompanyPrefix },
            { "gcppos2", data => CompanyPrefix(data.Length == 0 ? data : data.Substring(1)) },
            { "hasnondigit", data => AllDigits(data) ? new Message("NonDigitRequired") : null },
            { "hh", data => TwoDigits(data, 23, "HourTooShort", "HourTooLong", "HourInvalid") },
            { "hhmi", HourMinute },
            { "hyphen", data => data.Length > 0 && data.All(c => c == '-') ? null : new Message("OnlyHyphens") },
            { "iban", Iban },
            { "importeridx", ImporterIndex },
            { "iso3166", data => CountryNumbers.Contains(data) ? null : new Message("CountryNumber") },
            { "iso3166999", data => data == "999" || CountryNumbers.Contains(data) ? null : new Message("CountryNumberOr999") },
            { "iso3166alpha2", data => CountryLetters.Contains(data) ? null : new Message("CountryLetters") },
            { "iso4217", data => Currencies.Contains(data) ? null : new Message("CurrencyNumber") },
            { "iso5218", data => IsOneOf(data, "0129") ? null : new Message("BiologicalSex") },
            { "latitude", data => Coordinate(data, "1800000000", "LatitudeLength", "LatitudeRange") },
            { "longitude", data => Coordinate(data, "3600000000", "LongitudeLength", "LongitudeRange") },
            { "mediatype", MediaType },
            { "mi", data => TwoDigits(data, 59, "MinuteTooShort", "MinuteTooLong", "MinuteInvalid") },
            { "nonzero", data => !AllDigits(data) ? NonDigit : AllZeros(data) ? new Message("NonZeroRequired") : null },
            { "nozeroprefix", data => data.StartsWith("0", StringComparison.Ordinal) ? ZeroPrefix : AllDigits(data) ? null : NonDigit },
            { "packagetype", data => PackageTypes.Contains(data) ? null : new Message("PackageType") },
            { "pcenc", PercentEncoding },
            { "pieceoftotal", PieceOfTotal },
            { "posinseqslash", PositionInSequence },
            { "ss", data => TwoDigits(data, 59, "SecondTooShort", "SecondTooLong", "SecondInvalid") },
            { "winding", data => IsOneOf(data, "019") ? null : new Message("WindingDirection") },
            { "yesno", data => IsOneOf(data, "01") ? null : new Message("ZeroOrOne") },
            { "yymmd0", data => ShortDate(data, true) },
            { "yymmdd", data => ShortDate(data, false) },
            { "yyyymmdd", data => Date(data, false) },
            { "zero", data => data.Length > 0 && AllZeros(data) ? null : new Message("ZeroRequired") }
        };

        /// <returns>The linter, or null when the name is not known.</returns>
        public static Func<string, Message> Find(string name) => ByName.TryGetValue(name, out Func<string, Message> linter) ? linter : null;

        /// <returns>The linter for the characters of a component type: N, X, Y or Z.</returns>
        public static Func<string, Message> CharacterSet(char type)
        {
            switch (type)
            {
                case 'N': return data => AllDigits(data) ? null : NonDigit;
                case 'X': return data => data.All(c => Cset82.IndexOf(c) >= 0) ? null : NonCset82;
                case 'Y': return data => data.All(c => Alphanumeric.IndexOf(c) >= 0 || c == '#' || c == '-' || c == '/') ? null
                    : new Message("Cset39Expected");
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

        private static Message Base64Url(string data)
        {
            string text = data.TrimEnd('=');
            int pads = data.Length - text.Length;
            if (pads > 2 || pads > 0 && data.Length % 4 != 0) return new Message("Cset64Padding");
            if (text.Any(c => Cset64.IndexOf(c) < 0)) return new Message("Cset64Expected");
            int rest = text.Length % 4;
            if (rest == 1) return new Message("Cset64Length");
            // With 2 or 3 characters left, the last one carries 4 or 2 bits that belong to no byte.
            return rest == 0 || (Cset64.IndexOf(text[text.Length - 1]) & (rest == 2 ? 15 : 3)) == 0 ? null
                : new Message("Cset64UnusedBits");
        }

        private static Message CheckDigit(string data)
        {
            if (data.Length == 0) return new Message("CheckDigitTooShort");
            if (!AllDigits(data)) return NonDigit;
            int sum = 0;
            for (int i = 0; i < data.Length; i++) sum += (data[data.Length - 1 - i] - '0') * (i % 2 == 0 ? 1 : 3);
            return sum % 10 == 0 ? null : new Message("CheckDigitWrong");
        }

        private static Message CheckPair(string data)
        {
            int length = data.Length - 2;
            if (length > Primes.Length) return new Message("CheckPairTooLong");
            if (length < 0) return new Message("CheckPairTooShort");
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
        private static Message CompanyPrefix(string data)
        {
            if (data.Length < 4) return new Message("CompanyPrefixTooShort");
            return AllDigits(data.Substring(0, 4)) ? null : new Message("CompanyPrefixInvalid");
        }

        private static Message TwoDigits(string data, int max, string tooShort, string tooLong, string invalid)
        {
            if (data.Length != 2) return new Message(data.Length < 2 ? tooShort : tooLong);
            if (!AllDigits(data)) return NonDigit;
            return Number(data, 0) <= max ? null : new Message(invalid);
        }

        private static Message HourMinute(string data)
        {
            if (data.Length != 4) return data.Length < 4 ? new Message("HourMinuteTooShort") : new Message("HourMinuteTooLong");
            return Find("hh")(data.Substring(0, 2)) ?? Find("mi")(data.Substring(2));
        }

        private static int Number(string data, int start) => (data[start] - '0') * 10 + data[start + 1] - '0';

        // Every year that two digits can mean (1972 to 2071) has the same leap years as 20YY.
        private static Message ShortDate(string data, bool dayZero) => WrongDateLength(data, 6) ?? Date("20" + data, dayZero);

        private static Message WrongDateLength(string data, int length) =>
            data.Length == length ? null : data.Length < length ? new Message("DateTooShort") : new Message("DateTooLong");

        private static Message Date(string data, bool dayZero)
        {
            if (data.Length != 8) return WrongDateLength(data, 8);
            if (!AllDigits(data)) return NonDigit;
            int year = Number(data, 0) * 100 + Number(data, 2), month = Number(data, 4), day = Number(data, 6);
            if (month < 1 || month > 12) return new Message("MonthInvalid");
            // The calendar repeats every 400 years; this keeps year 0000 valid, as in the reference linter.
            return day <= DateTime.DaysInMonth(2000 + year % 400, month) && (day > 0 || dayZero) ? null : new Message("DayInvalid");
        }

        private static Message Iban(string data)
        {
            if (data.Length < 4) return new Message("IbanTooShort");
            if (!CountryLetters.Contains(data.Substring(0, 2))) return new Message("IbanCountry");
            if (data.Length > 34) return new Message("IbanTooLong");
            if (data.Length <= 10) return new Message("IbanTooShort");
            int remainder = 0;
            foreach (char c in data.Substring(4) + data.Substring(0, 4))
            {
                int value = Alphanumeric.IndexOf(c);
                if (value < 0) return new Message("IbanCharacter");
                remainder = (remainder * (value < 10 ? 10 : 100) + value) % 97;
            }
            return remainder == 1 ? null : new Message("IbanCheckWrong");
        }

        private static Message ImporterIndex(string data)
        {
            if (data.Length != 1) return new Message("ImporterIndexLength");
            char c = data[0];
            return IsDigit(c) || c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c == '-' || c == '_' ? null : new Message("ImporterIndexCharacter");
        }

        private static Message Coordinate(string data, string max, string wrongLength, string outOfRange)
        {
            if (data.Length != 10) return new Message(wrongLength);
            if (!AllDigits(data)) return NonDigit;
            return string.CompareOrdinal(data, max) <= 0 ? null : new Message(outOfRange, max);
        }

        /// <summary>AIDC media types assigned by ICCBBA (01 to 10) or left for local use (80 to 99).</summary>
        private static Message MediaType(string data)
        {
            int type = data.Length == 2 && AllDigits(data) ? Number(data, 0) : 0;
            return type >= 1 && type <= 10 || type >= 80 ? null : new Message("MediaType");
        }

        private static Message PercentEncoding(string data)
        {
            for (int i = data.IndexOf('%'); i >= 0; i = data.IndexOf('%', i + 3))
                if (i + 2 >= data.Length || !Uri.IsHexDigit(data[i + 1]) || !Uri.IsHexDigit(data[i + 2]))
                    return new Message("PercentEncoding");
            return null;
        }

        private static Message PieceOfTotal(string data)
        {
            if (!AllDigits(data)) return NonDigit;
            if (data.Length == 0 || data.Length % 2 != 0) return new Message("PieceLength");
            string piece = data.Substring(0, data.Length / 2), total = data.Substring(data.Length / 2);
            if (AllZeros(piece)) return new Message("PieceZero");
            if (AllZeros(total)) return new Message("PieceTotalZero");
            return string.CompareOrdinal(piece, total) <= 0 ? null : new Message("PieceExceedsTotal");
        }

        private static Message PositionInSequence(string data)
        {
            string[] parts = data.Split('/');
            if (parts.Length != 2 || parts.Any(part => part.Length == 0 || !AllDigits(part))) return BadSequence;
            if (parts.Any(part => part[0] == '0')) return ZeroPrefix;
            int longer = parts[0].Length - parts[1].Length;
            return longer < 0 || longer == 0 && string.CompareOrdinal(parts[0], parts[1]) <= 0 ? null : new Message("PositionExceedsEnd");
        }

        /// <summary>North American coupon (AI 8110).</summary>
        private static Message CouponCode(string data)
        {
            if (!AllDigits(data)) return NonDigit;
            var coupon = new CouponReader(data);
            bool valid = coupon.CompanyPrefix("primary GS1 Company Prefix", "0123456")
                && coupon.OfferCode()
                && coupon.Sized("Save Value", "12345", 0)
                && coupon.Purchase("primary")
                && (!coupon.Field('1')
                    || coupon.Code("Additional Purchase Rules Code", "0123")
                    && coupon.Purchase("second")
                    && coupon.CompanyPrefix("second purchase GS1 Company Prefix", "01234569"))
                && (!coupon.Field('2')
                    || coupon.Purchase("third")
                    && coupon.CompanyPrefix("third purchase GS1 Company Prefix", "01234569"));

            string expiration = null, start = null;
            valid = valid
                && (!coupon.Field('3') || coupon.Date("CouponExpirationTooShort", "CouponExpirationInvalid", out expiration))
                && (!coupon.Field('4') || coupon.Date("CouponStartTooShort", "CouponStartInvalid", out start));
            if (valid && expiration != null && start != null && string.CompareOrdinal(start, expiration) > 0)
                return new Message("CouponDatesOrder");

            valid = valid
                && (!coupon.Field('5') || coupon.SerialNumber())
                && (!coupon.Field('6') || coupon.CompanyPrefix("Retailer GCP/GLN", "1234567"))
                && (!coupon.Field('9')
                    || coupon.Code("Save Value Code", "01256")
                    && coupon.Code("Save Value Applies to Item", "012")
                    && coupon.Code("Store Coupon Flag", "0123456789")
                    && coupon.Code("Don't Multiply Flag", "01"))
                && coupon.End();
            return coupon.Error;
        }

        /// <summary>North American positive offer file coupon (AI 8112).</summary>
        private static Message CouponPositiveOffer(string data)
        {
            if (!AllDigits(data)) return NonDigit;
            var coupon = new CouponReader(data);
            bool valid = coupon.Code("Format Code", "01")
                && coupon.Sized("Funder", "0123456", 6)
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

            public Message Error { get; private set; }

            private bool Fail(Message reason)
            {
                Error = reason;
                return false;
            }

            private bool Take(int length, Message reasonWhenShort)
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

            public bool Code(string name, string allowed) =>
                Take(1, new Message("CouponFieldMissing", name))
                && (allowed.Contains(_last) || Fail(WrongDigit(name, allowed)));

            /// <summary>The digits allowed are "0" or "1", a range, a range and one more, or the list of Save Value Code.</summary>
            private static Message WrongDigit(string name, string allowed)
            {
                char first = allowed[0], last = allowed[allowed.Length - 1], beforeLast = allowed[allowed.Length - 2];
                if (allowed.Length == 2) return new Message("CouponFieldEither", name, first, last);
                if (last - first == allowed.Length - 1) return new Message("CouponFieldRange", name, first, last);
                if (beforeLast - first == allowed.Length - 2) return new Message("CouponFieldRangeOr", name, first, beforeLast, last);
                return new Message("CouponSaveValueCode");
            }

            /// <summary>A field whose first digit (VLI), plus <paramref name="extra"/>, gives its length.</summary>
            public bool Sized(string name, string allowed, int extra) =>
                Code(name + " VLI", allowed)
                && Take(_last[0] - '0' + extra, new Message("CouponFieldTooShort", name));

            public bool CompanyPrefix(string name, string allowed)
            {
                // A length digit "9" means that there is no company prefix.
                if (allowed.IndexOf('9') >= 0 && Field('9')) return true;
                if (!Sized(name, allowed, 6)) return false;
                Error = Gs1Linters.CompanyPrefix(_last);
                return Error == null;
            }

            public bool OfferCode() => Take(6, new Message("CouponOfferCode"));

            public bool SerialNumber() => Sized("Serial Number", "0123456789", 6);

            public bool Purchase(string which) =>
                Sized(which + " purchase Requirement", "12345", 0)
                && Code(which + " purchase Requirement Code", "012349")
                && Take(3, new Message("CouponFamilyCode", which));

            public bool Date(string tooShort, string invalid, out string date)
            {
                bool valid = Take(6, new Message(tooShort))
                    && (ShortDate(_last, false) == null || Fail(new Message(invalid)));
                date = _last;
                return valid;
            }

            public bool End() => _next == _data.Length || Fail(new Message("CouponExcessData"));
        }
    }
}
