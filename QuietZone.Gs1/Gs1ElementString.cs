using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace QuietZone
{
    /// <summary>
    /// The GS1 element strings of one item: a list of Application Identifiers (AI) and values, for example
    /// "(01)09506000134352(10)ABC123(17)261231". Build it with <see cref="Add"/> or read it with <see cref="Parse"/>, check it
    /// with <see cref="Validate"/>, and encode it with <c>QrCodeBarcode.FromElementString</c> (project QuietZone).
    /// </summary>
    public sealed class Gs1ElementString
    {
        /// <summary>Separates a value of variable length from the next AI in raw data (it stands for FNC1).</summary>
        public const char Gs = (char)29;

        private readonly List<KeyValuePair<string, string>> _elements = new List<KeyValuePair<string, string>>();

        /// <summary>The AIs and their values, in the order of the data.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Elements => _elements.AsReadOnly();

        /// <summary>Adds an AI and its value at the end. Nothing is checked until <see cref="Validate"/> or the encoding.</summary>
        public Gs1ElementString Add(string ai, string value)
        {
            _elements.Add(new KeyValuePair<string, string>(ai ?? throw new ArgumentNullException(nameof(ai)), value ?? throw new ArgumentNullException(nameof(value))));
            return this;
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
            if (raw.Length == 0) throw new ArgumentException("The GS1 element string is empty.", nameof(text));
            return text[0] == '(' ? ParseParentheses(text) : ParseRaw(raw);
        }

        private static Gs1ElementString ParseParentheses(string text)
        {
            var result = new Gs1ElementString();
            for (int i = 0; i < text.Length;)
            {
                int close = text.IndexOf(')', i);
                string ai = close < 0 ? text.Substring(i + 1) : text.Substring(i + 1, close - i - 1);
                if (close < 0 || ai.Length < 2 || ai.Length > 4 || ai.Any(c => c < '0' || c > '9'))
                    throw new ArgumentException("'(" + ai + "' is not an AI in parentheses. Write a parenthesis that belongs to a value as \"\\(\".", nameof(text));

                var value = new StringBuilder();
                for (i = close + 1; i < text.Length && text[i] != '('; i++)
                {
                    if (text[i] == '\\' && i + 1 < text.Length && text[i + 1] == '(') i++;
                    value.Append(text[i]);
                }
                result.Add(ai, value.ToString());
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
                    throw new ArgumentException("There is no GS1 AI at position " + (i + 1) + " of the data: '" + text.Substring(i, Math.Min(4, text.Length - i)) + "'.", nameof(text));

                i += def.Ai.Length;
                int end = text.IndexOf(Gs, i);
                if (end < 0) end = text.Length;
                if (def.FixedLength) end = Math.Min(end, i + def.Components.Sum(c => c.Max));
                result.Add(def.Ai, text.Substring(i, end - i));
                // A GS after a value of predefined length is not needed, but it is allowed.
                i = end < text.Length && text[end] == Gs ? end + 1 : end;
            }
            return result;
        }

        /// <summary>
        /// Checks a text with or without parentheses and returns the raw data to encode. Raw data is returned as it is, without the GS at
        /// the start and at the end. The format and the content of each AI are checked with any <paramref name="rules"/>.
        /// </summary>
        /// <exception cref="ArgumentException">The text is null or empty, cannot be split into AIs and values, or the data is not valid.</exception>
        public static string ToValidData(string text, Gs1Validation rules)
        {
            Gs1ElementString elements = Parse(text);
            elements.Validate(rules).ThrowIfInvalid();
            return text[0] == '(' ? elements.ToFnc1String() : text.Trim(Gs);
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
            if (_elements.Count == 0) throw new ArgumentException("The GS1 element string is empty.");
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
