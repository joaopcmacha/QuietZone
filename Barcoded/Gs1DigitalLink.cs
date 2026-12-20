using System;
using System.Collections.Generic;
using System.Text;

namespace Barcoded
{
    /// <summary>
    /// A GS1 Digital Link URI (GS1 Digital Link Standard 1.1.1): a web address that carries GS1 identifiers, for
    /// example "https://id.gs1.org/01/09506000134352/10/ABC123?17=261231". Everything is validated as it is set
    /// (lengths, characters, check digits, qualifier order, dates) and an <see cref="ArgumentException"/> says what is wrong.
    /// Build it with the constructor and <see cref="Set"/>, or read an existing URI with <see cref="Parse"/>;
    /// <see cref="ToString"/> gives the URI to put in a QR Code (see <see cref="QrCodeBarcode.FromDigitalLink(Gs1DigitalLink, QrErrorCorrection)"/>).
    /// The output always uses numeric AIs and a 14-digit GTIN, with the query sorted by key, as the canonical form asks.
    /// shortcut: the AI combination rules of the GS1 General Specifications (4.14) and compressed URIs are not checked.
    /// </summary>
    public sealed class Gs1DigitalLink
    {
        public const string DefaultDomain = "https://id.gs1.org";

        private static readonly string[] ReservedExtensions = { "lot", "exp", "expdt", "linkType", "context" };

        private readonly Gs1Ai _key;
        private readonly Dictionary<string, string> _qualifiers = new Dictionary<string, string>();
        private readonly SortedDictionary<string, string> _attributes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        private readonly List<KeyValuePair<string, string>> _extensions = new List<KeyValuePair<string, string>>();
        private string _domain;

        /// <param name="key">The identification key: its AI ("01") or short name ("gtin"). Keys: gtin, itip, gmn, cpid, shipTo, billTo, purchasedFrom, shipFor, gln, payTo, glnProd, party, gsrnp, gsrn, gcn, sscc, gdti, ginc, gsin, grai, giai.</param>
        /// <param name="value">The key value. A GTIN of 8, 12 or 13 digits is padded to 14.</param>
        /// <param name="domain">http or https address up to (not including) the AI path. Default <see cref="DefaultDomain"/>.</param>
        public Gs1DigitalLink(string key, string value, string domain = DefaultDomain)
        {
            _key = Gs1AiRegistry.Find(key ?? "", Gs1AiRole.Key);
            if (_key == null) throw new ArgumentException("'" + key + "' is not a supported GS1 key.", nameof(key));
            Check(_key, value);
            KeyValue = _key.Ai == "01" ? value.PadLeft(14, '0') : value;
            Domain = domain;
        }

        /// <summary>A link for a GTIN (8, 12, 13 or 14 digits).</summary>
        public static Gs1DigitalLink ForGtin(string gtin, string domain = DefaultDomain) => new Gs1DigitalLink("01", gtin, domain);

        public string KeyAi => _key.Ai;

        public string KeyValue { get; }

        /// <summary>Scheme, host and any fixed path before the AIs, without a trailing slash.</summary>
        public string Domain
        {
            get => _domain;
            set
            {
                string d = (value ?? "").TrimEnd('/');
                string rest = d.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? d.Substring(8)
                    : d.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? d.Substring(7) : null;
                if (string.IsNullOrEmpty(rest) || rest[0] == '/' || rest.IndexOfAny(new[] { '?', '#', ' ' }) >= 0)
                    throw new ArgumentException("Domain must be an http or https address without query or fragment, for example https://id.gs1.org.", nameof(value));
                _domain = d;
            }
        }

        /// <summary>
        /// Adds or replaces a key qualifier (cpv/22, lot/10, ser/21, ...) or a data attribute (17 or exp, 15, 3103, ...), by AI or short name.
        /// </summary>
        public Gs1DigitalLink Set(string ai, string value)
        {
            Gs1Ai def = Gs1AiRegistry.Find(ai ?? "", Gs1AiRole.Qualifier);
            if (def != null)
            {
                if (Array.IndexOf(_key.Qualifiers, def.Ai) < 0)
                    throw new ArgumentException("AI " + def.Ai + " (" + def.Name + ") cannot qualify key " + _key.Ai + " (" + _key.Name + ").", nameof(ai));
                Check(def, value);
                _qualifiers[def.Ai] = value;
                return this;
            }

            def = Gs1AiRegistry.Find(ai ?? "", Gs1AiRole.Attribute);
            if (def == null) throw new ArgumentException("AI '" + ai + "' is not a supported data attribute.", nameof(ai));
            Check(def, value);
            _attributes[def.Ai] = value;
            return this;
        }

        /// <summary>
        /// Adds a free query parameter. The name cannot be numeric, nor lot, exp, expdt, linkType or context (5.9.1).
        /// Extensions are not part of the canonical form.
        /// </summary>
        public Gs1DigitalLink SetExtension(string name, string value)
        {
            if (string.IsNullOrEmpty(name) || name.Trim('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').Length == 0
                || Array.IndexOf(ReservedExtensions, name) >= 0)
                throw new ArgumentException("'" + name + "' cannot be used as an extension parameter name.", nameof(name));
            _extensions.Add(new KeyValuePair<string, string>(name, value ?? ""));
            return this;
        }

        /// <summary>The URI, ready to encode in a QR Code.</summary>
        public override string ToString()
        {
            var sb = new StringBuilder(_domain).Append('/').Append(_key.Ai).Append('/').Append(Encode(KeyValue));
            foreach (string q in _key.Qualifiers)
                if (_qualifiers.TryGetValue(q, out string v)) sb.Append('/').Append(q).Append('/').Append(Encode(v));

            char sep = '?';
            foreach (KeyValuePair<string, string> a in _attributes)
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
        /// Reads and validates an existing URI. Short names are accepted (and written back as numeric AIs by ToString).
        /// The path must be the key followed by its qualifiers in the standard order; a fixed path before the key is kept as part of the domain.
        /// </summary>
        public static Gs1DigitalLink Parse(string uri)
        {
            if (string.IsNullOrEmpty(uri)) throw new ArgumentException("URI is empty.", nameof(uri));
            if (uri.IndexOf('#') >= 0) throw new ArgumentException("A GS1 Digital Link URI for a QR Code has no fragment.", nameof(uri));

            int q = uri.IndexOf('?');
            string path = q < 0 ? uri : uri.Substring(0, q);
            string query = q < 0 ? null : uri.Substring(q + 1);

            int schemeEnd = path.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0) throw new ArgumentException("URI must start with http:// or https://.", nameof(uri));
            string[] seg = path.Substring(schemeEnd + 3).Split('/');

            int k = 1;
            while (k < seg.Length - 1 && Gs1AiRegistry.Find(seg[k], Gs1AiRole.Key) == null) k++;
            if (k >= seg.Length - 1) throw new ArgumentException("No GS1 key and value found in the URI path.", nameof(uri));

            string domain = path.Substring(0, schemeEnd + 3) + string.Join("/", seg, 0, k);
            var link = new Gs1DigitalLink(seg[k], Decode(seg[k + 1], false), domain);

            int lastRank = -1;
            for (int i = k + 2; i < seg.Length; i += 2)
            {
                if (i == seg.Length - 1 && seg[i].Length == 0) break;   // trailing slash
                if (i + 1 >= seg.Length) throw new ArgumentException("AI '" + seg[i] + "' has no value in the URI path.", nameof(uri));
                Gs1Ai qualifier = Gs1AiRegistry.Find(seg[i], Gs1AiRole.Qualifier);
                int rank = qualifier == null ? -1 : Array.IndexOf(link._key.Qualifiers, qualifier.Ai);
                if (rank < 0) throw new ArgumentException("'" + seg[i] + "' is not a valid qualifier of key " + link._key.Ai + " here.", nameof(uri));
                if (rank <= lastRank) throw new ArgumentException("Qualifiers are out of order or repeated at '" + seg[i] + "'.", nameof(uri));
                lastRank = rank;
                link.Set(qualifier.Ai, Decode(seg[i + 1], false));
            }

            if (!string.IsNullOrEmpty(query))
                foreach (string pair in query.Split('&', ';'))
                {
                    int eq = pair.IndexOf('=');
                    if (eq <= 0) throw new ArgumentException("Query parameter '" + pair + "' is not name=value.", nameof(uri));
                    string name = Decode(pair.Substring(0, eq), true), value = Decode(pair.Substring(eq + 1), true);
                    if (Gs1AiRegistry.Find(name, Gs1AiRole.Attribute) != null || Gs1AiRegistry.Find(name, Gs1AiRole.Qualifier) != null) link.Set(name, value);
                    else link.SetExtension(name, value);
                }
            return link;
        }

        /// <summary>Like <see cref="Parse"/> without the exception; <paramref name="error"/> says what is wrong.</summary>
        public static bool TryParse(string uri, out Gs1DigitalLink link, out string error)
        {
            try
            {
                link = Parse(uri);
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

        private static void Check(Gs1Ai def, string value)
        {
            string error = def.Validate(value);
            if (error != null)
                throw new ArgumentException("AI " + def.Ai + (def.Name == null ? "" : " (" + def.Name + ")") + ": " + error + ".", "value");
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
                        throw new ArgumentException("Bad percent-encoding in '" + s + "'.");
                    bytes.Add(Convert.ToByte(s.Substring(i + 1, 2), 16));
                    i += 2;
                }
                else if (query && c == '+') bytes.Add((byte)' ');
                else bytes.AddRange(Encoding.UTF8.GetBytes(c.ToString()));
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
    }
}
