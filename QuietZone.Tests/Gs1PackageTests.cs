using System.Text.Json;

namespace QuietZone.Tests;

public class Gs1PackageTests
{
    [Fact]
    public void Gs1_code_is_in_its_own_assembly_without_SkiaSharp()
    {
        var assembly = typeof(Gs1ElementString).Assembly;

        Assert.Equal("QuietZone.Gs1", assembly.GetName().Name);
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name is "SkiaSharp" or "QuietZone");
    }

    // The assembly does not list a reference that the code never uses, but the package would still pass it on.
    [Fact]
    public void Gs1_project_has_no_dependencies_not_even_unused_ones()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "QuietZone.Tests.deps.json");
        using var deps = JsonDocument.Parse(File.ReadAllText(path));
        var gs1 = deps.RootElement.GetProperty("targets").EnumerateObject().Single().Value
            .EnumerateObject().Single(library => library.Name.StartsWith("QuietZone.Gs1/")).Value;

        Assert.False(gs1.TryGetProperty("dependencies", out var found), $"QuietZone.Gs1 depends on: {found}");
    }
}
