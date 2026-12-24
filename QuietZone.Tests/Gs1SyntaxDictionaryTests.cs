using System.Text.RegularExpressions;
using QuietZone;

namespace QuietZone.Tests;

/// <summary>Dicionario de sintaxe GS1: leitura do formato e comparacao, AI a AI, com um extrato do vocabulario Turtle da GS1.</summary>
public class Gs1SyntaxDictionaryTests
{
    private sealed record TurtleAi(string Ai, string Format, string Regex, bool SeparatorRequired, bool PrimaryKey, string[] Qualifiers, bool DataAttribute);

    private static readonly TurtleAi[] Turtle = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Resources", "gs1-ai-turtle.tsv"))
        .Skip(2)
        .Select(line => line.Split('\t'))
        .Select(f => new TurtleAi(f[0], f[1], f[2], f[3] == "true", f[4] == "true", f[5].Split([','], StringSplitOptions.RemoveEmptyEntries), f[6] == "true"))
        .ToArray();

    [Fact]
    public void All_541_ais_match_the_turtle_list()
    {
        Assert.Equal(541, Turtle.Length);
        Assert.Equal(Turtle.Select(t => t.Ai).OrderBy(x => x, StringComparer.Ordinal), Gs1SyntaxDictionary.All.Select(d => d.Ai).OrderBy(x => x, StringComparer.Ordinal));
    }

    [Fact]
    public void Separator_and_digital_link_flags_match_the_turtle()
    {
        foreach (TurtleAi t in Turtle)
        {
            Gs1AiDefinition d = Gs1SyntaxDictionary.Find(t.Ai);
            Assert.True(t.SeparatorRequired == !d.FixedLength, "separador do AI " + t.Ai);
            Assert.True(t.DataAttribute == d.DigitalLinkAttribute, "atributo Digital Link do AI " + t.Ai);
            Assert.True(t.PrimaryKey == (d.KeyQualifiers != null), "chave Digital Link do AI " + t.Ai);
            Assert.Equal(t.Qualifiers, (d.KeyQualifiers ?? []).SelectMany(q => q));
        }
    }

    // O Turtle agrupa componentes seguidos do mesmo tipo (N1+X3 = N1 X1 X1 X1), por isso compara-se o tipo de cada posicao.
    [Fact]
    public void Formats_match_the_turtle_format_string()
    {
        var differences = new List<string>();
        foreach (TurtleAi t in Turtle)
        {
            string format = t.Format.Substring(t.Format.IndexOf('+') + 1);    // sem o proprio AI
            string expected = string.Concat(Regex.Matches(format, @"([NXYZ])(?:\.\.)?([0-9]+)").Cast<Match>().Select(m => new string(m.Groups[1].Value[0], int.Parse(m.Groups[2].Value))));
            string actual = string.Concat(Gs1SyntaxDictionary.Find(t.Ai).Components.Select(c => new string(c.Type, c.Max)));
            if (expected != actual) differences.Add(t.Ai + " " + format);
        }
        // Notacao diferente para o mesmo formato: "[-]" e um X1 opcional, "[N1..N2]" e um [N..2] e "N1+X1+N1" e um X3 com o linter posinseqslash.
        Assert.Equal(["4330 N6+[-]", "4331 N6+[-]", "4332 N6+[-]", "4333 N6+[-]", "7258 N1+X1+N1", "8043 N18+[N1..N2]"], differences.OrderBy(x => x, StringComparer.Ordinal));
    }

    // Diferencas conhecidas; o dicionario e a fonte. Qualquer diferenca nova (ou que desapareca) faz falhar o teste.
    private static readonly string[] KnownLengthDifferences =
    [
        "30:0", "7004:0",                           // a regex do Turtle aceita um valor vazio
        "4330:7", "4331:7", "4332:7", "4333:7",     // o setimo caracter so pode ser "-" (linter hyphen)
        "7258:3",                                   // o caracter do meio e "/" (linter posinseqslash)
        "8010:1", "8010:2", "8010:3", "8010:4",     // a regex pede 5 caracteres; no dicionario o minimo vem do linter gcppos1, que pede 4
    ];

    [Fact]
    public void Lengths_match_the_turtle_regex()
    {
        var differences = new List<string>();
        foreach (TurtleAi t in Turtle)
        {
            Gs1Component[] components = Gs1SyntaxDictionary.Find(t.Ai).Components;
            var regex = new Regex("^(?:" + t.Regex + ")\\z");
            for (int length = 0; length <= components.Sum(c => c.Max) + 2; length++)
                if (AcceptsLength(components, length) != regex.IsMatch(Sample(length))) differences.Add(t.Ai + ":" + length);
        }
        Assert.Equal(KnownLengthDifferences.OrderBy(x => x, StringComparer.Ordinal), differences.OrderBy(x => x, StringComparer.Ordinal));
    }

    private static readonly string[] KnownCharacterDifferences =
    [
        "4307", "4317",                             // pais em letras: a regex so aceita A-Z e 0-9 (linter iso3166alpha2)
        "4330", "4331", "4332", "4333", "7258",     // caracter fixo, ver acima
    ];

    [Fact]
    public void Character_sets_match_the_turtle_regex()
    {
        var differences = new SortedSet<string>(StringComparer.Ordinal);
        foreach (TurtleAi t in Turtle)
        {
            Gs1Component[] components = Gs1SyntaxDictionary.Find(t.Ai).Components;
            string types = string.Concat(components.Select(c => new string(c.Type, c.Max)));
            var regex = new Regex("^(?:" + t.Regex + ")\\z");
            for (int i = 0; i < types.Length; i++)
                foreach (char probe in "Aa-_#/ ")
                {
                    string allowed = types[i] switch { 'X' => "Aa-_/", 'Y' => "A-#/", 'Z' => "Aa-_", _ => "" };
                    string value = Sample(types.Length).Remove(i, 1).Insert(i, probe.ToString());
                    if (allowed.Contains(probe) != regex.IsMatch(value)) differences.Add(t.Ai);
                }
        }
        Assert.Equal(KnownCharacterDifferences, differences);
    }

    // "0101..." cumpre as regras de conteudo das regex (datas, horas, sim/nao, zero inicial).
    private static string Sample(int length) => string.Concat(Enumerable.Range(0, length).Select(i => i % 2 == 0 ? '0' : '1'));

    private static bool AcceptsLength(Gs1Component[] components, int length)
    {
        foreach (Gs1Component c in components)
        {
            if (length == 0 && c.Optional) return true;
            if (length < c.Min) return false;
            length -= Math.Min(length, c.Max);
        }
        return length == 0;
    }

    [Fact]
    public void Entry_details_are_read()
    {
        Gs1AiDefinition gtin = Gs1SyntaxDictionary.Find("01");
        Assert.Equal("GTIN", gtin.Title);
        Assert.Equal(["csum", "gcppos2"], Assert.Single(gtin.Components).Linters);
        Assert.Equal(["255", "37"], gtin.Excludes);
        Assert.Equal([["22", "10", "21"], ["235"]], gtin.KeyQualifiers);

        Assert.Empty(Gs1SyntaxDictionary.Find("00").KeyQualifiers);    // chave sem qualificadores
        Assert.Null(Gs1SyntaxDictionary.Find("10").KeyQualifiers);     // nao e chave

        string[][] count = Assert.Single(Gs1SyntaxDictionary.Find("37").Requires);     // req=00+02,00+8026
        Assert.Equal([["00", "02"], ["00", "8026"]], count);

        Gs1Component serial = Gs1SyntaxDictionary.Find("253").Components[1];           // [X..17]
        Assert.True(serial.Optional);
        Assert.Equal(('X', 1, 17), (serial.Type, serial.Min, serial.Max));

        Assert.Null(Gs1SyntaxDictionary.Find("3106"));
        Assert.Null(Gs1SyntaxDictionary.Find("nope"));
    }

    [Theory]
    [InlineData("01 ! N14 # X")]                // flag desconhecida
    [InlineData("01 *? N14 foo=1 # X")]         // atributo desconhecido
    [InlineData("01 *? N14 req # X")]           // atributo sem valor
    [InlineData("01 *? Q14 # X")]               // tipo desconhecido
    [InlineData("01 *? [N14 # X")]              // parentese reto por fechar
    [InlineData("01 *? N14,foo # X")]           // linter que nao existe
    [InlineData("01 *? # X")]                   // sem componentes
    [InlineData("01 X..5 N2 # X")]              // comprimento variavel a meio
    [InlineData("01 [N2] N2 # X")]              // obrigatorio depois de opcional
    [InlineData("3105-3100 N6 # X")]            // intervalo invertido
    [InlineData("310-3105 N6 # X")]             // intervalo com comprimentos diferentes
    [InlineData("01 N14 # X\n01 N14 # X")]      // AI repetido
    public void Unknown_or_invalid_syntax_is_rejected(string text)
    {
        var ex = Assert.Throws<FormatException>(() => Gs1SyntaxDictionary.Parse(new StringReader(text)));
        Assert.Contains("line " + (text.Contains('\n') ? 2 : 1), ex.Message);
    }
}
