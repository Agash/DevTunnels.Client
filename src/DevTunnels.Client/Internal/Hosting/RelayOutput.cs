using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Hosting;

/// <summary>Reads what <c>devtunnel host</c> and <c>devtunnel connect</c> print.</summary>
internal static partial class RelayOutput
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(
        @"Connection to (?:host|client) tunnel relay (?<state>restored|closed|lost)\.?(?<rest>.*)",
        Options,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Relay { get; }

    [GeneratedRegex(
        @"Ready to accept connections for tunnel:\s*(?<id>[a-z0-9.-]+)",
        Options,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Ready { get; }

    [GeneratedRegex(@"Hosting port:\s*(?<port>\d+)", Options, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Hosting { get; }

    [GeneratedRegex(
        @"(?:Connect via browser|(?<inspect>Inspect network activity)):(?<uris>.*)",
        Options,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Address { get; }

    [GeneratedRegex(
        @"Forwarding from (?<local>\S+) to host port (?<port>\d+)",
        Options,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Forwarding { get; }

    [GeneratedRegex(
        @"PortForwardingService listening on \S+:(?<port>\d+)",
        Options,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Listening { get; }

    /// <summary>Reads one line.</summary>
    /// <returns>What it says, or null for a line that says nothing about the state.</returns>
    public static RelaySignal? Read(string line)
    {
        if (Relay.Match(line) is { Success: true } relay)
        {
            return relay
                .Groups["state"]
                .ValueSpan.Equals("restored", StringComparison.OrdinalIgnoreCase)
                ? new RelayOpened()
                : new RelayClosed(
                    line.Trim(),
                    relay
                        .Groups["rest"]
                        .Value.Contains("Another host", StringComparison.OrdinalIgnoreCase)
                );
        }

        if (
            Ready.Match(line) is { Success: true } ready
            && DevTunnelId.TryParse(ready.Groups["id"].Value, out DevTunnelId? id)
        )
        {
            return new HostReady(id);
        }

        if (Hosting.Match(line) is { Success: true } hosting)
        {
            return ReadPort(hosting) is { } port ? new PortHosted(port) : null;
        }

        if (Address.Match(line) is { Success: true } address)
        {
            Uri[] uris = [.. ReadUris(address.Groups["uris"].Value)];
            return uris.Length > 0
                ? new PortAddressed(uris, address.Groups["inspect"].Success)
                : null;
        }

        if (Listening.Match(line) is { Success: true } listening)
        {
            return ReadPort(listening) is { } localPort ? new PortListening(localPort) : null;
        }

        return
            Forwarding.Match(line) is { Success: true } forwarding
            && IPEndPoint.TryParse(forwarding.Groups["local"].ValueSpan, out IPEndPoint? local)
            && ReadPort(forwarding) is { } hostPort
            ? new PortForwarded(local, hostPort)
            : null;
    }

    private static int? ReadPort(Match match) =>
        ushort.TryParse(
            match.Groups["port"].ValueSpan,
            CultureInfo.InvariantCulture,
            out ushort port
        )
            ? port
            : null;

    private static IEnumerable<Uri> ReadUris(string text)
    {
        foreach (
            string part in text.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
        )
        {
            if (
                Uri.TryCreate(part, UriKind.Absolute, out Uri? uri)
                && uri.Scheme == Uri.UriSchemeHttps
            )
            {
                yield return uri;
            }
        }
    }
}
