#if !NET11_0_OR_GREATER
namespace DevTunnels.Client.Compatibility;

/// <summary>A line a process printed. .NET 11 brings its own.</summary>
internal readonly record struct ProcessOutputLine(string Content, bool StandardError);
#endif
