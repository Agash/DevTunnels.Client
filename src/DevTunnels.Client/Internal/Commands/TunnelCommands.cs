using DevTunnels.Client.Access;
using DevTunnels.Client.Internal.Cli;
using DevTunnels.Client.Internal.Json;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Commands;

/// <summary>Tunnels and their tokens.</summary>
internal sealed class TunnelCommands(CliRunner cli, AccessCommands access)
{
    public async ValueTask<IReadOnlyList<DevTunnelSummary>> ListAsync(
        DevTunnelFilter? filter,
        CancellationToken ct
    )
    {
        filter ??= new DevTunnelFilter();
        TunnelListEnvelope answer = await cli.QueryAsync(
                new CliArguments("list")
                    .Each("--labels", filter.AnyLabel)
                    .Each("--all-labels", filter.AllLabels)
                    .Option("--limit", filter.Limit),
                DevTunnelsJsonContext.Default.TunnelListEnvelope,
                ct
            )
            .ConfigureAwait(false);
        return answer.Tunnels ?? [];
    }

    public async ValueTask<DevTunnel?> FindAsync(DevTunnelId id, CancellationToken ct)
    {
        try
        {
            TunnelEnvelope answer = await cli.QueryAsync(
                    new("show", id),
                    DevTunnelsJsonContext.Default.TunnelEnvelope,
                    ct
                )
                .ConfigureAwait(false);
            return answer.Tunnel;
        }
        catch (DevTunnelsCliException exception) when (exception.Error is DevTunnelError.NotFound)
        {
            return null;
        }
    }

    // Not repeated: each attempt that reaches the service creates a tunnel.
    public async ValueTask<DevTunnel> CreateAsync(DevTunnelSettings settings, CancellationToken ct)
    {
        TunnelEnvelope answer = await cli.QueryAsync(
                CreateArguments(new("create"), settings),
                DevTunnelsJsonContext.Default.TunnelEnvelope,
                ct,
                canRepeat: false
            )
            .ConfigureAwait(false);
        return await ApplyAccessAsync(answer.Tunnel, settings, ct).ConfigureAwait(false);
    }

    public async ValueTask<DevTunnel> EnsureAsync(
        DevTunnelId id,
        DevTunnelSettings settings,
        CancellationToken ct
    )
    {
        DevTunnel tunnel = await FindAsync(id, ct).ConfigureAwait(false) is { } existing
            ? await UpdateAsync(existing, settings, ct).ConfigureAwait(false)
            : await CreateNamedAsync(id, settings, ct).ConfigureAwait(false);
        return await ApplyAccessAsync(tunnel, settings, ct).ConfigureAwait(false);
    }

    public async ValueTask<bool> DeleteAsync(DevTunnelId id, CancellationToken ct)
    {
        try
        {
            DeletedEnvelope answer = await cli.QueryAsync(
                    new CliArguments("delete", id).Flag("--force"),
                    DevTunnelsJsonContext.Default.DeletedEnvelope,
                    ct
                )
                .ConfigureAwait(false);
            return answer.DeletedTunnel is not null;
        }
        catch (DevTunnelsCliException exception) when (exception.Error is DevTunnelError.NotFound)
        {
            return false;
        }
    }

    public Task<DevTunnelToken> IssueTokenAsync(
        DevTunnelId id,
        DevTunnelScopes scopes,
        CancellationToken ct
    ) =>
        cli.QueryAsync(
            new CliArguments("token", id).Each("--scopes", ScopeNames.Of(scopes)),
            DevTunnelsJsonContext.Default.DevTunnelToken,
            ct
        );

    private static CliArguments CreateArguments(
        CliArguments arguments,
        DevTunnelSettings settings
    ) =>
        arguments
            .Option("--description", settings.Description)
            .Each("--labels", settings.Labels ?? [])
            .Hours("--expiration", settings.Expiration)
            .Option("--host-header", settings.HostHeader)
            .Option("--origin-header", settings.OriginHeader)
            .Seconds("--request-timeout", settings.RequestTimeout);

    private static bool Differs(DevTunnel tunnel, DevTunnelSettings settings) =>
        Differs(settings.Description, tunnel.Description)
        || (
            settings.Labels is not null
            && !tunnel.Labels.ToHashSet(StringComparer.Ordinal).SetEquals(settings.Labels)
        )
        || Differs(settings.Expiration, tunnel.Expiration)
        || Differs(settings.HostHeader, tunnel.HostHeader)
        || Differs(settings.OriginHeader, tunnel.OriginHeader)
        || Differs(settings.RequestTimeout, tunnel.RequestTimeout);

    private static bool Differs<T>(T? wanted, T? actual) =>
        wanted is not null && !EqualityComparer<T>.Default.Equals(wanted, actual);

    private async Task<DevTunnel> CreateNamedAsync(
        DevTunnelId id,
        DevTunnelSettings settings,
        CancellationToken ct
    )
    {
        try
        {
            TunnelEnvelope answer = await cli.QueryAsync(
                    CreateArguments(new("create", id), settings),
                    DevTunnelsJsonContext.Default.TunnelEnvelope,
                    ct
                )
                .ConfigureAwait(false);
            return answer.Tunnel;
        }
        catch (DevTunnelsCliException exception) when (exception.Error is DevTunnelError.Conflict)
        {
            // Created since it was looked for, by someone else or by an attempt whose answer was lost.
            DevTunnel existing = await FindAsync(id, ct).ConfigureAwait(false)
                ?? throw new DevTunnelsCliException(
                    DevTunnelError.Conflict,
                    $"The service says that '{id}' exists and that it does not. Trying again does not help; use another name.",
                    innerException: exception
                );
            return await UpdateAsync(existing, settings, ct).ConfigureAwait(false);
        }
    }

    private async Task<DevTunnel> UpdateAsync(
        DevTunnel tunnel,
        DevTunnelSettings settings,
        CancellationToken ct
    )
    {
        if (!Differs(tunnel, settings))
        {
            return tunnel;
        }

        IReadOnlyList<string> labels = settings.Labels ?? tunnel.Labels;
        _ = await cli.QueryAsync(
                new CliArguments("update", tunnel.Id)
                    .Option("--description", settings.Description)
                    .Each("--add-labels", labels.Except(tunnel.Labels, StringComparer.Ordinal))
                    .Each("--remove-labels", tunnel.Labels.Except(labels, StringComparer.Ordinal))
                    .Hours("--expiration", settings.Expiration)
                    .Option("--host-header", settings.HostHeader)
                    .Option("--origin-header", settings.OriginHeader)
                    .Seconds("--request-timeout", settings.RequestTimeout),
                DevTunnelsJsonContext.Default.TunnelEnvelope,
                ct
            )
            .ConfigureAwait(false);

        // The answer of an update leaves out the expiration.
        return await FindAsync(tunnel.Id, ct).ConfigureAwait(false)
            ?? throw new DevTunnelsCliException(
                DevTunnelError.NotFound,
                $"'{tunnel.Id}' was deleted while it was changed."
            );
    }

    private async Task<DevTunnel> ApplyAccessAsync(
        DevTunnel tunnel,
        DevTunnelSettings settings,
        CancellationToken ct
    ) =>
        settings.Access is null
            ? tunnel
            : tunnel with
            {
                Access = await access
                    .SetAsync(tunnel.Id, port: null, settings.Access, ct)
                    .ConfigureAwait(false),
            };
}
