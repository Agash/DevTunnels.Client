namespace DevTunnels.Client.Access;

/// <summary>Everyone in the Entra tenant of the signed-in user, which needs a Microsoft login.</summary>
public sealed record TenantAccess : DevTunnelAccessRule;
