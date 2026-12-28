# DevTunnels.Client

.NET client for [Microsoft dev tunnels](https://aka.ms/devtunnels), which give a local server a public address. It
drives the official `devtunnel` CLI: sign in, create and configure tunnels, host them, connect to them, and follow what
happens to them. Every answer is typed. Native AOT compatible, for `net11.0` and `net10.0`.

## Install

```shell
dotnet add package DevTunnels.Client
dotnet add package DevTunnels.Client.DependencyInjection   # optional
dotnet add package DevTunnels.Client.Installer             # optional
```

The [`devtunnel` CLI](https://learn.microsoft.com/azure/developer/dev-tunnels/get-started#install) has to be on the
computer. The installer package can put it there.

## Use

```csharp
using DevTunnels.Client;
using DevTunnels.Client.Access;
using DevTunnels.Client.Account;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Ports;
using DevTunnels.Client.Tunnels;

var client = new DevTunnelsClient();
await client.EnsureLoggedInAsync(new BrowserLogin(DevTunnelAccountProvider.GitHub));

// Creates the tunnel, or changes what differs. It keeps its address for as long as it exists.
DevTunnel tunnel = await client.EnsureTunnelAsync(
    new DevTunnelId("my-app"),
    new DevTunnelSettings { Access = [new AnonymousAccess()] });
await client.EnsurePortAsync(
    tunnel.Id, 5000, new DevTunnelPortSettings { Protocol = DevTunnelPortProtocol.Http });

await using IDevTunnelHost host = await client.HostAsync(tunnel.Id);
Console.WriteLine(host.Status.GetUri(5000));
```

`HostAsync` returns once the tunnel takes visitors. Disposing the host stops it.

Use the ID that a call returns from then on. It has the region (`my-app.euw`), and an account can have tunnels of the same
name in several regions.

| What | Methods |
|---|---|
| CLI and account | `FindCliAsync`, `GetLoginAsync`, `LoginAsync`, `EnsureLoggedInAsync`, `LogoutAsync`, `GetLimitAsync`, `GetRegionsAsync` |
| Tunnels | `ListTunnelsAsync`, `FindTunnelAsync`, `CreateTunnelAsync`, `EnsureTunnelAsync`, `DeleteTunnelAsync` |
| Ports | `FindPortAsync`, `EnsurePortAsync`, `DeletePortAsync` |
| Access | `GetAccessAsync`, `AddAccessAsync`, `SetAccessAsync`, `IssueTokenAsync` |
| Hosting | `HostAsync`, `HostTemporaryAsync` |
| Connecting | `ConnectAsync` |
| Everything else the CLI can do | `ExecuteAsync(["set", "my-app"])` |

### Settings

`EnsureTunnelAsync` and `EnsurePortAsync` read what is there and change only what differs. A setting left null stays as it
is, while a list you give is the whole list: labels and access rules that are not in it are removed.

The service cannot change the protocol of a port, so a different one replaces the port. Its other settings are kept.

### Signing in

`BrowserLogin` opens a browser. `DeviceCodeLogin` works on a computer without one:

```csharp
await client.LoginAsync(new DeviceCodeLogin(
    DevTunnelAccountProvider.GitHub,
    code => Console.WriteLine($"Open {code.Page} and enter {code.Code}")));
```

`IntegratedWindowsLogin`, `ServicePrincipalLogin` and `ManagedIdentityLogin` sign in without a person. The CLI keeps the
login for later runs. It takes a client secret only as an argument, which other programs of the same user can see, so
prefer a certificate or a federated token.

### Access

A tunnel is open to its owner. Rules let others in, or keep them out:

```csharp
await client.SetAccessAsync(tunnel.Id,
[
    new OrganizationAccess("my-org"),
    new AnonymousAccess { Expiration = TimeSpan.FromHours(4) },
]);

DevTunnelToken token = await client.IssueTokenAsync(tunnel.Id, DevTunnelScopes.Connect);
```

Both take a port number for a rule of one port. A token lets its bearer use the tunnel without a login: visitors send it in
the `X-Tunnel-Authorization: tunnel <token>` header, and `HostAsync` and `ConnectAsync` take it as `AccessToken`.

### Following a host

```csharp
host.StatusChanged += (_, change) => Console.WriteLine(change.Current.State);
await host.Completion;   // the CLI has ended, and host.Status.Reason says why
```

| State | Meaning |
|---|---|
| `Connected` | Visitors get through. |
| `Reconnecting` | The connection was lost, and the CLI is getting it back. |
| `TakenOver` | Another host has started the same tunnel. This one stays out until you host again. |
| `Stopped` | The CLI has ended: it was stopped, it failed, or the tunnel was deleted. |

Every 30 seconds the host asks the service for its visitors and ports. `RefreshInterval` changes that.

`HostTemporaryAsync([5000])` makes a tunnel that is deleted when its host stops. `ConnectAsync` is the other end: it makes
the ports of a tunnel reachable on this computer.

On Windows and Linux the CLI ends with your process, even when that crashes. On macOS a crash leaves it running.

### Errors

A command that fails throws a `DevTunnelsCliException`. Its message is what the CLI said, and its `Error` is one of
`CliMissing`, `LoginRequired`, `NotFound`, `Conflict`, `Rejected`, `Unreachable`, `TimedOut`, `TakenOver`,
`UnexpectedOutput` and `Failed`. When the service cannot be reached, a command that is safe to repeat is tried again first.

### Options

```csharp
var client = new DevTunnelsClient(new DevTunnelsClientOptions
{
    CliPath = "/opt/devtunnel",
    CommandTimeout = TimeSpan.FromMinutes(1),
    Environment = { ["HTTPS_PROXY"] = "http://proxy.example:8080" },
});
```

The client looks for the CLI in `DEVTUNNEL_CLI_PATH`, in the places the installers use, and in the `PATH`.

## Dependency injection

```csharp
services.AddDevTunnelsClient(options => options.CommandTimeout = TimeSpan.FromMinutes(1));
```

It registers `IDevTunnelsClient`, with the logging and the `TimeProvider` of the container.

## Installing the CLI

```csharp
var installer = new DevTunnelCliInstaller();
if (await client.FindCliAsync() is not { IsSupported: true })
{
    await installer.InstallAsync();
}
```

It takes WinGet on Windows, Homebrew on macOS and Linux when it is there, and Microsoft's install script otherwise.
Installing again updates. The CLI has its own [license terms](https://aka.ms/devtunnels/tos).

## Sample

[`samples/DevTunnels.Client.Sample`](samples/DevTunnels.Client.Sample) is a small terminal program with all of the above:

```shell
dotnet run --project samples/DevTunnels.Client.Sample -- share 5000
```

## Development

```shell
dotnet build DevTunnels.Client.slnx
dotnet test --solution DevTunnels.Client.slnx
dotnet tool restore && dotnet csharpier format .
```

The tests run a stand-in for the CLI. With `DEVTUNNELS_LIVE_TESTS=1`, on a computer whose CLI is signed in, they also use
the real service, on tunnels of their own that they delete.

See [CHANGELOG.md](CHANGELOG.md) for what to change when you update, and [CONTRIBUTING.md](.github/CONTRIBUTING.md).

## License

[MIT](LICENSE). Not affiliated with Microsoft.
