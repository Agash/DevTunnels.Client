# Changelog

## 2.0.0

The public API is new. Tunnels, ports and access rules are typed, and changes are applied by comparing with what is there.

### What to change

| 1.x | 2.0 |
|---|---|
| `ProbeCliAsync` | `FindCliAsync`, null when the CLI is missing |
| `GetLoginStatusAsync` | `GetLoginAsync` |
| `LoginAsync(LoginProvider.GitHub)` | `LoginAsync(new BrowserLogin(DevTunnelAccountProvider.GitHub))` |
| Tunnel IDs as `string` | `DevTunnelId`, with `Parse` and `TryParse` |
| `CreateOrUpdateTunnelAsync` with `DevTunnelOptions` | `EnsureTunnelAsync` with `DevTunnelSettings` |
| `CreateOrReplacePortAsync` with `DevTunnelPortOptions` | `EnsurePortAsync` with `DevTunnelPortSettings` |
| `AllowAnonymous = true` | `Access = [new AnonymousAccess()]` |
| `ExpirationHours = 720` | `Expiration = TimeSpan.FromDays(30)` |
| `Protocol = "http"` | `Protocol = DevTunnelPortProtocol.Http` |
| `StartHostSessionAsync`, then `WaitForReadyAsync` | `HostAsync`, which returns once the host is ready |
| `session.PublicUrl` | `host.Status.GetUri(port)` |
| `DevTunnelHostMonitor` | `host.StatusChanged` and `host.Status`, with `RefreshInterval` |
| Installer result with a success flag | `InstallAsync` returns the installation or throws `DevTunnelCliInstallException` |

### Added

- `ConnectAsync`, `HostTemporaryAsync` and `ExecuteAsync`.
- Sign-in with a device code, a service principal, a managed identity and the Windows account.
- Access rules for organizations and tenants, denying rules, expiring rules, and several scopes in one rule or token.
- Regions with their latency, the bandwidth limit, traffic rates and totals, header and timeout settings.
- Access tokens reach the CLI through its standard input.
- `Error` on `DevTunnelsCliException`, and the CLI's own words in its message.
- A host stops when its tunnel is deleted, and says so.

### Fixed

- Any failed creation counted as "exists already", which could delete and recreate a port.
- Rules and tokens with more than one scope were refused by the CLI.
- Labels were never removed, and the description of a port was dropped.
- Names of 50 to 60 characters were accepted, which the service refuses.
- A notice of the CLI in front of its JSON made the answer unreadable.
- The first lines a host printed could be lost.
- Stopping a temporary host left its tunnel behind.
- Letters outside ASCII were garbled on Windows.
