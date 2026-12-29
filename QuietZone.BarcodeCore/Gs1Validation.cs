using System;
using System.Collections.Generic;
using System.Linq;

namespace QuietZone
{
    /// <summary>Which GS1 rules are applied. The format and the content of each AI are always checked, even when their flags are missing.</summary>
    [Flags]
    public enum Gs1Validation
    {
        /// <summary>Known AI, length and character set of its value. Always applied.</summary>
        Format = 1,
        /// <summary>Content of the value: check digits, dates, country codes, ... Always applied.</summary>
        Linters = 2,
        /// <summary>Rules between the AIs of one item: AIs that need or exclude others, and one value for each AI.</summary>
        Associations = 4,
        /// <summary>GS1 Digital Link only: which AIs can be the key, its qualifiers (and their order) and the query attributes.</summary>
        UriStructure = 8,
        /// <summary>
        /// Not a rule: a barcode has the AIs in the order given. Without it, they are encoded in the order that GS1 recommends: AI 235 and
        /// 01 first, then 00, 02 and 03, then the others of predefined length, such as 17, and the rest at the end, such as 10.
        /// </summary>
        IgnoreOrder = 16,
        /// <summary>Every rule. The AIs are encoded in the order that GS1 recommends; add <see cref="IgnoreOrder"/> to keep the order given.</summary>
        All = Format | Linters | Associations | UriStructure,
        /// <summary>For internal labels: only the format and the content of each AI, in the order given.</summary>
        Relaxed = Format | Linters | IgnoreOrder
    }

    /// <summary>What is wrong with the data.</summary>
    public enum Gs1ErrorCode
    {
        /// <summary>The AI does not exist.</summary>
        UnknownAi,
        /// <summary>The value is too short, too long, or ends in the middle of one of its parts.</summary>
        Length,
        /// <summary>The value has a character that the AI does not allow.</summary>
        Character,
        /// <summary>The content breaks a rule, such as the check digit. The message ends with the name of the rule in the GS1 dictionary.</summary>
        Linter,
        /// <summary>The AI needs another one that is not present.</summary>
        MissingRequired,
        /// <summary>The AI cannot be used together with another one that is present.</summary>
        Excluded,
        /// <summary>The AI is repeated with different values.</summary>
        DuplicateAi,
        /// <summary>The AI cannot be the key of a GS1 Digital Link URI.</summary>
        UriKey,
        /// <summary>The AI is a qualifier of the key, but not together with the others or not in this order.</summary>
        UriQualifierOrder,
        /// <summary>The AI cannot be used in the URI of this key.</summary>
        UriAttributeNotAllowed
    }

    /// <summary>One problem found in the data.</summary>
    public sealed class Gs1Error
    {
        internal Gs1Error(string ai, Gs1ErrorCode code, Message reason, string rule = null)
        {
            Ai = ai;
            Code = code;
            Name = reason.ErrorName;
            Message = (rule == null ? new Message("Gs1Error", ai, reason) : new Message("Gs1ErrorWithRule", ai, reason, rule)).ToString();
        }

        /// <summary>The AI with the problem.</summary>
        public string Ai { get; }

        /// <summary>The kind of problem.</summary>
        public Gs1ErrorCode Code { get; }

        /// <summary>The name of the reason in the resource files, the same in every language.</summary>
        internal string Name { get; }

        /// <summary>What is wrong, starting with the AI, in the language of the program (CurrentUICulture). Use <see cref="Code"/> in code.</summary>
        public string Message { get; }

        /// <summary>The same as <see cref="Message"/>.</summary>
        public override string ToString() => Message;
    }

    /// <summary>The result of checking the data.</summary>
    public sealed class Gs1ValidationResult
    {
        internal Gs1ValidationResult(IReadOnlyList<Gs1Error> errors) => Errors = errors;

        /// <summary>Whether no problem was found.</summary>
        public bool IsValid => Errors.Count == 0;

        /// <summary>Every problem found, those of the values first, in the order of the data. Empty when the data is valid.</summary>
        public IReadOnlyList<Gs1Error> Errors { get; }

        /// <exception cref="ArgumentException">The data is not valid. The message lists all the errors.</exception>
        public void ThrowIfInvalid()
        {
            if (!IsValid) throw new Message("InvalidGs1Data", string.Join(" ", Errors.Select(e => e.Message))) { ErrorName = Errors[0].Name }.Argument();
        }
    }
}
