using System.Globalization;
using System.Text.RegularExpressions;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>Linters GS1: os testes unitarios da implementacao de referencia em C, com a mensagem exata.</summary>
public class Gs1LintersTests
{
    private static readonly string[][] Vectors = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Resources", "gs1-linter-vectors.tsv"))
        .Skip(2)
        .Select(line => line.Split('\t'))
        .ToArray();

    private static readonly Dictionary<string, char> CharacterSets = new() { ["csetnumeric"] = 'N', ["cset82"] = 'X', ["cset39"] = 'Y', ["cset64"] = 'Z' };

    [Fact]
    public void Every_linter_of_the_dictionary_has_valid_and_invalid_vectors()
    {
        string[] used = Gs1SyntaxDictionary.All.SelectMany(d => d.Components).SelectMany(c => c.Linters).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(34, used.Length);
        used = used.Concat(["cset39", "cset64", "cset82", "csetnumeric"]).OrderBy(x => x, StringComparer.Ordinal).ToArray();   // tipos Y, Z, X e N
        Assert.Equal(used, Vectors.Where(v => v[2] == "").Select(v => v[0]).Distinct().OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(used, Vectors.Where(v => v[2] != "").Select(v => v[0]).Distinct().OrderBy(x => x, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("tr-TR")]       // maiusculas e minusculas diferentes
    [InlineData("ar-SA")]       // calendario e algarismos diferentes
    public void Reference_vectors_give_the_same_result(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            var differences = new List<string>();
            foreach (string[] v in Vectors)
            {
                string data = Regex.Replace(v[1], @"\\x([0-9A-F]{2})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
                string actual = (CharacterSets.TryGetValue(v[0], out char type) ? Gs1Linters.CharacterSet(type) : Gs1Linters.Find(v[0]))(data)?.ToString() ?? "";
                // The reference writes MI for minutes; our messages write MM, as the GS1 General Specifications.
                string expected = v[2].Replace("MI format", "MM format");
                if (actual != expected) differences.Add($"{v[0]} '{v[1]}': esperado '{expected}', obtido '{actual}'");
            }
            Assert.Empty(differences);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    // Em C um caracter e um byte; em C# ha algarismos e letras Unicode que nenhum linter pode aceitar.
    [Theory]
    [InlineData("csum", "٠٠٠٠٠٠٠٠")]
    [InlineData("gcppos1", "１２３４５")]
    [InlineData("hh", "１２")]
    [InlineData("yymmdd", "２６０１０１")]
    [InlineData("nonzero", "１")]
    [InlineData("latitude", "１２３４５６７８９０")]
    [InlineData("mediatype", "８０")]
    [InlineData("posinseqslash", "１/２")]
    [InlineData("pcenc", "%１１")]
    [InlineData("importeridx", "é")]
    [InlineData("couponposoffer", "０１２３")]
    public void Unicode_digits_and_letters_are_rejected(string linter, string data) => Assert.NotNull(Gs1Linters.Find(linter)(data));

    // Os vetores de referencia so experimentam datas curtas ate 7 digitos.
    [Theory]
    [InlineData("yymmd0")]
    [InlineData("yymmdd")]
    public void Short_date_with_the_century_is_too_long(string linter) => Assert.Equal("The date is too long.", Gs1Linters.Find(linter)("20260101").ToString());

    [Fact]
    public void Unknown_linter_is_not_found() => Assert.Null(Gs1Linters.Find("nope"));
}
