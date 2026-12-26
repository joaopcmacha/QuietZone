using System;
using System.Collections.Generic;
using System.Linq;

namespace QuietZone
{
    /// <summary>Checks the element strings (AI and value) of one item against the GS1 Barcode Syntax Dictionary.</summary>
    internal static class Gs1Validator
    {
        public static Gs1ValidationResult Validate(IEnumerable<KeyValuePair<string, string>> elements, Gs1Validation rules = Gs1Validation.All)
        {
            KeyValuePair<string, string>[] item = elements.ToArray();
            var errors = new List<Gs1Error>();
            foreach (KeyValuePair<string, string> element in item) CheckValue(element.Key ?? "", element.Value ?? "", errors);
            if ((rules & Gs1Validation.Associations) != 0) CheckAssociations(item, errors);
            return new Gs1ValidationResult(errors.AsReadOnly());
        }

        private static void CheckValue(string ai, string value, List<Gs1Error> errors)
        {
            Gs1AiDefinition def = Gs1SyntaxDictionary.Find(ai);
            if (def == null)
            {
                errors.Add(new Gs1Error(ai, Gs1ErrorCode.UnknownAi, new Message("UnknownAi")));
                return;
            }

            // The whole length first: a wrong check digit says little about a value that is too long.
            int min = MinLength(def), max = def.Components.Sum(c => c.Max);
            if (value.Length < min || value.Length > max)
            {
                errors.Add(new Gs1Error(ai, Gs1ErrorCode.Length,
                    min == max ? new Message("ValueLength", value.Length, max) : new Message("ValueLengthRange", value.Length, min, max)));
                return;
            }

            int start = 0;
            foreach (Gs1Component component in def.Components)
            {
                int length = Math.Min(component.Max, value.Length - start);
                if (length == 0 && component.Optional) break;
                if (length < component.Min)
                {
                    errors.Add(new Gs1Error(ai, Gs1ErrorCode.Length, new Message("ValueIncomplete")));
                    break;
                }
                CheckComponent(ai, component, value.Substring(start, length), errors);
                start += length;
            }
        }

        /// <summary>Reports only the first problem of the component, as the later linters assume what the earlier ones check.</summary>
        private static void CheckComponent(string ai, Gs1Component component, string data, List<Gs1Error> errors)
        {
            Message reason = Gs1Linters.CharacterSet(component.Type)(data);
            if (reason != null)
            {
                errors.Add(new Gs1Error(ai, Gs1ErrorCode.Character, reason));
                return;
            }
            foreach (string linter in component.Linters)
            {
                // Not in the dictionary; the General Specifications (3.7.45 and 3.7.46) fill the time with nines when there is none.
                if (linter == "hhmi" && data == Gs1TypedValue.NoTime && Gs1TypedValue.AcceptsNoTime(ai)) continue;
                reason = Gs1Linters.Find(linter)(data);
                if (reason == null) continue;
                errors.Add(new Gs1Error(ai, Gs1ErrorCode.Linter, reason, linter));
                return;
            }
        }

        private static void CheckAssociations(KeyValuePair<string, string>[] item, List<Gs1Error> errors)
        {
            string[] present = item.Select(e => e.Key ?? "").Distinct().ToArray();
            foreach (string ai in present)
            {
                // The same AI may come from two barcodes of one item, but always with the same value.
                if (item.Where(e => e.Key == ai).Select(e => e.Value ?? "").Distinct().Count() > 1)
                    errors.Add(new Gs1Error(ai, Gs1ErrorCode.DuplicateAi, new Message("AiRepeated")));

                Gs1AiDefinition def = Gs1SyntaxDictionary.Find(ai);
                if (def == null) continue;

                string[] excluded = present.Where(other => other != ai && def.Excludes.Any(pattern => Matches(other, pattern))).ToArray();
                if (excluded.Length > 0)
                    errors.Add(new Gs1Error(ai, Gs1ErrorCode.Excluded, new Message("AiExcluded", string.Join(", ", excluded))));

                foreach (string[][] alternatives in def.Requires)
                    if (!alternatives.Any(group => group.All(pattern => present.Any(other => Matches(other, pattern)))))
                        errors.Add(new Gs1Error(ai, Gs1ErrorCode.MissingRequired,
                            new Message("AiRequired", Join("ListAlternatives", alternatives.Select(group => Join("ListAnd", group))))));

                // Not in the dictionary; the GS1 reference engine has this rule in code. The serial is what follows the mandatory part.
                if ((ai == "253" || ai == "255" || ai == "8003") && present.Contains("8030")
                    && item.Any(e => e.Key == ai && (e.Value ?? "").Length == MinLength(def)))
                    errors.Add(new Gs1Error(ai, Gs1ErrorCode.MissingRequired, new Message("SerialRequired")));
            }
        }

        /// <summary>The list as text, with the words that the language puts between its items.</summary>
        private static string Join(string name, IEnumerable<string> items) => items.Aggregate((list, item) => new Message(name, list, item).ToString());

        private static int MinLength(Gs1AiDefinition def) => def.Components.Where(c => !c.Optional).Sum(c => c.Min);

        /// <summary>In a pattern such as "31nn", each "n" stands for one digit.</summary>
        private static bool Matches(string ai, string pattern)
        {
            if (ai.Length != pattern.Length) return false;
            for (int i = 0; i < ai.Length; i++)
                if (pattern[i] != 'n' && pattern[i] != ai[i]) return false;
            return true;
        }
    }
}
