using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Resources;

namespace QuietZone
{
    /// <summary>
    /// The text of an error, in the language of the program (<see cref="CultureInfo.CurrentUICulture"/>). This file is compiled into both
    /// packages, and each one has its own texts: Messages.resx in English and Messages.[language].resx for each translation, all inside the
    /// DLL. .NET only looks for translations in other DLLs, so this class chooses the language.
    /// </summary>
    internal sealed class Message
    {
        private const string Resource = "QuietZone.Messages";

        private static readonly ResourceManager English = new ResourceManager(Resource, typeof(Message).Assembly);

        // Null for a language without translation.
        private static readonly ConcurrentDictionary<string, ResourceManager> Translations = new ConcurrentDictionary<string, ResourceManager>();

        private readonly string _name;
        private readonly object[] _values;

        /// <param name="name">The name of the text in the resource files.</param>
        /// <param name="values">The values of {0}, {1}, ... One of them can be another message.</param>
        public Message(string name, params object[] values)
        {
            _name = name;
            _values = values;
            ErrorName = values.OfType<Message>().FirstOrDefault()?.ErrorName ?? name;
        }

        /// <summary>What went wrong, the same in every language: the name of the text, or of the reason that is inside it.</summary>
        public string ErrorName { get; set; }

        /// <summary>The text in the language of this moment.</summary>
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, Find(_name), _values);

        public ArgumentException Argument(string parameter = null, Exception inner = null) => Mark(new ArgumentException(ToString(), parameter, inner));

        public ArgumentOutOfRangeException OutOfRange(string parameter, object value = null) => Mark(new ArgumentOutOfRangeException(parameter, value, ToString()));

        public InvalidOperationException InvalidOperation() => Mark(new InvalidOperationException(ToString()));

        public FormatException Format(Exception inner = null) => Mark(new FormatException(ToString(), inner));

        private T Mark<T>(T exception) where T : Exception
        {
            exception.Data["QuietZone.Error"] = ErrorName;
            return exception;
        }

        /// <summary>The text in the current language, in the one above it ("pt" for "pt-PT"), or in English.</summary>
        private static string Find(string name)
        {
            for (CultureInfo culture = CultureInfo.CurrentUICulture; culture.Name.Length > 0; culture = culture.Parent)
            {
                string text = Translations.GetOrAdd(culture.Name, Open)?.GetString(name, CultureInfo.InvariantCulture);
                if (text != null) return text;
            }
            return English.GetString(name, CultureInfo.InvariantCulture);
        }

        private static ResourceManager Open(string language)
        {
            string resource = Resource + "." + language;
            return typeof(Message).Assembly.GetManifestResourceInfo(resource + ".resources") == null ? null : new ResourceManager(resource, typeof(Message).Assembly);
        }
    }
}
