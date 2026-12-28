namespace DevTunnels.Client;

/// <summary>The CLI the client uses.</summary>
/// <param name="Path">Where it is.</param>
/// <param name="Version">Its version.</param>
/// <param name="IsSupported">Whether it is at least <see cref="DevTunnelsClientOptions.MinimumVersion"/>.</param>
public sealed record DevTunnelCliInfo(string Path, Version Version, bool IsSupported);
