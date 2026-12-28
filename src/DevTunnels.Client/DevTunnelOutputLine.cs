namespace DevTunnels.Client;

/// <summary>One line a running CLI printed.</summary>
/// <param name="Text">The line.</param>
/// <param name="IsError">Whether it came through standard error.</param>
public readonly record struct DevTunnelOutputLine(string Text, bool IsError);
