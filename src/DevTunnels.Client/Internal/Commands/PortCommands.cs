using DevTunnels.Client.Access;
using DevTunnels.Client.Internal.Cli;
using DevTunnels.Client.Internal.Json;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Commands;

/// <summary>The ports of a tunnel.</summary>
internal sealed class PortCommands(CliRunner cli, AccessCommands access)
{
    private const string PortOption = "--port-number";

    /// <summary>Gets the name the CLI has for a protocol a port can be created with.</summary>
    public static string NameOf(DevTunnelPortProtocol protocol) =>
        protocol switch
        {
            DevTunnelPortProtocol.Auto => "auto",
            DevTunnelPortProtocol.Http => "http",
            DevTunnelPortProtocol.Https => "https",
            _ => throw new ArgumentOutOfRangeException(
                nameof(protocol),
                protocol,
                "The CLI forwards HTTP and HTTPS."
            ),
        };

    public async ValueTask<DevTunnelPort?> FindAsync(
        DevTunnelId id,
        int number,
        CancellationToken ct
    )
    {
        try
        {
            PortEnvelope answer = await cli.QueryAsync(
                    new CliArguments("port show", id).Option(PortOption, number),
                    DevTunnelsJsonContext.Default.PortEnvelope,
                    ct
                )
                .ConfigureAwait(false);
            return answer.Port;
        }
        catch (DevTunnelsCliException exception) when (exception.Error is DevTunnelError.NotFound)
        {
            return null;
        }
    }

    public async ValueTask<DevTunnelPort> EnsureAsync(
        DevTunnelId id,
        int number,
        DevTunnelPortSettings settings,
        CancellationToken ct
    )
    {
        DevTunnelPort? port = await FindAsync(id, number, ct).ConfigureAwait(false);
        if (port is not null && settings.Protocol is { } protocol && protocol != port.Protocol)
        {
            // What the caller leaves open is carried over to the new port.
            _ = NameOf(protocol);
            IReadOnlyList<DevTunnelAccessEntry> entries = await access
                .GetAsync(port.Tunnel, number, ct)
                .ConfigureAwait(false);
            settings = settings with
            {
                Description = settings.Description ?? port.Description,
                Labels = settings.Labels ?? port.Labels,
                HostHeader = settings.HostHeader ?? port.HostHeader,
                OriginHeader = settings.OriginHeader ?? port.OriginHeader,
                RequestTimeout = settings.RequestTimeout ?? port.RequestTimeout,
                Access = settings.Access ?? AccessCommands.RulesOf(entries),
            };
            _ = await DeleteAsync(port.Tunnel, number, ct).ConfigureAwait(false);
            port = null;
        }

        port = port is null
            ? await CreateAsync(id, number, settings, ct).ConfigureAwait(false)
            : await UpdateAsync(port, settings, ct).ConfigureAwait(false);
        return settings.Access is null
            ? port
            : port with
            {
                Access = await access
                    .SetAsync(port.Tunnel, number, settings.Access, ct)
                    .ConfigureAwait(false),
            };
    }

    public async ValueTask<bool> DeleteAsync(DevTunnelId id, int number, CancellationToken ct)
    {
        try
        {
            DeletedEnvelope answer = await cli.QueryAsync(
                    new CliArguments("port delete", id).Option(PortOption, number),
                    DevTunnelsJsonContext.Default.DeletedEnvelope,
                    ct
                )
                .ConfigureAwait(false);
            return answer.DeletedPort is not null;
        }
        catch (DevTunnelsCliException exception) when (exception.Error is DevTunnelError.NotFound)
        {
            return false;
        }
    }

    private static bool Differs(DevTunnelPort port, DevTunnelPortSettings settings) =>
        (settings.Description ?? port.Description) != port.Description
        || (
            settings.Labels is not null
            && !port.Labels.ToHashSet(StringComparer.Ordinal).SetEquals(settings.Labels)
        )
        || (settings.HostHeader ?? port.HostHeader) != port.HostHeader
        || (settings.OriginHeader ?? port.OriginHeader) != port.OriginHeader
        || (settings.RequestTimeout ?? port.RequestTimeout) != port.RequestTimeout;

    private async Task<DevTunnelPort> CreateAsync(
        DevTunnelId id,
        int number,
        DevTunnelPortSettings settings,
        CancellationToken ct
    )
    {
        try
        {
            PortEnvelope answer = await cli.QueryAsync(
                    new CliArguments("port create", id)
                        .Option(PortOption, number)
                        .Option(
                            "--protocol",
                            settings.Protocol is { } protocol ? NameOf(protocol) : null
                        )
                        .Option("--description", settings.Description)
                        .Each("--labels", settings.Labels ?? [])
                        .Option("--host-header", settings.HostHeader)
                        .Option("--origin-header", settings.OriginHeader)
                        .Seconds("--request-timeout", settings.RequestTimeout),
                    DevTunnelsJsonContext.Default.PortEnvelope,
                    ct
                )
                .ConfigureAwait(false);
            return answer.Port;
        }
        catch (DevTunnelsCliException exception) when (exception.Error is DevTunnelError.Conflict)
        {
            // Added since it was looked for, by someone else or by an attempt whose answer was lost.
            if (await FindAsync(id, number, ct).ConfigureAwait(false) is { } existing)
            {
                return await UpdateAsync(existing, settings, ct).ConfigureAwait(false);
            }

            throw;
        }
    }

    private async Task<DevTunnelPort> UpdateAsync(
        DevTunnelPort port,
        DevTunnelPortSettings settings,
        CancellationToken ct
    )
    {
        if (!Differs(port, settings))
        {
            return port;
        }

        IReadOnlyList<string> labels = settings.Labels ?? port.Labels;
        PortEnvelope answer = await cli.QueryAsync(
                new CliArguments("port update", port.Tunnel)
                    .Option(PortOption, port.Number)
                    .Option("--description", settings.Description)
                    .Each("--add-labels", labels.Except(port.Labels, StringComparer.Ordinal))
                    .Each("--remove-labels", port.Labels.Except(labels, StringComparer.Ordinal))
                    .Option("--host-header", settings.HostHeader)
                    .Option("--origin-header", settings.OriginHeader)
                    .Seconds("--request-timeout", settings.RequestTimeout),
                DevTunnelsJsonContext.Default.PortEnvelope,
                ct
            )
            .ConfigureAwait(false);
        return answer.Port with { ClientConnections = port.ClientConnections };
    }
}
