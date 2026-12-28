using DevTunnels.Client.Access;
using DevTunnels.Client.Account;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client;

/// <summary>
/// Manages, hosts and connects to dev tunnels through the <c>devtunnel</c> CLI.
/// </summary>
/// <remarks>
/// Every method throws <see cref="DevTunnelsCliException"/> when the CLI is missing, refuses the request or cannot
/// reach the service, and <see cref="OperationCanceledException"/> when the caller cancels.
/// </remarks>
public interface IDevTunnelsClient
{
    /// <summary>Looks for the CLI and asks for its version.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The CLI, or null when it is not installed.</returns>
    ValueTask<DevTunnelCliInfo?> FindCliAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets who is signed in.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The login.</returns>
    ValueTask<DevTunnelLogin> GetLoginAsync(CancellationToken cancellationToken = default);

    /// <summary>Signs in, replacing the current login. Interactive methods wait until the user is done.</summary>
    /// <param name="method">How to sign in.</param>
    /// <param name="cancellationToken">Cancels the login.</param>
    /// <returns>The new login.</returns>
    ValueTask<DevTunnelLogin> LoginAsync(
        DevTunnelLoginMethod method,
        CancellationToken cancellationToken = default
    );

    /// <summary>Signs in only when nobody is signed in or the login has expired.</summary>
    /// <param name="method">How to sign in.</param>
    /// <param name="cancellationToken">Cancels the login.</param>
    /// <returns>The login.</returns>
    ValueTask<DevTunnelLogin> EnsureLoggedInAsync(
        DevTunnelLoginMethod method,
        CancellationToken cancellationToken = default
    );

    /// <summary>Signs out.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when the login is gone.</returns>
    ValueTask LogoutAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets how much of its bandwidth the account has used.</summary>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The limit.</returns>
    ValueTask<DevTunnelLimit> GetLimitAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists the regions the service runs in.</summary>
    /// <param name="measureLatency">Whether to ping each region, which takes a few seconds.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The regions.</returns>
    ValueTask<IReadOnlyList<DevTunnelRegion>> GetRegionsAsync(
        bool measureLatency = false,
        CancellationToken cancellationToken = default
    );

    /// <summary>Lists the account's tunnels.</summary>
    /// <param name="filter">Which tunnels to list, or null for all.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The tunnels.</returns>
    ValueTask<IReadOnlyList<DevTunnelSummary>> ListTunnelsAsync(
        DevTunnelFilter? filter = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Gets a tunnel.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The tunnel, or null when it does not exist.</returns>
    ValueTask<DevTunnel?> FindTunnelAsync(
        DevTunnelId tunnel,
        CancellationToken cancellationToken = default
    );

    /// <summary>Creates a tunnel under an ID the service makes up.</summary>
    /// <param name="settings">Its settings.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The new tunnel.</returns>
    ValueTask<DevTunnel> CreateTunnelAsync(
        DevTunnelSettings? settings = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Makes sure the tunnel exists with these settings: creates it, or changes what differs. Settings left null
    /// stay as they are.
    /// </summary>
    /// <param name="tunnel">The tunnel. Without a region a new tunnel is created in the nearest one.</param>
    /// <param name="settings">Its settings.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The tunnel, its ID completed with the region it is in.</returns>
    ValueTask<DevTunnel> EnsureTunnelAsync(
        DevTunnelId tunnel,
        DevTunnelSettings? settings = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Deletes a tunnel with its ports.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>Whether it existed.</returns>
    ValueTask<bool> DeleteTunnelAsync(
        DevTunnelId tunnel,
        CancellationToken cancellationToken = default
    );

    /// <summary>Gets a port with its settings and access rules.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="portNumber">The port.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The port, or null when the tunnel or the port does not exist.</returns>
    ValueTask<DevTunnelPort?> FindPortAsync(
        DevTunnelId tunnel,
        int portNumber,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Makes sure the tunnel forwards a port with these settings: adds it, or changes what differs. Settings left
    /// null stay as they are. A changed protocol replaces the port, which the service cannot change in place.
    /// </summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="portNumber">The port of the local server.</param>
    /// <param name="settings">Its settings.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The port.</returns>
    ValueTask<DevTunnelPort> EnsurePortAsync(
        DevTunnelId tunnel,
        int portNumber,
        DevTunnelPortSettings? settings = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Removes a port from a tunnel.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="portNumber">The port.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>Whether it existed.</returns>
    ValueTask<bool> DeletePortAsync(
        DevTunnelId tunnel,
        int portNumber,
        CancellationToken cancellationToken = default
    );

    /// <summary>Gets who may use a tunnel or one of its ports.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="portNumber">The port, or null for the tunnel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The entries. Those a port takes over from its tunnel are marked as inherited.</returns>
    ValueTask<IReadOnlyList<DevTunnelAccessEntry>> GetAccessAsync(
        DevTunnelId tunnel,
        int? portNumber = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Adds one access rule.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="portNumber">The port, or null for the tunnel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>All entries afterwards.</returns>
    ValueTask<IReadOnlyList<DevTunnelAccessEntry>> AddAccessAsync(
        DevTunnelId tunnel,
        DevTunnelAccessRule rule,
        int? portNumber = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Makes these the only access rules of a tunnel or port. Rules that already apply are not touched, and an
    /// expiring rule starts anew.
    /// </summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="rules">The rules. None leaves the tunnel to its owner.</param>
    /// <param name="portNumber">The port, or null for the tunnel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>All entries afterwards.</returns>
    ValueTask<IReadOnlyList<DevTunnelAccessEntry>> SetAccessAsync(
        DevTunnelId tunnel,
        IReadOnlyList<DevTunnelAccessRule> rules,
        int? portNumber = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Issues a token that lets its bearer use the tunnel without a login.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="scopes">What the bearer may do.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The token.</returns>
    ValueTask<DevTunnelToken> IssueTokenAsync(
        DevTunnelId tunnel,
        DevTunnelScopes scopes = DevTunnelScopes.Connect,
        CancellationToken cancellationToken = default
    );

    /// <summary>Hosts an existing tunnel with the ports it has, and returns once it accepts connections.</summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="options">How to host it.</param>
    /// <param name="cancellationToken">Cancels the start. It has no effect on the running host.</param>
    /// <returns>The host. Disposing it stops it.</returns>
    ValueTask<IDevTunnelHost> HostAsync(
        DevTunnelId tunnel,
        DevTunnelHostOptions? options = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Creates a tunnel for as long as it is hosted, and returns once it accepts connections. Stopping the host
    /// deletes the tunnel.
    /// </summary>
    /// <param name="ports">The ports of the local servers.</param>
    /// <param name="settings">What the tunnel allows and forwards.</param>
    /// <param name="options">How to host it.</param>
    /// <param name="cancellationToken">Cancels the start. It has no effect on the running host.</param>
    /// <returns>The host. Disposing it stops it.</returns>
    ValueTask<IDevTunnelHost> HostTemporaryAsync(
        IReadOnlyList<int> ports,
        DevTunnelTemporarySettings? settings = null,
        DevTunnelHostOptions? options = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Connects to a tunnel hosted elsewhere, so its ports can be reached on this computer, and returns once the
    /// first port is forwarded.
    /// </summary>
    /// <param name="tunnel">The tunnel.</param>
    /// <param name="options">How to connect.</param>
    /// <param name="cancellationToken">Cancels the start. It has no effect on the running connection.</param>
    /// <returns>The connection. Disposing it ends it.</returns>
    ValueTask<IDevTunnelConnection> ConnectAsync(
        DevTunnelId tunnel,
        DevTunnelRelayOptions? options = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Runs any other command of the CLI once and returns what it printed. A failed command is reported by its exit
    /// code.
    /// </summary>
    /// <param name="arguments">The arguments, such as <c>["set", "my-tunnel"]</c>.</param>
    /// <param name="cancellationToken">Ends the command.</param>
    /// <returns>The result.</returns>
    ValueTask<DevTunnelCommandResult> ExecuteAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken = default
    );
}
