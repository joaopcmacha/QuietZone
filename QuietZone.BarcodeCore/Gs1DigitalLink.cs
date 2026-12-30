using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace QuietZone
{
    /// <summary>
    /// A GS1 Digital Link URI (GS1 Digital Link Standard 1.1.1): a web address that carries GS1 identifiers, for
    /// example "https://id.gs1.org/01/09506000134352/10/ABC123?17=261231". Build it with the constructor and <see cref="Set"/>,
    /// or read an existing URI with <see cref="Parse"/>; <see cref="ToString"/> gives the URI to put in a QR Code (see
    /// <c>QrCodeBarcode.FromDigitalLink</c>, in the project QuietZone).
    /// Each value is checked as it is set. The rules between AIs need the complete item, so they are checked by
    /// <see cref="ToString"/>, or before that by <see cref="Validate"/>. An <see cref="ArgumentException"/> says what is wrong.
    /// The output always uses numeric AIs and a 14-digit GTIN, with the query sorted by key, as the canonical form asks.
    /// shortcut: compressed URIs are not read or written, because GS1 requires the uncompressed form in QR Codes (CR-002, phase 9).
    /// </summary>
    public sealed class Gs1DigitalLink
    {
        /// <summary>The address of the GS1 resolver, used when no other domain is given.</summary>
        public const string DefaultDomain = "https://id.gs1.org";

        private static readonly string[] ReservedExtensions = { "linkType", "context" };

        // The only short names of AIs that the standard defines for the query (5.9). There, any other one is a free parameter.
        private static readonly string[] QueryNames = { "lot", "exp", "expdt" };

        // Short names, which the GS1 reference engine marks as deprecated. They are only read: the output has the numeric AIs.
        private static readonly Dictionary<string, string> KeyNames = new Dictionary<string, string>
        {
            { "gtin", "01" }, { "itip", "8006" }, { "gmn", "8013" }, { "cpid", "8010" }, { "shipTo", "410" }, { "billTo", "411" },
            { "purchasedFrom", "412" }, { "shipFor", "413" }, { "gln", "414" }, { "payTo", "415" }, { "glnProd", "416" }, { "party", "417" },
            { "gsrnp", "8017" }, { "gsrn", "8018" }, { "gcn", "255" }, { "sscc", "00" }, { "gdti", "253" }, { "ginc", "401" },
            { "gsin", "402" }, { "grai", "8003" }, { "giai", "8004" }
        };

        private static readonly Dictionary<string, string> OtherNames = new Dictionary<string, string>
        {
            { "cpv", "22" }, { "lot", "10" }, { "ser", "21" }, { "cpsn", "8011" }, { "glnx", "254" }, { "srin", "8019" }, { "refno", "8020" },
            { "exp", "17" }, { "expdt", "7003" }
        };

        // Qualifiers and attributes together: which of them go in the path depends on all the AIs present (see PathOrder).
        private readonly SortedDictionary<string, string> _others = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly List<KeyValuePair<string, string>> _extensions = new List<KeyValuePair<string, string>>();
        private string _domain;

        /// <param name="key">The identification key: its AI ("01") or short name ("gtin", "sscc", "gln", ...).</param>
        /// <param name="value">The key value. A GTIN of 8, 12 or 13 digits is padded to 14.</param>
        /// <param name="domain">http or https address up to (not including) the AI path. Default <see cref="DefaultDomain"/>.</param>
        public Gs1DigitalLink(string key, string value, string domain = DefaultDomain)
        {
            KeyAi = Resolve(key, KeyNames);
            KeyValue = CheckedValue(KeyAi, value);
            Domain = domain;
        }

        /// <summary>A link for a GTIN (8, 12, 13 or 14 digits).</summary>
        public static Gs1DigitalLink ForGtin(string gtin, string domain = DefaultDomain) => new Gs1DigitalLink("01", gtin, domain);

        /// <summary>The AI of the identification key, such as "01".</summary>
        public string KeyAi { get; }

        /// <summary>The value of the identification key.</summary>
        public string KeyValue { get; }

        /// <summary>Scheme, host and any fixed path before the AIs, without a trailing slash.</summary>
        /// <exception cref="ArgumentException">Not an http or https address, or it has a space, a backslash, a control character, a query, a fragment or bad percent-encoding.</exception>
        public string Domain
        {
            get => _domain;
            set
            {
                string d = (value ?? "").TrimEnd('/');
                string rest = d.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? d.Substring(8)
                    : d.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? d.Substring(7) : null;
                if (string.IsNullOrEmpty(rest) || rest[0] == '/' || rest.Any(c => c == '?' || c == '#' || c == ' ' || c == '\\' || char.IsControl(c)))
                    throw new Message("DomainInvalid").Argument(nameof(value));
                CheckText(Decode(d, false), nameof(value));
                _domain = d;
            }
        }

        /// <summary>
        /// The rules applied. Use <see cref="Gs1Validation.Relaxed"/> for internal labels: any AI can be the key or a query attribute.
        /// Change it before calling <see cref="Set"/>.
        /// </summary>
        public Gs1Validation Validation { get; set; } = Gs1Validation.All;

        private bool HasUriRules => (Validation & Gs1Validation.UriStructure) != 0;

        /// <summary>
        /// Adds or replaces a key qualifier (cpv/22, lot/10, ser/21, ...) or a data attribute (17 or exp, 15, 3103, ...), by AI or short name.
        /// As in <see cref="Gs1ElementString.Set(string, string)"/>, 3102 replaces 3103, and a GTIN of 8, 12 or 13 digits is filled with zeros to 14.
        /// </summary>
        /// <exception cref="ArgumentException">The AI or its value is not valid, or it cannot be in the URI of this key. The data does not change.</exception>
        public Gs1DigitalLink Set(string ai, string value)
        {
            Put(ai, value);
            ai = Resolve(ai, OtherNames);
            string family = Gs1ElementString.Family(ai);
            foreach (string other in _others.Keys.Where(present => present != ai && Gs1ElementString.Matches(present, family)).ToArray()) _others.Remove(other);
            return this;
        }

        /// <summary>Like <see cref="Set"/>, for data that was read: 3103 stays next to 3102, so that <see cref="Validate"/> can report them.</summary>
        private void Put(string ai, string value)
        {
            ai = Resolve(ai, OtherNames);
            value = CheckedValue(ai, value);
            if (ai == KeyAi) throw new Message("AiIsTheKey", ai).Argument(nameof(ai));
            if (HasUriRules && !IsQualifier(ai) && !Gs1SyntaxDictionary.Find(ai).DigitalLinkAttribute) Fail(NotAllowed(ai));
            _others[ai] = value;
        }

        /// <summary>Checks the complete item with the rules of <see cref="Validation"/>.</summary>
        public Gs1ValidationResult Validate()
        {
            var item = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(KeyAi, KeyValue) };
            item.AddRange(_others);
            var errors = new List<Gs1Error>(Gs1Validator.Validate(item, Validation).Errors);
            if (HasUriRules)
            {
                if (Gs1SyntaxDictionary.Find(KeyAi).KeyQualifiers == null)
                    errors.Add(new Gs1Error(KeyAi, Gs1ErrorCode.UriKey, new Message("NotAUriKey")));
                string[] path = PathOrder();
                errors.AddRange(_others.Keys.Where(ai => !path.Contains(ai) && !Gs1SyntaxDictionary.Find(ai).DigitalLinkAttribute).Select(NotAllowed));
            }
            return new Gs1ValidationResult(errors.AsReadOnly());
        }

        private string[][] QualifierSequences => Gs1SyntaxDictionary.Find(KeyAi).KeyQualifiers ?? new string[0][];

        private bool IsQualifier(string ai) => QualifierSequences.Any(sequence => sequence.Contains(ai));

        /// <summary>
        /// The qualifiers of the key, in order. When the key has alternatives (01 takes "22, 10, 21" or "235"), the one that leaves out
        /// the fewest AIs that cannot go in the query, and then the one with more AIs in the path.
        /// </summary>
        private string[] PathOrder() => QualifierSequences
            .OrderBy(sequence => _others.Keys.Count(ai => !sequence.Contains(ai) && !Gs1SyntaxDictionary.Find(ai).DigitalLinkAttribute))
            .ThenByDescending(sequence => sequence.Count(_others.ContainsKey))
            .FirstOrDefault() ?? new string[0];

        private Gs1Error NotAllowed(string ai) => IsQualifier(ai)
            ? new Gs1Error(ai, Gs1ErrorCode.UriQualifierOrder, new Message("UriQualifierNotAllowed", KeyAi))
            : new Gs1Error(ai, Gs1ErrorCode.UriAttributeNotAllowed, new Message("UriAiNotAllowed", KeyAi));

        /// <summary>
        /// Adds a free query parameter. The name cannot be numeric, nor lot, exp, expdt, linkType or context (5.9.1);
        /// without <see cref="Gs1Validation.UriStructure"/>, linkType and context are accepted.
        /// Emojis are an error. Extensions are not part of the canonical form.
        /// </summary>
        public Gs1DigitalLink SetExtension(string name, string value)
        {
            if (string.IsNullOrEmpty(name) || name.Trim('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Length == 0
                || QueryNames.Contains(name) || HasUriRules && Array.IndexOf(ReservedExtensions, name) >= 0)
                throw new Message("ExtensionName", name).Argument(nameof(name));
            CheckText(name, nameof(name));
            CheckText(value ?? "", nameof(value));
            _extensions.Add(new KeyValuePair<string, string>(name, value ?? ""));
            return this;
        }

        /// <summary>The URI, ready to encode in a QR Code.</summary>
        /// <exception cref="ArgumentException">The item breaks the rules of <see cref="Validation"/>. The message lists all the errors.</exception>
        public override string ToString()
        {
            Validate().ThrowIfInvalid();
            string[] path = PathOrder();
            var sb = new StringBuilder(_domain).Append('/').Append(KeyAi).Append('/').Append(Encode(KeyValue));
            foreach (string ai in path)
                if (_others.TryGetValue(ai, out string value)) sb.Append('/').Append(ai).Append('/').Append(Encode(value));

            char sep = '?';
            foreach (KeyValuePair<string, string> a in _others.Where(e => !path.Contains(e.Key)))
            {
                sb.Append(sep).Append(a.Key).Append('=').Append(Encode(a.Value));
                sep = '&';
            }
            foreach (KeyValuePair<string, string> e in _extensions)
            {
                sb.Append(sep).Append(Encode(e.Key)).Append('=').Append(Encode(e.Value));
                sep = '&';
            }
            return sb.ToString();
        }

        /// <summary>
        /// The same data as an element string: the key, the qualifiers in the order of the path, and the attributes of the query.
        /// The domain and the parameters that are not AIs are left out. The rules between AIs are not checked.
        /// To change a link that was read, change the element string and call <see cref="Gs1ElementString.ToDigitalLink"/>.
        /// </summary>
        public Gs1ElementString ToGs1ElementString()
        {
            string[] path = PathOrder();
            Gs1ElementString elements = new Gs1ElementString().Add(KeyAi, KeyValue);
            foreach (string ai in path.Where(_others.ContainsKey).Concat(_others.Keys.Except(path))) elements.Append(ai, _others[ai]);
            return elements;
        }

        /// <summary>
        /// Reads and validates an existing URI. Short names are accepted (and written back as numeric AIs by ToString).
        /// The path must end with the key followed by its qualifiers in the standard order; a fixed path before the key is kept as part of
        /// the domain. A qualifier in the query is accepted and moves to the path. In the query, the only short names are lot, exp and expdt.
        /// When an AI is repeated, its last value replaces the one before, as in <see cref="Set"/>; the key with two values is an error.
        /// Without <see cref="Gs1Validation.UriStructure"/> the path can have any AIs in any order, and the first one is the key.
        /// </summary>
        /// <exception cref="ArgumentException">The URI is not valid.</exception>
        public static Gs1DigitalLink Parse(string uri, Gs1Validation validation = Gs1Validation.All)
        {
            if (string.IsNullOrEmpty(uri)) throw new Message("UriEmpty").Argument(nameof(uri));
            if (uri.IndexOf('#') >= 0) throw new Message("UriFragment").Argument(nameof(uri));

            int q = uri.IndexOf('?');
            string path = q < 0 ? uri : uri.Substring(0, q);
            string query = q < 0 ? null : uri.Substring(q + 1);

            int schemeEnd = path.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0) throw new Message("UriScheme").Argument(nameof(uri));
            string[] seg = path.Substring(schemeEnd + 3).Split('/');

            int end = seg.Length;
            if (seg[end - 1].Length == 0) end--;   // trailing slash

            // From the end, two by two: the key is the last AI that can be one, as in the GS1 reference engine.
            bool uriRules = (validation & Gs1Validation.UriStructure) != 0;
            int k = 0;
            for (int i = end - 2; i >= 1 && PathAi(seg[i]) != null; i -= 2)
            {
                bool isKey = Gs1SyntaxDictionary.Find(PathAi(seg[i])).KeyQualifiers != null;
                if (isKey || !uriRules) k = i;
                if (isKey && uriRules) break;
            }
            if (k == 0)
                throw (IsPartlyCompressed(seg, end) ? new Message("UriCompressed") : new Message("UriNotDigitalLink")).Argument(nameof(uri));

            string domain = path.Substring(0, schemeEnd + 3) + string.Join("/", seg, 0, k);
            var link = new Gs1DigitalLink(PathAi(seg[k]), Decode(seg[k + 1], false), domain) { Validation = validation };

            var qualifiers = new List<string>();
            for (int i = k + 2; i < end; i += 2)
            {
                string ai = PathAi(seg[i]);
                if (!qualifiers.Contains(ai)) qualifiers.Add(ai);
                link.SetLast(ai, Decode(seg[i + 1], false));
            }
            if (uriRules && qualifiers.Count > 0 && !link.QualifierSequences.Any(sequence => sequence.Where(qualifiers.Contains).SequenceEqual(qualifiers)))
                Fail(new Gs1Error(link.KeyAi, Gs1ErrorCode.UriQualifierOrder, new Message("UriQualifiersOrder", string.Join(", ", qualifiers))));

            foreach (string pair in (query ?? "").Split('&', ';'))
            {
                if (pair.Length == 0) continue;
                int eq = pair.IndexOf('=');
                if (eq <= 0) throw new Message("QueryParameter", pair).Argument(nameof(uri));
                string name = Decode(pair.Substring(0, eq), true), value = Decode(pair.Substring(eq + 1), true);
                if (QueryNames.Contains(name) || Gs1SyntaxDictionary.Find(name) != null) link.SetLast(name, value);
                else link.SetExtension(name, value);
            }
            link.Validate().ThrowIfInvalid();
            return link;
        }

        /// <summary>Like <see cref="Parse"/> without the exception; <paramref name="error"/> says what is wrong.</summary>
        public static bool TryParse(string uri, out Gs1DigitalLink link, out string error, Gs1Validation validation = Gs1Validation.All)
        {
            try
            {
                link = Parse(uri, validation);
                error = null;
                return true;
            }
            catch (ArgumentException ex)
            {
                link = null;
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Like <see cref="Put"/>, but the key can be repeated with the same value.</summary>
        private void SetLast(string ai, string value)
        {
            if (Resolve(ai, OtherNames) == KeyAi) SetOnce(ai, value);
            else Put(ai, value);
        }

        /// <summary>Like <see cref="Put"/>, but an AI that is already present must have the same value.</summary>
        internal void SetOnce(string ai, string value)
        {
            ai = Resolve(ai, OtherNames);
            string present = ai == KeyAi ? KeyValue : _others.TryGetValue(ai, out string other) ? other : null;
            if (present == null) Put(ai, value);
            else if (present != CheckedValue(ai, value)) Fail(new Gs1Error(ai, Gs1ErrorCode.DuplicateAi, new Message("AiRepeated")));
        }

        /// <returns>The AI of a short name, or the same text when it is not one.</returns>
        private static string Resolve(string ai, Dictionary<string, string> names)
            => names.TryGetValue(ai ?? throw new ArgumentNullException(nameof(ai)), out string known) ? known : ai;

        // GS1 Digital Link Standard, 8.7: a key, its value, and one last segment in base64url. A last segment that is an AI has lost its value.
        private static bool IsPartlyCompressed(string[] seg, int end) =>
            end >= 4 && KeyNames.ContainsValue(PathAi(seg[end - 3]) ?? "") && PathAi(seg[end - 1]) == null
            && seg[end - 1].Length > 0 && seg[end - 1].All(c => c >= '0' && c <= '9' || c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c == '-' || c == '_');

        /// <returns>The AI of a path segment, or null when it is not an AI.</returns>
        private static string PathAi(string segment)
        {
            string ai = Resolve(Resolve(segment, KeyNames), OtherNames);
            return Gs1SyntaxDictionary.Find(ai) == null ? null : ai;
        }

        /// <summary>Checks one value (format and content) and fills a shorter GTIN with zeros to 14 digits.</summary>
        private static string CheckedValue(string ai, string value)
        {
            value = Gs1ElementString.FillGtin(ai, value ?? throw new ArgumentNullException(nameof(value)));
            Gs1Validator.Validate(new[] { new KeyValuePair<string, string>(ai, value) }, Gs1Validation.Relaxed).ThrowIfInvalid();
            return value;
        }

        private static void Fail(Gs1Error error) => new Gs1ValidationResult(new[] { error }).ThrowIfInvalid();

        // The characters that Unicode shows as emojis: the blocks U+1F000 to U+1FAFF, the older ones with Emoji_Presentation, and any other one
        // followed by the selector U+FE0F.
        private static readonly Regex Emoji = new Regex(@"\uD83C|\uD83D|\uD83E[\uDC00-\uDEFF]|\uFE0F|[\u231A\u231B\u23E9-\u23EC\u23F0\u23F3\u25FD\u25FE"
            + @"\u2614\u2615\u2648-\u2653\u267F\u2693\u26A1\u26AA\u26AB\u26BD\u26BE\u26C4\u26C5\u26CE\u26D4\u26EA\u26F2\u26F3\u26F5\u26FA\u26FD"
            + @"\u2705\u270A\u270B\u2728\u274C\u274E\u2753-\u2755\u2757\u2795-\u2797\u27B0\u27BF\u2B1B\u2B1C\u2B50\u2B55]");

        // Throws on invalid text, where Encoding.UTF8 would put U+FFFD.
        private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);

        private static void CheckText(string text, string parameter)
        {
            try { StrictUtf8.GetByteCount(text); }
            catch (EncoderFallbackException ex) { throw new Message("HalfCharacter", ex.Index + 1).Argument(parameter, ex); }
            if (Emoji.IsMatch(text))
                throw new Message("Emoji", text).Argument(parameter);
        }

        // Everything but the RFC 3986 unreserved characters is percent-encoded (the standard lists / # % & + , ! ( ) * ' : ; < = > ?).
        private static string Encode(string s)
        {
            var sb = new StringBuilder();
            foreach (byte b in Encoding.UTF8.GetBytes(s))
            {
                char c = (char)b;
                if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '-' || c == '.' || c == '_' || c == '~') sb.Append(c);
                else sb.Append('%').Append(b.ToString("X2"));
            }
            return sb.ToString();
        }

        private static string Decode(string s, bool query)
        {
            var bytes = new List<byte>();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '%')
                {
                    if (i + 2 >= s.Length || !Uri.IsHexDigit(s[i + 1]) || !Uri.IsHexDigit(s[i + 2]))
                        throw new Message("PercentEncodingInUri", s).Argument();
                    bytes.Add(Convert.ToByte(s.Substring(i + 1, 2), 16));
                    i += 2;
                }
                else if (query && c == '+') bytes.Add((byte)' ');
                else
                {
                    int length = char.IsSurrogatePair(s, i) ? 2 : 1; // one character can take two chars
                    if (length == 1 && char.IsSurrogate(c)) throw new Message("HalfCharacter", i + 1).Argument();
                    bytes.AddRange(Encoding.UTF8.GetBytes(s.Substring(i, length)));
                    i += length - 1;
                }
            }
            try { return StrictUtf8.GetString(bytes.ToArray()); }
            catch (DecoderFallbackException ex) { throw new Message("NotUtf8", s).Argument(null, ex); }
        }
    }
}
