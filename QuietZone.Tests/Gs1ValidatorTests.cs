using System.Text.RegularExpressions;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>Validador GS1: formato, linters e associacoes entre AIs, com os vetores do motor de referencia da GS1.</summary>
public class Gs1ValidatorTests
{
    // Gen Specs: X = tabela 7-20 (82 caracteres), Y = tabela 7-21 (39), Z = base64url, N = so 0 a 9. Escritos aqui de forma independente da biblioteca.
    private static bool IsAllowed(char type, char c)
    {
        bool digit = c is >= '0' and <= '9', upper = c is >= 'A' and <= 'Z', lower = c is >= 'a' and <= 'z';
        return type switch
        {
            'N' => digit,
            'X' => digit || upper || lower || "!\"%&'()*+,-./:;<=>?_".Contains(c),
            'Y' => digit || upper || "#-/".Contains(c),
            'Z' => digit || upper || lower || "-_".Contains(c),   // o "=" so pode estar no fim
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };
    }

    // No inicio de cada parte de cada AI, experimenta os 256 primeiros caracteres e dois algarismos que nao sao ASCII.
    [Fact]
    public void Every_ai_accepts_only_the_characters_of_its_type()
    {
        char[] all = Enumerable.Range(0, 256).Select(i => (char)i).Concat("\u0663\uff13").ToArray();
        Assert.Equal(82, all.Count(c => IsAllowed('X', c)));

        var wrong = new List<string>();
        foreach (Gs1AiDefinition def in Gs1SyntaxDictionary.All)
        {
            // Em base64url o zero e "A"; um "0" no fim deixaria bits por usar.
            string zeros = string.Concat(def.Components.Select(c => new string(c.Type == 'Z' ? 'A' : '0', c.Max)));
            int start = 0;
            foreach (Gs1Component component in def.Components)
            {
                foreach (char c in all)
                {
                    string value = zeros.Remove(start, 1).Insert(start, c.ToString());
                    bool accepted = new Gs1ElementString().Add(def.Ai, value).Validate(Gs1Validation.Relaxed).Errors.All(e => e.Code != Gs1ErrorCode.Character);
                    if (accepted != IsAllowed(component.Type, c)) wrong.Add($"({def.Ai}) {component.Type} U+{(int)c:X4} {accepted}");
                }
                start += component.Max;
            }
        }
        Assert.True(wrong.Count == 0, wrong.Count + ": " + string.Join("; ", wrong.Take(20)));
    }

    private const string Gtin = "(01)09506000134352";

    private static Gs1ValidationResult Validate(string elements, Gs1Validation rules = Gs1Validation.All) => Gs1Validator.Validate(
        Regex.Matches(elements, @"\(([^)]*)\)([^(]*)").Cast<Match>().Select(m => new KeyValuePair<string, string>(m.Groups[1].Value, m.Groups[2].Value)), rules);

    private static string Summary(Gs1ValidationResult result) => string.Join(" ", result.Errors.Select(e => e.Ai + ":" + e.Code));

    [Fact]
    public void Reference_engine_vectors_give_the_same_result()
    {
        string[][] vectors = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Resources", "gs1-engine-vectors.tsv")).Skip(2).Select(l => l.Split('\t'))
            .Where(v => v[0] is not ("Parentheses" or "Raw" or "Uri" or "ToUri")).ToArray();   // esses sao do Gs1ElementStringTests e do Gs1DigitalLinkEngineTests
        Assert.Equal(184, vectors.Length);
        var differences = new List<string>();
        foreach (string[] v in vectors)
        {
            Gs1ValidationResult result = Validate(v[1]);
            // Cada vetor de associacao experimenta so uma regra; o resto dos dados pode ser invalido.
            bool same = v[0] == "Value"
                ? string.Concat(result.Errors.Where(e => e.Code is Gs1ErrorCode.Character or Gs1ErrorCode.Linter or Gs1ErrorCode.Length).Select(e => e.Message)) is var text
                    && (v[2] == "" ? text == "" : text.Contains(v[2]))
                : result.Errors.Any(e => e.Code.ToString() == v[0]) == (v[2] != "");
            if (!same) differences.Add(string.Join(" ", v) + " => " + Summary(result));
        }
        Assert.Empty(differences);
    }

    [Theory]
    [InlineData(Gtin + "(10)ABC123(17)261231", "")]
    [InlineData(Gtin + "(3103)001250(3922)1299", "")]                 // req=01+31nn: padrao
    [InlineData("(9999)1", "9999:UnknownAi")]
    [InlineData("()1", ":UnknownAi")]
    [InlineData("(01)0950600013435", "01:Length")]                    // curto
    [InlineData("(01)095060001343522", "01:Length")]                  // comprido
    [InlineData("(00)", "00:Length")]                                 // vazio
    [InlineData("(01)0950600013435X", "01:Character")]
    [InlineData("(01)09506000134353", "01:Linter")]
    [InlineData(Gtin + "(7007)261231270101", "")]                     // parte opcional presente
    [InlineData(Gtin + "(7007)261231", "")]                           // e ausente
    [InlineData(Gtin + "(7007)2612312701", "7007:Length")]            // e a meio
    [InlineData(Gtin + "(7007)261331270132", "7007:Linter 7007:Linter")]    // um erro por componente
    [InlineData("(10)A B(21)C", "10:Character 10:MissingRequired 21:MissingRequired")]
    [InlineData(Gtin + "(3100)000001(3101)000001", "3100:Excluded 3101:Excluded")]   // ex=310n, mas nunca o proprio
    [InlineData(Gtin + "(10)A" + Gtin + "(10)A", "")]                 // repetido com o mesmo valor
    [InlineData(Gtin + "(10)A(10)B(10)C", "10:DuplicateAi")]
    [InlineData(Gtin + "(10)a(10)A", "10:DuplicateAi")]
    [InlineData(Gtin + "(3922)1299", "3922:MissingRequired")]
    public void Every_problem_is_reported_once(string elements, string expected) => Assert.Equal(expected, Summary(Validate(elements)));

    [Theory]
    [InlineData((Gs1Validation)0)]
    [InlineData(Gs1Validation.Relaxed)]
    [InlineData(Gs1Validation.UriStructure)]
    public void Relaxed_drops_only_the_associations(Gs1Validation rules)
    {
        string associations = "(21)A(235)B(3100)000001(3101)000001(10)A(10)B(253)9506000134352(8030)AAAA";
        Assert.False(Validate(associations).IsValid);
        Assert.Equal("", Summary(Validate(associations, rules)));
        Assert.Equal("9999:UnknownAi 01:Linter 10:Character 20:Length", Summary(Validate("(9999)1(01)09506000134353(10)é(20)1", rules)));
    }

    // Tabela de verdade de req, com todas as regras do dicionario; os valores ficam vazios porque aqui so contam os AIs.
    [Fact]
    public void Each_alternative_of_every_req_is_enough_and_an_incomplete_one_is_not()
    {
        int rules = 0;
        foreach (Gs1AiDefinition def in Gs1SyntaxDictionary.All)
            foreach (string[][] alternatives in def.Requires)
            {
                rules++;
                Assert.True(Missing(def.Ai, []), def.Ai);
                foreach (string[] group in alternatives)
                {
                    string[] ais = group.Select(p => p.Replace('n', '0')).ToArray();
                    Assert.False(Missing(def.Ai, ais), def.Ai + " com " + string.Join("+", ais));
                    foreach (string removed in ais.Where(_ => ais.Length > 1))
                        Assert.True(Missing(def.Ai, ais.Where(a => a != removed)), def.Ai + " sem " + removed);
                }
            }
        Assert.True(rules > 400, rules.ToString());

        static bool Missing(string ai, IEnumerable<string> others) => Gs1Validator.Validate(others.Prepend(ai).Select(a => new KeyValuePair<string, string>(a, "")))
            .Errors.Any(e => e.Ai == ai && e.Code == Gs1ErrorCode.MissingRequired);
    }

    [Fact]
    public void Messages_name_the_ai_the_linter_and_the_related_ais()
    {
        Gs1ValidationResult result = Validate("(01)09506000134353(37)5(250)X");
        Assert.Equal(
        [
            "AI 01: The numeric check digit is incorrect. (csum)",
            "AI 01: This AI cannot be used together with 37.",
            "AI 37: This AI must be used together with 00 and 02, or 00 and 8026.",
            "AI 250: This AI must be used together with 01 and 21, or 03 and 21, or 8006 and 21."
        ], result.Errors.Select(e => e.Message));

        var ex = Assert.Throws<ArgumentException>(result.ThrowIfInvalid);
        Assert.All(result.Errors, e => Assert.Contains(e.Message, ex.Message));
        Validate(Gtin).ThrowIfInvalid();
    }

    [Fact]
    public void Null_ai_or_value_is_reported_not_thrown() =>
        Assert.Equal(":UnknownAi 01:Length", Summary(Gs1Validator.Validate([new(null, "1"), new("01", null)])));
}
