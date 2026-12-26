#if NETFRAMEWORK
// The compiler needs these types for records and for module initializers, and .NET Framework does not have them.
namespace System.Runtime.CompilerServices;

internal static class IsExternalInit { }

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ModuleInitializerAttribute : Attribute { }
#endif
