#if NETFRAMEWORK
// The compiler needs this type for records, and .NET Framework does not have it.
namespace System.Runtime.CompilerServices;

internal static class IsExternalInit { }
#endif
