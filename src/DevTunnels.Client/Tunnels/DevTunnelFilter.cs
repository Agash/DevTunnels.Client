namespace DevTunnels.Client.Tunnels;

/// <summary>Which tunnels to list.</summary>
public sealed record DevTunnelFilter
{
    /// <summary>Gets labels of which a tunnel has at least one.</summary>
    public IReadOnlyList<string> AnyLabel { get; init; } = [];

    /// <summary>Gets labels a tunnel has all of.</summary>
    public IReadOnlyList<string> AllLabels { get; init; } = [];

    /// <summary>Gets how many tunnels to list at most.</summary>
    public int? Limit { get; init; }
}
