using System.Globalization;
using System.Text.RegularExpressions;

namespace DevTunnels.Client.Internal.Cli;

/// <summary>Turns what a failed command left behind into an exception.</summary>
internal static partial class CliErrors
{
    private const int MaxTextLength = 600;

    // .NET ends the message of a failed connection with the host and port, in every language.
    [GeneratedRegex(
        @"\([\w.\-]+:\d+\)|Internal Server Error|Bad Gateway|Service Unavailable|Gateway Time-?out|Too Many Requests|SSL connection could not be established",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Unreachable { get; }

    [GeneratedRegex(
        @"validation error|Invalid argument|Unrecognized command or argument|Cannot parse argument|out of the range of valid values|Specify access control",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Rejected { get; }

    [GeneratedRegex(
        @"^\s*Request ID:.*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex RequestId { get; }

    public static DevTunnelsCliException From(string command, int exitCode, string standardError)
    {
        string text = Summarize(standardError);
        string message =
            text.Length > 0
                ? $"devtunnel {command}: {text}"
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"devtunnel {command} ended with exit code {exitCode}."
                );
        return new DevTunnelsCliException(Classify(exitCode, text), message, exitCode);
    }

    public static DevTunnelsCliException Missing(Exception? cause = null) =>
        new(
            DevTunnelError.CliMissing,
            "The devtunnel CLI was not found. Install it, or set DevTunnelsClientOptions.CliPath.",
            innerException: cause
        );

    /// <summary>Joins the lines of an error, without the ones that only help Microsoft.</summary>
    public static string Summarize(string standardError)
    {
        string text = string.Join(
            ' ',
            RequestId
                .Replace(standardError, "")
                .Split(
                    ['\r', '\n'],
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
                )
        );
        return text.Length > MaxTextLength ? $"{text.AsSpan(0, MaxTextLength)}…" : text;
    }

    private static DevTunnelError Classify(int exitCode, string text) =>
        exitCode switch
        {
            2 => DevTunnelError.NotFound,
            3 => DevTunnelError.LoginRequired,
            _ when text.Contains("Conflict with existing entity", StringComparison.Ordinal) =>
                DevTunnelError.Conflict,
            _ when Rejected.IsMatch(text) => DevTunnelError.Rejected,
            _ when Unreachable.IsMatch(text) => DevTunnelError.Unreachable,
            _ => DevTunnelError.Failed,
        };
}
