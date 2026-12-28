using DevTunnels.Client.Access;

namespace DevTunnels.Client.Internal.Json;

/// <summary>The names the CLI has for the scopes.</summary>
internal static class ScopeNames
{
    private static readonly (DevTunnelScopes Scope, string Name)[] _names =
    [
        (DevTunnelScopes.Connect, "connect"),
        (DevTunnelScopes.Inspect, "inspect"),
        (DevTunnelScopes.Host, "host"),
        (DevTunnelScopes.ManagePorts, "manage:ports"),
        (DevTunnelScopes.Manage, "manage"),
        (DevTunnelScopes.Create, "create"),
    ];

    public static IEnumerable<string> Of(DevTunnelScopes scopes) =>
        _names.Where(entry => scopes.HasFlag(entry.Scope)).Select(static entry => entry.Name);

    /// <summary>Gets the scope of a name, or none for a name this version does not know.</summary>
    public static DevTunnelScopes Parse(string? name) =>
        Array.Find(_names, entry => entry.Name == name).Scope;
}
