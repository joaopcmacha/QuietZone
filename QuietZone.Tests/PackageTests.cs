#if !NETFRAMEWORK
using System.Text.Json;
#endif
using System.Reflection;
using System.Runtime.Versioning;

namespace QuietZone.Tests;

public class PackageTests
{
    // Guards the test setup: each run must load the build of the library that it is meant to test.
    [Fact]
    public void Tests_run_against_the_expected_build()
    {
#if NETFRAMEWORK
        const string expected = ".NETFramework,Version=v4.6.2";
#elif LIBRARY_NETSTANDARD
        const string expected = ".NETStandard,Version=v2.0";
#else
        const string expected = ".NETCoreApp,Version=v8.0";
#endif
        Assert.Equal(expected, typeof(Gs1ElementString).Assembly.GetCustomAttribute<TargetFrameworkAttribute>().FrameworkName);
        Assert.Equal(expected, typeof(LinearBarcode).Assembly.GetCustomAttribute<TargetFrameworkAttribute>().FrameworkName);
    }

    [Fact]
    public void Gs1_code_is_in_its_own_assembly_without_SkiaSharp()
    {
        var assembly = typeof(Gs1ElementString).Assembly;

        Assert.Equal("QuietZone.BarcodeCore", assembly.GetName().Name);
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name is "SkiaSharp" or "QuietZone");
    }

#if !NETFRAMEWORK   // .NET Framework does not create the deps.json file. The references of the project are the same in every build.
    // The assembly does not list a reference that the code never uses, but the package would still pass it on.
    [Fact]
    public void Core_project_has_no_dependencies_not_even_unused_ones()
    {
        var path = Path.Combine(AppContext.BaseDirectory, typeof(PackageTests).Assembly.GetName().Name + ".deps.json");
        using var deps = JsonDocument.Parse(File.ReadAllText(path));
        var core = deps.RootElement.GetProperty("targets").EnumerateObject().Single().Value
            .EnumerateObject().Single(library => library.Name.StartsWith("QuietZone.BarcodeCore/")).Value;

        Assert.False(core.TryGetProperty("dependencies", out var found), $"QuietZone.BarcodeCore depends on: {found}");
    }
#endif
}
