using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Windows.Markup;

namespace QuietZone.TestApp
{
    // The texts of the window in the language of the program. The English text is the name in Texts.pt.resx; one without translation stays in English.
    internal static class Translation
    {
        // Every Texts.pt.resx of the project: optional tabs have their own.
        private static readonly ResourceManager[] Portuguese = Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(n => n.EndsWith(".Texts.pt.resources", StringComparison.Ordinal))
            .Select(n => new ResourceManager(n.Substring(0, n.Length - ".resources".Length), Assembly.GetExecutingAssembly())).ToArray();

        public static string T(string english, params object[] values)
        {
            string text = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt"
                ? Portuguese.Select(r => r.GetString(english, CultureInfo.InvariantCulture)).FirstOrDefault(t => t != null) ?? english
                : english;
            return values.Length == 0 ? text : string.Format(text, values);
        }
    }

    // In XAML: Text="{local:Translate 'Format'}"
    public sealed class TranslateExtension : MarkupExtension
    {
        private readonly string _english;

        public TranslateExtension(string english) => _english = english;

        public override object ProvideValue(IServiceProvider serviceProvider) => Translation.T(_english);
    }
}
