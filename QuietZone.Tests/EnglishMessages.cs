using System.Globalization;
using System.Runtime.CompilerServices;

namespace QuietZone.Tests;

/// <summary>The tests compare messages in English, whatever the language of the computer.</summary>
internal static class EnglishMessages
{
    [ModuleInitializer]
    internal static void Use() => CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");
}
