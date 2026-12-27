using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>The messages of both packages, in every language. The other tests see them only in English.</summary>
public class MessagesTests
{
    private const string Prefix = "QuietZone.Messages.", Suffix = "resources";

    private static readonly Assembly Core = typeof(Gs1ElementString).Assembly, Images = typeof(LinearBarcode).Assembly;

    public static TheoryData<string> Packages => new() { "QuietZone.BarcodeCore", "QuietZone" };

    private static Assembly Package(string name) => name == "QuietZone" ? Images : Core;

    /// <summary>The folder with the source of a package.</summary>
    private static string Folder(string package)
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "QuietZone.sln"))) root = Path.GetDirectoryName(root);
        return Path.Combine(root, package);
    }

    /// <summary>The texts of each language inside the DLL. The name of English is empty.</summary>
    private static Dictionary<string, Dictionary<string, string>> Languages(Assembly assembly) => assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
        .ToDictionary(name => name.Substring(Prefix.Length, name.Length - Prefix.Length - Suffix.Length).TrimEnd('.'), name =>
        {
            using var reader = new ResourceReader(assembly.GetManifestResourceStream(name));
            return reader.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value);
        });

    private static string[] Parameters(string text) => Regex.Matches(text, @"\{[^}]*\}").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static T In<T>(string language, Func<T> action)
    {
        CultureInfo before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        try { return action(); }
        finally { CultureInfo.CurrentUICulture = before; }
    }

    private static Exception ErrorIn(string language, Action action) => In(language, () => Record.Exception(action));

    [Theory]
    [MemberData(nameof(Packages))]
    public void Every_translation_has_the_names_and_the_parameters_of_English(string package)
    {
        var languages = Languages(Package(package));
        Dictionary<string, string> english = languages[""];
        foreach (var language in languages.Where(l => l.Key != ""))
            foreach (var message in language.Value)
            {
                Assert.True(english.TryGetValue(message.Key, out string text), $"{language.Key}: {message.Key} does not exist in English");
                Assert.True(Parameters(text).SequenceEqual(Parameters(message.Value)), $"{language.Key}: {message.Key} has other parameters");
                Assert.False(string.IsNullOrWhiteSpace(message.Value), $"{language.Key}: {message.Key} is empty");
            }
    }

    [Theory]
    [MemberData(nameof(Packages))]
    public void Portuguese_is_complete(string package)
    {
        var languages = Languages(Package(package));
        Assert.Empty(languages[""].Keys.Except(languages["pt"].Keys));
    }

    // The comment lets a translator see the English text beside the translation. The DLL does not have it, so this reads the source.
    [Theory]
    [MemberData(nameof(Packages))]
    public void Every_translation_has_the_English_text_as_its_comment(string package)
    {
        Dictionary<string, string> english = Languages(Package(package))[""];
        string[] files = Directory.GetFiles(Folder(package), "Messages.*.resx");
        Assert.NotEmpty(files);
        foreach (string file in files)
            Assert.All(XDocument.Load(file).Root.Elements("data"), message =>
            {
                string name = (string)message.Attribute("name");
                Assert.Equal(name + ": " + english[name], name + ": " + (string)message.Element("comment"));
            });
    }

    [Fact]
    public void There_is_no_dll_for_each_language() =>
        Assert.Empty(Directory.GetFiles(AppContext.BaseDirectory, "QuietZone*.resources.dll", SearchOption.AllDirectories));

    // A name that does not exist, or a missing parameter, would only be seen when the error happens.
    [Theory]
    [MemberData(nameof(Packages))]
    public void The_code_uses_every_message_with_its_parameters(string package)
    {
        string code = string.Join("\n", Directory.GetFiles(Folder(package), "*.cs").Select(File.ReadAllText));
        Dictionary<string, string> english = Languages(Package(package))[""];

        MatchCollection uses = Regex.Matches(code, "new Message\\(\"([^\"]*)\"");
        Assert.NotEmpty(uses);
        foreach (Match use in uses)
        {
            string name = use.Groups[1].Value;
            Assert.True(english.TryGetValue(name, out string text), name + " has no text");
            Assert.Equal(name + " " + Parameters(text).Length, name + " " + ArgumentsAfter(code, use.Index + use.Length));
        }
        Assert.All(english, message => Assert.Equal(Enumerable.Range(0, Parameters(message.Value).Length).Select(i => "{" + i + "}"), Parameters(message.Value)));
        Assert.All(english.Keys, name => Assert.Contains("\"" + name + "\"", code));
    }

    /// <summary>The number of commas until the parenthesis that closes, without those of other calls and of texts.</summary>
    private static int ArgumentsAfter(string code, int position)
    {
        int commas = 0, depth = 1;
        string rest = Regex.Replace(code.Substring(position), "\"(\\\\.|[^\"\\\\])*\"|'(\\\\.|[^'\\\\])'", "_");
        foreach (char c in rest)
        {
            if (c == '(' || c == '[' || c == '{') depth++;
            else if (c == ')' || c == ']' || c == '}') depth--;
            else if (c == ',' && depth == 1) commas++;
            if (depth == 0) break;
        }
        return commas;
    }

    [Theory]
    [InlineData("en-US", "AI 01: The numeric check digit is incorrect. (csum)", "The barcode does not fit a TargetWidth of 10: it needs at least ")]
    [InlineData("pt-PT", "AI 01: O dígito de controlo está errado. (csum)", "O código de barras não cabe num TargetWidth de 10: precisa de pelo menos ")]
    [InlineData("pt-BR", "AI 01: O dígito de controlo está errado. (csum)", "O código de barras não cabe num TargetWidth de 10: precisa de pelo menos ")]
    [InlineData("fr-FR", "AI 01: The numeric check digit is incorrect. (csum)", "The barcode does not fit a TargetWidth of 10: it needs at least ")]
    [InlineData("", "AI 01: The numeric check digit is incorrect. (csum)", "The barcode does not fit a TargetWidth of 10: it needs at least ")]
    public void Message_is_in_the_language_of_the_program(string language, string core, string images)
    {
        Gs1Error error = In(language, () => new Gs1ElementString().Add("01", "09506000134353").Validate().Errors.Single());
        Assert.Equal(core, error.Message);
        Assert.Equal(Gs1ErrorCode.Linter, error.Code);

        var barcode = new LinearBarcode("ABC", Symbology.Code128BAC);
        barcode.Encoder.TargetWidth = 10;
        Assert.StartsWith(images, Assert.IsType<InvalidOperationException>(ErrorIn(language, () => _ = barcode.Image)).Message);
    }

    // The name does not depend on the language, so a program can use it.
    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-PT")]
    public void Exceptions_have_the_name_of_the_message(string language)
    {
        var gs1 = new Gs1ElementString();
        // When the message has the reason inside it, the name is the one of the (first) reason.
        Check<ArgumentException>("CheckDigitWrong", null, () => new Gs1ElementString().Add("01", "09506000134353").Add("9999", "1").Validate().ThrowIfInvalid());
        Check<ArgumentException>("CheckDigitWrong", null, () => BarcodeReading.Parse("5901234123450", BarcodeType.Ean13));
        Check<ArgumentException>("UnknownAi", null, () => Gs1DigitalLink.ForGtin("09506000134352").Set("9999", "1"));
        Check<ArgumentException>("ElementStringEmpty", "text", () => Gs1ElementString.Parse(""));
        Check<ArgumentOutOfRangeException>("DecimalPlacesOutOfRange", "decimals", () => gs1.SetDecimal(Gs1Ai.NetWeightKg, 1m, 10));
        Check<ArgumentException>("NoGs1Equivalent", null, () => BarcodeReading.Parse("ABC", BarcodeType.Code128).ToGs1ElementString());

        Check<ArgumentOutOfRangeException>("UnknownSymbology", "symbology", () => _ = new LinearBarcode("1", (Symbology)99));
        Check<InvalidOperationException>("NoValue", null, () => _ = new LinearBarcode("", Symbology.Code39).Image);
        Check<InvalidOperationException>("QrDataTooLong", null, () => _ = new QrCodeBarcode(new string('a', 5000)).Image);
        Check<ArgumentException>("CheckDigitWrong", null, () => _ = new LinearBarcode("(01)09506000134353", Symbology.GS1128).ZplEncode);

        void Check<T>(string name, string parameter, Action action) where T : Exception
        {
            Exception error = ErrorIn(language, action);
            Assert.Equal(name, Assert.IsType<T>(error).Data["QuietZone.Error"]);
            Assert.Equal(parameter, (error as ArgumentException)?.ParamName);
        }
    }

    // The reading keeps the reason, but the language is the one of the moment of the error.
    [Fact]
    public void Reason_that_a_reading_keeps_is_in_the_language_of_the_error()
    {
        BarcodeReading reading = BarcodeReading.Parse("ABC", BarcodeType.Code128);

        Assert.Equal("A Code128 has no GS1 equivalent.", ErrorIn("en-US", () => reading.ToGs1ElementString()).Message);
        Assert.Equal("Um Code128 não tem equivalente GS1.", ErrorIn("pt-PT", () => reading.ToGs1ElementString()).Message);

        reading = In("en-US", () => BarcodeReading.Parse("https://example.com/01/09506000134353", BarcodeType.QrCode));
        Exception error = ErrorIn("pt-PT", () => reading.ToGs1ElementString());
        Assert.StartsWith("Os dados não têm equivalente GS1. ", error.Message);
        Assert.Contains("O dígito de controlo está errado.", error.Message);
        Assert.Equal("DataWithoutGs1Equivalent", error.Data["QuietZone.Error"]);

        error = ErrorIn("pt-PT", () => BarcodeReading.Parse("ABC", BarcodeType.QrCode).ToGs1ElementString());
        Assert.Equal("Os dados não têm equivalente GS1: o código não está marcado como GS1 e o texto não é um GS1 Digital Link.", error.Message);
        Assert.Equal("NotMarkedAsGs1", error.Data["QuietZone.Error"]);
    }

    [Fact]
    public void Lists_have_the_words_of_the_language()
    {
        Gs1ValidationResult result = In("pt-PT", () => new Gs1ElementString().Add("250", "X").Validate());

        Assert.Equal("AI 250: Este AI tem de ser usado em conjunto com 01 e 21, ou 03 e 21, ou 8006 e 21.", result.Errors.Single().Message);
    }

    // The other tests of this class set the language. This one shows that new threads also have English.
    [Fact]
    public void Tests_run_in_English()
    {
        string name = null;
        var thread = new Thread(() => name = CultureInfo.CurrentUICulture.Name);
        thread.Start();
        thread.Join();

        Assert.Equal("en-US", name);
        Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
    }
}
