#if !NET11_0_OR_GREATER
using System.Runtime.InteropServices;

namespace DevTunnels.Client.Compatibility;

/// <summary>How a process ended. .NET 11 brings its own.</summary>
internal sealed record ProcessExitStatus(int ExitCode, bool Canceled, PosixSignal? Signal = null);
#endif
