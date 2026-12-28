using System.Diagnostics;
using DevTunnels.Client.Access;
using DevTunnels.Client.Account;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Internal.Cli;
using DevTunnels.Client.Internal.Commands;
using DevTunnels.Client.Internal.Hosting;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tunnels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevTunnels.Client;

/// <summary>Manages, hosts and connects to dev tunnels through the <c>devtunnel</c> CLI. Safe to share between threads.</summary>
public sealed class DevTunnelsClient : IDevTunnelsClient
{
    private static readonly TimeSpan _settling = TimeSpan.FromMilliseconds(100);

    private readonly ILogger _logger;
    private readonly TimeProvider _time;
    private readonly CliRunner _cli;
    private readonly AccountCommands _account;
    private readonly TunnelCommands _tunnels;
    private readonly PortCommands _ports;
    private readonly AccessCommands _access;

    /// <summary>Initializes a new instance of the <see cref="DevTunnelsClient"/> class.</summary>
    /// <param name="options">How to find and run the CLI.</param>
    /// <param name="logger">Receives what the client does.</param>
    /// <param name="timeProvider">The clock for timeouts and intervals.</param>
    public DevTunnelsClient(
        DevTunnelsClientOptions? options = null,
        ILogger<DevTunnelsClient>? logger = null,
        TimeProvider? timeProvider = null
    )
    {
        options ??= new DevTunnelsClientOptions();
        _logger = logger ?? NullLogger<DevTunnelsClient>.Instance;
        _time = timeProvider ?? TimeProvider.System;
        _cli = new CliRunner(options, _logger, _time);
        _account = new AccountCommands(_cli, options);
        _access = new AccessCommands(_cli);
        _tunnels = new TunnelCommands(_cli, _access);
        _ports = new PortCommands(_cli, _access);
    }

    /// <inheritdoc/>
    public ValueTask<DevTunnelCliInfo?> FindCliAsync(
        CancellationToken cancellationToken = default
    ) => _account.FindCliAsync(cancellationToken);

    /// <inheritdoc/>
    public async ValueTask<DevTunnelLogin> GetLoginAsync(
        CancellationToken cancellationToken = default
    ) => await _account.GetLoginAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public ValueTask<DevTunnelLogin> LoginAsync(
        DevTunnelLoginMethod method,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(method);
        return _account.LoginAsync(method, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<DevTunnelLogin> EnsureLoggedInAsync(
        DevTunnelLoginMethod method,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(method);
        return _account.EnsureLoggedInAsync(method, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask LogoutAsync(CancellationToken cancellationToken = default) =>
        _account.LogoutAsync(cancellationToken);

    /// <inheritdoc/>
    public async ValueTask<DevTunnelLimit> GetLimitAsync(
        CancellationToken cancellationToken = default
    ) => await _account.GetLimitAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<DevTunnelRegion>> GetRegionsAsync(
        bool measureLatency = false,
        CancellationToken cancellationToken = default
    ) => _account.GetRegionsAsync(measureLatency, cancellationToken);

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<DevTunnelSummary>> ListTunnelsAsync(
        DevTunnelFilter? filter = null,
        CancellationToken cancellationToken = default
    ) => _tunnels.ListAsync(filter, cancellationToken);

    /// <inheritdoc/>
    public ValueTask<DevTunnel?> FindTunnelAsync(
        DevTunnelId tunnel,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        return _tunnels.FindAsync(tunnel, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<DevTunnel> CreateTunnelAsync(
        DevTunnelSettings? settings = null,
        CancellationToken cancellationToken = default
    ) => _tunnels.CreateAsync(settings ?? new DevTunnelSettings(), cancellationToken);

    /// <inheritdoc/>
    public ValueTask<DevTunnel> EnsureTunnelAsync(
        DevTunnelId tunnel,
        DevTunnelSettings? settings = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        return _tunnels.EnsureAsync(tunnel, settings ?? new DevTunnelSettings(), cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<bool> DeleteTunnelAsync(
        DevTunnelId tunnel,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        return _tunnels.DeleteAsync(tunnel, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<DevTunnelPort?> FindPortAsync(
        DevTunnelId tunnel,
        int portNumber,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        ThrowIfNotPort(portNumber);
        return _ports.FindAsync(tunnel, portNumber, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<DevTunnelPort> EnsurePortAsync(
        DevTunnelId tunnel,
        int portNumber,
        DevTunnelPortSettings? settings = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        ThrowIfNotPort(portNumber);
        return _ports.EnsureAsync(
            tunnel,
            portNumber,
            settings ?? new DevTunnelPortSettings(),
            cancellationToken
        );
    }

    /// <inheritdoc/>
    public ValueTask<bool> DeletePortAsync(
        DevTunnelId tunnel,
        int portNumber,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        ThrowIfNotPort(portNumber);
        return _ports.DeleteAsync(tunnel, portNumber, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<DevTunnelAccessEntry>> GetAccessAsync(
        DevTunnelId tunnel,
        int? portNumber = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        return _access.GetAsync(tunnel, portNumber, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<DevTunnelAccessEntry>> AddAccessAsync(
        DevTunnelId tunnel,
        DevTunnelAccessRule rule,
        int? portNumber = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        ArgumentNullException.ThrowIfNull(rule);
        return _access.AddAsync(tunnel, portNumber, rule, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<DevTunnelAccessEntry>> SetAccessAsync(
        DevTunnelId tunnel,
        IReadOnlyList<DevTunnelAccessRule> rules,
        int? portNumber = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        ArgumentNullException.ThrowIfNull(rules);
        return _access.SetAsync(tunnel, portNumber, rules, cancellationToken);
    }

    /// <inheritdoc/>
    public async ValueTask<DevTunnelToken> IssueTokenAsync(
        DevTunnelId tunnel,
        DevTunnelScopes scopes = DevTunnelScopes.Connect,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        ArgumentOutOfRangeException.ThrowIfEqual(scopes, DevTunnelScopes.None);
        return await _tunnels
            .IssueTokenAsync(tunnel, scopes, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public ValueTask<IDevTunnelHost> HostAsync(
        DevTunnelId tunnel,
        DevTunnelHostOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        return HostAsync(new CliArguments("host", tunnel), tunnel, options, cancellationToken);
    }

    /// <inheritdoc/>
    public ValueTask<IDevTunnelHost> HostTemporaryAsync(
        IReadOnlyList<int> ports,
        DevTunnelTemporarySettings? settings = null,
        DevTunnelHostOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(ports);
        ArgumentOutOfRangeException.ThrowIfZero(ports.Count);
        settings ??= new DevTunnelTemporarySettings();
        var arguments = new CliArguments("host");
        foreach (int port in ports)
        {
            ThrowIfNotPort(port);
            _ = arguments.Option("--port-numbers", port);
        }

        return HostAsync(
            arguments
                .Option("--protocol", PortCommands.NameOf(settings.Protocol))
                .Flag("--allow-anonymous", settings.AllowAnonymous)
                .Option("--description", settings.Description)
                .Each("--labels", settings.Labels)
                .Hours("--expiration", settings.Expiration)
                .Option("--host-header", settings.HostHeader)
                .Option("--origin-header", settings.OriginHeader),
            tunnel: null,
            options,
            cancellationToken
        );
    }

    /// <inheritdoc/>
    public async ValueTask<IDevTunnelConnection> ConnectAsync(
        DevTunnelId tunnel,
        DevTunnelRelayOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(tunnel);
        options ??= new DevTunnelRelayOptions();
        Process process = await _cli.StartAsync(
                new CliArguments("connect", tunnel),
                options.AccessToken
            )
            .ConfigureAwait(false);
        var connection = new ConnectionProcess(process, options, _logger, _time);
        connection.Follow();
        await WaitUntilReadyAsync(connection, "connect", options, cancellationToken)
            .ConfigureAwait(false);

        // The CLI says that it listens a moment before it can pass a visitor on, and says nothing afterwards.
        await Task.Delay(_settling, _time, CancellationToken.None).ConfigureAwait(false);
        return connection;
    }

    /// <inheritdoc/>
    public async ValueTask<DevTunnelCommandResult> ExecuteAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ProcessTextOutput output = await _cli.CaptureAsync(arguments, cancellationToken)
            .ConfigureAwait(false);
        return new DevTunnelCommandResult(
            output.ExitStatus.ExitCode,
            output.StandardOutput,
            output.StandardError
        );
    }

    private static void ThrowIfNotPort(int portNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(portNumber, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(portNumber, ushort.MaxValue);
    }

    private async ValueTask<IDevTunnelHost> HostAsync(
        CliArguments arguments,
        DevTunnelId? tunnel,
        DevTunnelHostOptions? options,
        CancellationToken ct
    )
    {
        options ??= new DevTunnelHostOptions();
        Process process = await _cli.StartAsync(arguments, options.AccessToken)
            .ConfigureAwait(false);
        var host = new HostProcess(process, tunnel, options, _tunnels, _logger, _time);
        host.Follow();
        await WaitUntilReadyAsync(host, "host", options, ct).ConfigureAwait(false);
        host.KeepRefreshing();
        return host;
    }

    // Ends the CLI when it does not get ready, so nothing keeps running that the caller has no handle for.
    private async Task WaitUntilReadyAsync<TStatus>(
        RelayProcess<TStatus> relay,
        string command,
        DevTunnelRelayOptions options,
        CancellationToken ct
    )
        where TStatus : DevTunnelRelayStatus
    {
        using var timeout = new CancellationTokenSource(options.ReadyTimeout, _time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
        try
        {
            _ = await relay.WaitForConnectedAsync(either.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            await relay.DisposeAsync().ConfigureAwait(false);
            if (exception is OperationCanceledException && !ct.IsCancellationRequested)
            {
                throw new DevTunnelsCliException(
                    DevTunnelError.TimedOut,
                    $"devtunnel {command} was not ready within {options.ReadyTimeout}.",
                    innerException: exception
                );
            }

            throw;
        }
    }
}
