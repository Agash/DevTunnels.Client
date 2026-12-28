#if !NET11_0_OR_GREATER
namespace DevTunnels.Client.Compatibility;

/// <summary>What a process printed. .NET 11 brings its own.</summary>
internal sealed record ProcessTextOutput(
    ProcessExitStatus ExitStatus,
    string StandardOutput,
    string StandardError,
    int ProcessId
);
#endif
