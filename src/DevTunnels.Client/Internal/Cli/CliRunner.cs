using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;

namespace DevTunnels.Client.Internal.Cli;

/// <summary>Runs commands of the CLI.</summary>
internal sealed partial class CliRunner(
    DevTunnelsClientOptions options,
    ILogger logger,
    TimeProvider time
)
{
    /// <summary>Runs a command that answers in JSON, again if the service cannot be reached.</summary>
    /// <exception cref="DevTunnelsCliException">The command failed.</exception>
    public async Task<T> QueryAsync<T>(
        CliArguments arguments,
        JsonTypeInfo<T> type,
        CancellationToken ct,
        bool canRepeat = true
    )
    {
        _ = arguments.Flag("--json");
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                ProcessTextOutput output = await RunAsync(arguments, ct).ConfigureAwait(false);
                return Read(arguments.Command, output.StandardOutput, type);
            }
            catch (DevTunnelsCliException exception)
                when (canRepeat
                    && attempt < options.MaxAttempts
                    && exception.Error is DevTunnelError.Unreachable or DevTunnelError.TimedOut
                )
            {
                LogRepeating(logger, arguments.Command, attempt, exception.Message);
            }

            await Task.Delay(options.RetryDelay, time, ct).ConfigureAwait(false);
        }
    }

    /// <summary>Runs a command to its end and returns what it printed.</summary>
    /// <exception cref="DevTunnelsCliException">The command failed or took too long.</exception>
    public async Task<ProcessTextOutput> RunAsync(CliArguments arguments, CancellationToken ct)
    {
        using var timeout = new CancellationTokenSource(options.CommandTimeout, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
        ProcessTextOutput output;
        try
        {
            output = await CaptureAsync(arguments.Values, either.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
            when (timeout.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new DevTunnelsCliException(
                DevTunnelError.TimedOut,
                $"devtunnel {arguments.Command} did not finish within {options.CommandTimeout}.",
                innerException: exception
            );
        }

        int exitCode = output.ExitStatus.ExitCode;
        LogRan(logger, arguments.Command, exitCode);
        return exitCode is 0
            ? output
            : throw CliErrors.From(arguments.Command, exitCode, output.StandardError);
    }

    /// <summary>Runs a command to its end, whatever it answers.</summary>
    public async Task<ProcessTextOutput> CaptureAsync(
        IReadOnlyList<string> arguments,
        CancellationToken ct
    )
    {
        try
        {
            return await Process
                .RunAndCaptureTextAsync(CreateStartInfo(arguments), ct)
                .ConfigureAwait(false);
        }
        catch (Win32Exception exception)
        {
            throw CliErrors.Missing(exception);
        }
    }

    /// <summary>Starts a command that keeps running, and hands it a token through its standard input.</summary>
    public async Task<Process> StartAsync(CliArguments arguments, string? accessToken = null)
    {
        _ = arguments.Option("--access-token", accessToken is null ? null : "-");
        ProcessStartInfo startInfo = CreateStartInfo(arguments.Values);
        startInfo.RedirectStandardInput = true;
#if NET11_0_OR_GREATER
        // Without a host to answer for it, a tunnel would stay open after this process was killed.
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            startInfo.KillOnParentExit = true;
        }
#endif
        try
        {
            Process process = Process.Start(startInfo) ?? throw CliErrors.Missing();
            if (accessToken is not null)
            {
                await process.StandardInput.WriteLineAsync(accessToken).ConfigureAwait(false);
            }

            process.StandardInput.Close();
            LogStarted(logger, arguments.Command, process.Id);
            return process;
        }
        catch (Win32Exception exception)
        {
            throw CliErrors.Missing(exception);
        }
    }

    /// <summary>Runs a command in a window of its own, for a login that talks to the user there.</summary>
    public async Task<int> RunInWindowAsync(CliArguments arguments, CancellationToken ct)
    {
        var startInfo = new ProcessStartInfo(FindCli(), WithoutLogo(arguments.Values))
        {
            UseShellExecute = true,
        };
        try
        {
            ProcessExitStatus status = await Process.RunAsync(startInfo, ct).ConfigureAwait(false);
            return status.ExitCode;
        }
        catch (Win32Exception exception)
        {
            throw CliErrors.Missing(exception);
        }
    }

    // A warning, for example about an outdated CLI, can stand before the JSON.
    private static T Read<T>(string command, string output, JsonTypeInfo<T> type)
    {
        int start = output is ['{', ..] ? 0 : output.IndexOf("\n{", StringComparison.Ordinal) + 1;
        try
        {
            return JsonSerializer.Deserialize(output.AsSpan(start), type)
                ?? throw new JsonException("The answer is empty.");
        }
        catch (JsonException exception)
        {
            throw new DevTunnelsCliException(
                DevTunnelError.UnexpectedOutput,
                $"devtunnel {command} answered with something this client cannot read: {exception.Message}",
                innerException: exception
            );
        }
    }

    private static IEnumerable<string> WithoutLogo(IReadOnlyList<string> arguments) =>
        arguments.Append("--nologo");

    [LoggerMessage(1, LogLevel.Debug, "devtunnel {Command} ended with exit code {ExitCode}.")]
    private static partial void LogRan(ILogger logger, string command, int exitCode);

    [LoggerMessage(
        2,
        LogLevel.Warning,
        "devtunnel {Command} failed on attempt {Attempt} and is tried again: {Reason}"
    )]
    private static partial void LogRepeating(
        ILogger logger,
        string command,
        int attempt,
        string reason
    );

    [LoggerMessage(3, LogLevel.Debug, "devtunnel {Command} runs as process {ProcessId}.")]
    private static partial void LogStarted(ILogger logger, string command, int processId);

    private ProcessStartInfo CreateStartInfo(IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo(FindCli(), WithoutLogo(arguments))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = CliEncoding.Current,
            StandardErrorEncoding = CliEncoding.Current,
        };
        foreach ((string name, string? value) in options.Environment)
        {
            startInfo.Environment[name] = value;
        }

        return startInfo;
    }

    private string FindCli() => CliLocator.Find(options) ?? throw CliErrors.Missing();
}
