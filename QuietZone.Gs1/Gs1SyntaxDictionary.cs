using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace QuietZone
{
    /// <summary>One part of an AI value, for example "N13,csum,gcppos1" or "[X..17]".</summary>
    internal sealed class Gs1Component
    {
        /// <summary>N = digits, X = 82-character set, Y = 39-character set, Z = base64url.</summary>
        public char Type;
        public int Min;
        public int Max;
        public bool Optional;
        public string[] Linters;
    }

    /// <summary>One Application Identifier as the GS1 Barcode Syntax Dictionary defines it.</summary>
    internal sealed class Gs1AiDefinition
    {
        public string Ai;
        public string Title;
        /// <summary>Flag "*": predefined length, so no FNC1 separator is needed after the value.</summary>
        public bool FixedLength;
        /// <summary>Flag "?": allowed as a data attribute in the query of a GS1 Digital Link URI.</summary>
        public bool DigitalLinkAttribute;
        public Gs1Component[] Components;
        /// <summary>
        /// One entry per "req" attribute, and all of them must hold. Each entry lists alternatives, and each alternative
        /// lists the AIs or patterns (such as "35nn") that must all be present: "01+21,02" = { { 01, 21 }, { 02 } }.
        /// </summary>
        public string[][][] Requires;
        /// <summary>AIs or patterns that must not be present.</summary>
        public string[] Excludes;
        /// <summary>
        /// Null when the AI is not a Digital Link primary key; otherwise the alternative qualifier sequences, in order:
        /// "22,10,21|235" = { { 22, 10, 21 }, { 235 } }. Empty when the key takes no qualifiers.
        /// </summary>
        public string[][] KeyQualifiers;
    }

    /// <summary>
    /// The GS1 Barcode Syntax Dictionary, embedded unchanged from github.com/gs1/gs1-syntax-dictionary, commit
    /// d8d212a56f1c11d50fdd1a43ed6bb5176f64554e (2026-12-16). To update it, replace gs1-syntax-dictionary.txt and run the tests.
    /// </summary>
    internal static class Gs1SyntaxDictionary
    {
        private static readonly Regex ComponentPattern = new Regex(@"^(?:([NXYZ])(\.\.)?([0-9]+)|\[([NXYZ])(\.\.)?([0-9]+)\])((?:,[a-z0-9]+)*)$", RegexOptions.CultureInvariant);

        private static readonly Dictionary<string, Gs1AiDefinition> ByAi = Load();

        public static IEnumerable<Gs1AiDefinition> All => ByAi.Values;

        /// <returns>The definition, or null when the AI does not exist.</returns>
        public static Gs1AiDefinition Find(string ai) => ByAi.TryGetValue(ai, out Gs1AiDefinition def) ? def : null;

        private static Dictionary<string, Gs1AiDefinition> Load()
        {
            using (Stream stream = typeof(Gs1SyntaxDictionary).Assembly.GetManifestResourceStream("QuietZone.gs1-syntax-dictionary.txt"))
            using (var reader = new StreamReader(stream))
                return Parse(reader);
        }

        /// <summary>
        /// Reads the dictionary format and expands AI ranges. Anything it does not understand throws a FormatException,
        /// so a new dictionary version cannot lose a rule silently.
        /// </summary>
        internal static Dictionary<string, Gs1AiDefinition> Parse(TextReader reader)
        {
            var result = new Dictionary<string, Gs1AiDefinition>(StringComparer.Ordinal);
            string line;
            for (int number = 1; (line = reader.ReadLine()) != null; number++)
            {
                if (line.Trim().Length == 0 || line[0] == '#') continue;
                try
                {
                    foreach (Gs1AiDefinition def in ParseEntry(line)) result.Add(def.Ai, def);
                }
                catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
                {
                    throw new FormatException("GS1 syntax dictionary, line " + number + ": " + ex.Message, ex);
                }
            }
            return result;
        }

        private static IEnumerable<Gs1AiDefinition> ParseEntry(string line)
        {
            int hash = line.IndexOf('#');
            string title = hash < 0 ? "" : line.Substring(hash + 1).Trim();
            string[] tokens = (hash < 0 ? line : line.Substring(0, hash)).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            int next = 1;
            string flags = "";
            if (tokens.Length > 1 && !char.IsLetter(tokens[1][0]) && tokens[1][0] != '[') flags = tokens[next++];
            if (flags.Trim('*', '?').Length > 0) throw new FormatException("unknown flag in '" + flags + "'.");

            var components = new List<Gs1Component>();
            Match match;
            while (next < tokens.Length && (match = ComponentPattern.Match(tokens[next])).Success)
            {
                Gs1Component component = ToComponent(match);
                if (components.Count > 0)
                {
                    Gs1Component previous = components[components.Count - 1];
                    if (previous.Min != previous.Max) throw new FormatException("only the last component can vary in length.");
                    if (previous.Optional && !component.Optional) throw new FormatException("a mandatory component follows an optional one.");
                }
                components.Add(component);
                next++;
            }
            if (components.Count == 0) throw new FormatException("no component specification.");

            var requires = new List<string[][]>();
            var excludes = new List<string>();
            string[][] keyQualifiers = null;
            for (; next < tokens.Length; next++)
            {
                string[] pair = tokens[next].Split(new[] { '=' }, 2);
                if (pair[0] == "dlpkey" && keyQualifiers == null)
                    keyQualifiers = pair.Length == 1 ? new string[0][] : pair[1].Split('|').Select(sequence => sequence.Split(',')).ToArray();
                else if (pair[0] == "req" && pair.Length == 2) requires.Add(pair[1].Split(',').Select(group => group.Split('+')).ToArray());
                else if (pair[0] == "ex" && pair.Length == 2) excludes.AddRange(pair[1].Split(','));
                else throw new FormatException("'" + tokens[next] + "' is not a known component or attribute.");
            }

            foreach (string ai in ExpandRange(tokens[0]))
                yield return new Gs1AiDefinition
                {
                    Ai = ai,
                    Title = title,
                    FixedLength = flags.IndexOf('*') >= 0,
                    DigitalLinkAttribute = flags.IndexOf('?') >= 0,
                    Components = components.ToArray(),
                    Requires = requires.ToArray(),
                    Excludes = excludes.ToArray(),
                    KeyQualifiers = keyQualifiers
                };
        }

        private static Gs1Component ToComponent(Match match)
        {
            bool optional = match.Groups[4].Success;
            int offset = optional ? 3 : 0;
            int max = int.Parse(match.Groups[3 + offset].Value, CultureInfo.InvariantCulture);
            string[] linters = match.Groups[7].Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            string unknown = linters.FirstOrDefault(name => Gs1Linters.Find(name) == null);
            if (unknown != null) throw new FormatException("linter '" + unknown + "' is not implemented.");
            return new Gs1Component
            {
                Type = match.Groups[1 + offset].Value[0],
                Min = match.Groups[2 + offset].Success ? 1 : max,
                Max = max,
                Optional = optional,
                Linters = linters
            };
        }

        /// <summary>"3100-3105" gives the six AIs; a single AI gives itself.</summary>
        private static IEnumerable<string> ExpandRange(string ais)
        {
            Match match = Regex.Match(ais, "^([0-9]{2,4})(?:-([0-9]{2,4}))?$");
            string first = match.Groups[1].Value, last = match.Groups[2].Success ? match.Groups[2].Value : first;
            if (!match.Success || first.Length != last.Length || string.CompareOrdinal(first, last) > 0)
                throw new FormatException("'" + ais + "' is not an AI or a range of AIs.");
            for (int ai = int.Parse(first, CultureInfo.InvariantCulture); ai <= int.Parse(last, CultureInfo.InvariantCulture); ai++)
                yield return ai.ToString("D" + first.Length, CultureInfo.InvariantCulture);
        }
    }
}
