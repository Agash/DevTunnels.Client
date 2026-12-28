using System.Threading.Channels;
using DevTunnels.Client.Hosting;

namespace DevTunnels.Client.Tests.Hosting;

/// <summary>Collects the states a host or connection goes through.</summary>
internal sealed class StateRecorder<TStatus>
    where TStatus : DevTunnelRelayStatus
{
    private readonly Channel<DevTunnelRelayState> _states =
        Channel.CreateUnbounded<DevTunnelRelayState>();

    public StateRecorder(IDevTunnelRelay<TStatus> relay) =>
        relay.StatusChanged += (_, change) => _states.Writer.TryWrite(change.Current.State);

    public async Task WaitForAsync(DevTunnelRelayState state)
    {
        await foreach (DevTunnelRelayState next in _states.Reader.ReadAllAsync())
        {
            if (next == state)
            {
                return;
            }
        }
    }
}
