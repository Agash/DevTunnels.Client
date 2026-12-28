namespace DevTunnels.Client.Access;

/// <summary>The members of a GitHub organization. Its admin may have to install the Dev Tunnels app first.</summary>
/// <param name="Organization">The organization's name.</param>
public sealed record OrganizationAccess(string Organization) : DevTunnelAccessRule;
