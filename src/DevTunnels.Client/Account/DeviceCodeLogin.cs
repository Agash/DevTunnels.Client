namespace DevTunnels.Client.Account;

/// <summary>The user enters a code on a page they can open on any device.</summary>
/// <param name="provider">Who keeps the account.</param>
/// <param name="showCode">Shows the code to the user.</param>
public sealed class DeviceCodeLogin(
    DevTunnelAccountProvider provider,
    Action<DevTunnelDeviceCode> showCode
) : DevTunnelLoginMethod
{
    /// <summary>Gets who keeps the account.</summary>
    public DevTunnelAccountProvider Provider { get; } = provider;

    /// <summary>Gets what shows the code to the user.</summary>
    public Action<DevTunnelDeviceCode> ShowCode { get; } = showCode;
}
