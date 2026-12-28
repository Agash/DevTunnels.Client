namespace DevTunnels.Client.Account;

/// <summary>A code the user enters to sign in.</summary>
/// <param name="Page">The page to open.</param>
/// <param name="Code">The code to enter there.</param>
public sealed record DevTunnelDeviceCode(Uri Page, string Code);
