using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using DevTunnels.Client.Account;
using DevTunnels.Client.Internal.Cli;
using DevTunnels.Client.Internal.Json;

namespace DevTunnels.Client.Internal.Commands;

/// <summary>The CLI itself, the login, and what the account may use.</summary>
internal sealed partial class AccountCommands(CliRunner cli, DevTunnelsClientOptions options)
{
    [GeneratedRegex(
        @"\d+\.\d+\.\d+(?:\.\d+)?",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex VersionNumber { get; }

    // "Browse to {page} and enter the code: {code}" for GitHub, "open the page {page} and enter the code {code} to
    // authenticate." for Microsoft.
    [GeneratedRegex(
        @"(?<page>https://\S+) and enter the code:? (?<code>[A-Z0-9-]+)",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex DeviceCode { get; }

    public async ValueTask<DevTunnelCliInfo?> FindCliAsync(CancellationToken ct)
    {
        if (CliLocator.Find(options) is not { } path)
        {
            return null;
        }

        ProcessTextOutput output = await cli.RunAsync(new CliArguments("--version"), ct)
            .ConfigureAwait(false);
        Match match = VersionNumber.Match(output.StandardOutput);
        if (!match.Success)
        {
            throw new DevTunnelsCliException(
                DevTunnelError.UnexpectedOutput,
                "devtunnel --version did not answer with a version."
            );
        }

        var version = Version.Parse(match.Value);
        return new DevTunnelCliInfo(path, version, version >= options.MinimumVersion);
    }

    public Task<DevTunnelLogin> GetLoginAsync(CancellationToken ct) =>
        cli.QueryAsync(new("user show"), DevTunnelsJsonContext.Default.DevTunnelLogin, ct);

    public async ValueTask<DevTunnelLogin> LoginAsync(
        DevTunnelLoginMethod method,
        CancellationToken ct
    )
    {
        CliArguments arguments = LoginArguments(method);
        string error = await RunLoginAsync(method, arguments, ct).ConfigureAwait(false);
        DevTunnelLogin login = await GetLoginAsync(ct).ConfigureAwait(false);
        return login.IsLoggedIn
            ? login
            : throw new DevTunnelsCliException(
                DevTunnelError.LoginRequired,
                error.Length > 0
                    ? $"The login was not completed: {error}"
                    : "The login was not completed."
            );
    }

    public async ValueTask<DevTunnelLogin> EnsureLoggedInAsync(
        DevTunnelLoginMethod method,
        CancellationToken ct
    )
    {
        DevTunnelLogin login = await GetLoginAsync(ct).ConfigureAwait(false);
        return login.IsLoggedIn ? login : await LoginAsync(method, ct).ConfigureAwait(false);
    }

    public async ValueTask LogoutAsync(CancellationToken ct) =>
        _ = await cli.RunAsync(new("user logout"), ct).ConfigureAwait(false);

    public Task<DevTunnelLimit> GetLimitAsync(CancellationToken ct) =>
        cli.QueryAsync(new("limits"), DevTunnelsJsonContext.Default.DevTunnelLimit, ct);

    public async ValueTask<IReadOnlyList<DevTunnelRegion>> GetRegionsAsync(
        bool measureLatency,
        CancellationToken ct
    )
    {
        RegionListEnvelope answer = await cli.QueryAsync(
                new CliArguments("clusters").Flag("--ping", measureLatency),
                DevTunnelsJsonContext.Default.RegionListEnvelope,
                ct
            )
            .ConfigureAwait(false);
        return [.. answer.Clusters.Select(static region => region.ToRegion())];
    }

    private static CliArguments LoginArguments(DevTunnelLoginMethod method)
    {
        var arguments = new CliArguments("user login");
        return method switch
        {
            BrowserLogin browser => arguments.Flag(ProviderFlag(browser.Provider)),
            DeviceCodeLogin device => arguments
                .Flag(ProviderFlag(device.Provider))
                .Flag("--use-device-code-auth"),
            IntegratedWindowsLogin => arguments
                .Flag("--entra")
                .Flag("--use-integrated-windows-auth"),
            ServicePrincipalLogin principal => AddCredential(
                arguments
                    .Option("--sp-tenant-id", principal.TenantId)
                    .Option("--sp-client-id", principal.ClientId),
                principal.Credential
            ),
            ManagedIdentityLogin identity => arguments.Option(
                identity.Kind switch
                {
                    ManagedIdentityIdKind.ClientId => "--mi-client-id",
                    ManagedIdentityIdKind.ObjectId => "--mi-object-id",
                    ManagedIdentityIdKind.ResourceId => "--mi-resource-id",
                    _ => throw new ArgumentOutOfRangeException(nameof(method)),
                },
                identity.Id
            ),
        };
    }

    private static CliArguments AddCredential(
        CliArguments arguments,
        ServicePrincipalCredential credential
    ) =>
        credential switch
        {
            ClientSecret secret => arguments.Option("--sp-secret", secret.Secret),
            CertificateFile file => arguments
                .Option("--sp-certificate-file", file.Path)
                .Option("--sp-certificate-password", file.Password),
            StoredCertificate stored => arguments
                .Option("--sp-certificate-store", stored.StorePath)
                .Option("--sp-certificate-name", stored.SubjectName),
            FederatedToken token => arguments.Option("--federated-token", token.Token),
        };

    private static string ProviderFlag(DevTunnelAccountProvider provider) =>
        provider switch
        {
            DevTunnelAccountProvider.Microsoft => "--entra",
            DevTunnelAccountProvider.GitHub => "--github",
            _ => throw new ArgumentOutOfRangeException(
                nameof(provider),
                provider,
                "Sign in with Microsoft or GitHub."
            ),
        };

    // Windows shows its own sign-in dialog, which needs the CLI to have a window.
    private async Task<string> RunLoginAsync(
        DevTunnelLoginMethod method,
        CliArguments arguments,
        CancellationToken ct
    )
    {
        if (method is DeviceCodeLogin device)
        {
            return await RunDeviceLoginAsync(device, arguments, ct).ConfigureAwait(false);
        }

        if (
            OperatingSystem.IsWindows()
            && method
                is BrowserLogin { Provider: DevTunnelAccountProvider.Microsoft }
                    or IntegratedWindowsLogin
        )
        {
            int exitCode = await cli.RunInWindowAsync(arguments, ct).ConfigureAwait(false);
            return exitCode is 0
                ? ""
                : string.Create(CultureInfo.InvariantCulture, $"exit code {exitCode}.");
        }

        ProcessTextOutput output = await cli.CaptureAsync(arguments.Values, ct)
            .ConfigureAwait(false);
        return output.ExitStatus.ExitCode is 0 ? "" : CliErrors.Summarize(output.StandardError);
    }

    private async Task<string> RunDeviceLoginAsync(
        DeviceCodeLogin login,
        CliArguments arguments,
        CancellationToken ct
    )
    {
        using Process process = await cli.StartAsync(arguments).ConfigureAwait(false);
        var errors = new List<string>();
        try
        {
            await foreach (
                ProcessOutputLine line in process.ReadAllLinesAsync(ct).ConfigureAwait(false)
            )
            {
                Match match = DeviceCode.Match(line.Content);
                if (match.Success)
                {
                    login.ShowCode(
                        new DevTunnelDeviceCode(
                            new Uri(match.Groups["page"].Value),
                            match.Groups["code"].Value.TrimEnd('-')
                        )
                    );
                }
                else if (line.StandardError)
                {
                    errors.Add(line.Content);
                }
            }

            ProcessExitStatus status = await process
                .WaitForExitStatusAsync(ct)
                .ConfigureAwait(false);
            return status.ExitCode is 0 ? "" : CliErrors.Summarize(string.Join('\n', errors));
        }
        finally
        {
            // Does nothing when the CLI has ended by itself.
            process.Kill(entireProcessTree: true);
        }
    }
}
