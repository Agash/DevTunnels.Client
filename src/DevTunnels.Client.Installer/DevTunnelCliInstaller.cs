using System.ComponentModel;
using System.Diagnostics;
using DevTunnels.Client.Installer.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevTunnels.Client.Installer;

/// <summary>Installs, updates and removes the <c>devtunnel</c> CLI for the current user.</summary>
/// <param name="options">How long it may take.</param>
/// <param name="logger">Receives what the installer does.</param>
/// <param name="timeProvider">The clock for the timeout.</param>
public sealed partial class DevTunnelCliInstaller(
    DevTunnelCliInstallerOptions? options = null,
    ILogger<DevTunnelCliInstaller>? logger = null,
    TimeProvider? timeProvider = null
) : IDevTunnelCliInstaller
{
    private readonly TimeSpan _timeout = (options ?? new DevTunnelCliInstallerOptions()).Timeout;
    private readonly ILogger _logger = logger ?? NullLogger<DevTunnelCliInstaller>.Instance;
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    /// <inheritdoc/>
    public DevTunnelCliSource? FindSource() => PackageTool.Find()?.Source;

    /// <inheritdoc/>
    public async Task<DevTunnelCliInstallation> InstallAsync(
        CancellationToken cancellationToken = default
    )
    {
        PackageTool tool = FindTool();
        await RunAsync(tool, tool.Install, cancellationToken).ConfigureAwait(false);
        string? path = tool.InstalledPaths.FirstOrDefault(File.Exists);
        LogInstalled(_logger, tool.Source, path);
        return new DevTunnelCliInstallation(tool.Source, path);
    }

    /// <inheritdoc/>
    public async Task UninstallAsync(CancellationToken cancellationToken = default)
    {
        PackageTool tool = FindTool();
        await RunAsync(tool, tool.Uninstall, cancellationToken).ConfigureAwait(false);
        LogUninstalled(_logger, tool.Source);
    }

    private static PackageTool FindTool() =>
        PackageTool.Find()
        ?? throw new DevTunnelCliInstallException(
            OperatingSystem.IsWindows()
                ? "WinGet is missing. Install the App Installer from the Microsoft Store, or the devtunnel CLI by hand."
                : "Neither curl nor wget is there. Install one of them, or the devtunnel CLI by hand."
        );

    [LoggerMessage(1, LogLevel.Information, "Running {Source} to {Action} the devtunnel CLI.")]
    private static partial void LogRunning(
        ILogger logger,
        DevTunnelCliSource source,
        string action
    );

    [LoggerMessage(2, LogLevel.Information, "{Source} installed the devtunnel CLI at {Path}.")]
    private static partial void LogInstalled(
        ILogger logger,
        DevTunnelCliSource source,
        string? path
    );

    [LoggerMessage(3, LogLevel.Information, "{Source} removed the devtunnel CLI.")]
    private static partial void LogUninstalled(ILogger logger, DevTunnelCliSource source);

    private async Task RunAsync(PackageTool tool, PackageCommand command, CancellationToken ct)
    {
        using var timeout = new CancellationTokenSource(_timeout, _time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
        LogRunning(_logger, tool.Source, command.Arguments[0]);
        try
        {
            ProcessTextOutput output = await Process
                .RunAndCaptureTextAsync(command.CreateStartInfo(), either.Token)
                .ConfigureAwait(false);
            int exitCode = output.ExitStatus.ExitCode;
            if (exitCode is not 0 && !command.HarmlessExitCodes.Contains(exitCode))
            {
                string text = string.IsNullOrWhiteSpace(output.StandardError)
                    ? output.StandardOutput
                    : output.StandardError;
                throw new DevTunnelCliInstallException(tool.Source, exitCode, text.Trim());
            }
        }
        catch (OperationCanceledException exception) when (!ct.IsCancellationRequested)
        {
            throw new DevTunnelCliInstallException(
                $"{tool.Source} did not finish within {_timeout}.",
                exception
            );
        }
        catch (Win32Exception exception)
        {
            throw new DevTunnelCliInstallException(
                $"{tool.Source} could not be started.",
                exception
            );
        }
    }
}
