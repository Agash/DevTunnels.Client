using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using DevTunnels.Client.Hosting;
using DevTunnels.Client.Internal.Cli;
using Microsoft.Extensions.Logging;

namespace DevTunnels.Client.Internal.Hosting;

/// <summary>A running CLI, followed through what it prints.</summary>
internal abstract partial class RelayProcess<TStatus>(
    Process process,
    TStatus status,
    DevTunnelRelayOptions options,
    ILogger logger,
    TimeProvider time
) : IDevTunnelRelay<TStatus>
    where TStatus : DevTunnelRelayStatus
{
    private const int KeptErrorLines = 20;

    // The CLI takes about a second to close the tunnel.
    private static readonly TimeSpan _goodbye = TimeSpan.FromSeconds(5);

    private readonly Process _process = process;
    private readonly Action<DevTunnelOutputLine>? _output = options.Output;
    private readonly Lock _gate = new();
    private readonly Queue<string> _errors = new();
    private readonly Channel<DevTunnelStatusChangedEventArgs<TStatus>> _changes =
        Channel.CreateUnbounded<DevTunnelStatusChangedEventArgs<TStatus>>(
            new() { SingleReader = true }
        );

    private TaskCompletionSource _changed = NewSignal();
    private TStatus _status = status;
    private string? _stopReason;
    private int _exitCode;
    private bool _isDisposed;

    public event EventHandler<DevTunnelStatusChangedEventArgs<TStatus>>? StatusChanged;

    public TStatus Status
    {
        get
        {
            lock (_gate)
            {
                return _status;
            }
        }
    }

    public int ProcessId { get; } = process.Id;

    public Task Completion { get; private set; } = Task.CompletedTask;

    protected ILogger Logger { get; } = logger;

    protected TimeProvider Time { get; } = time;

    /// <summary>Gets a value indicating whether the CLI ended by itself, after cleaning up.</summary>
    protected bool HasCleanedUp { get; private set; }

    /// <summary>Gets the command, for messages.</summary>
    protected abstract string Command { get; }

    /// <summary>Starts to follow the CLI.</summary>
    public void Follow()
    {
        _ = RaiseChangesAsync();
        Completion = FollowAsync();
    }

    public async Task<TStatus> WaitForConnectedAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            TStatus current;
            Task changed;
            lock (_gate)
            {
                current = _status;
                changed = _changed.Task;
            }

            switch (current.State)
            {
                case DevTunnelRelayState.Connected:
                    return current;
                case DevTunnelRelayState.TakenOver:
                    throw new DevTunnelsCliException(
                        DevTunnelError.TakenOver,
                        "Another host has taken over the tunnel."
                    );
                case DevTunnelRelayState.Stopped:
                    throw StoppedException(current);
                default:
                    await changed.WaitAsync(cancellationToken).ConfigureAwait(false);
                    break;
            }
        }
    }

    public virtual async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!Completion.IsCompleted && !OperatingSystem.IsWindows())
        {
            await SayGoodbyeAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!Completion.IsCompleted)
        {
            // Windows has no way to ask a program without a window of its own to stop.
            _process.Kill(entireProcessTree: true);
        }

        await Completion.ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, value: true))
        {
            return;
        }

        await DisposeCoreAsync().ConfigureAwait(false);
        _process.Dispose();
    }

    protected virtual async ValueTask DisposeCoreAsync() => await StopAsync().ConfigureAwait(false);

    /// <summary>Works out the status after a signal.</summary>
    protected abstract TStatus Apply(TStatus status, RelaySignal signal);

    /// <summary>Copies a status with another state.</summary>
    protected abstract TStatus With(TStatus status, DevTunnelRelayState state, string? reason);

    /// <summary>Changes the status and tells everyone who waits for it.</summary>
    protected TStatus Update(Func<TStatus, TStatus> change)
    {
        lock (_gate)
        {
            TStatus previous = _status;
            TStatus current = change(previous);
            if (current == previous)
            {
                return previous;
            }

            _status = current;
            _ = _changes.Writer.TryWrite(new(previous, current));
            _changed.SetResult();
            _changed = NewSignal();
            return current;
        }
    }

    /// <summary>Stops the CLI for a reason of our own.</summary>
    protected Task StopAsync(string reason, CancellationToken ct)
    {
        _stopReason = reason;
        return StopAsync(ct);
    }

    private static TaskCompletionSource NewSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    [LoggerMessage(
        20,
        LogLevel.Information,
        "devtunnel {Command} (process {ProcessId}) has stopped with exit code {ExitCode}."
    )]
    private static partial void LogStopped(
        ILogger logger,
        string command,
        int processId,
        int exitCode
    );

    [LoggerMessage(
        21,
        LogLevel.Warning,
        "devtunnel {Command} (process {ProcessId}) did not stop when asked to and is ended."
    )]
    private static partial void LogKilled(ILogger logger, string command, int processId);

    [LoggerMessage(22, LogLevel.Error, "A handler of devtunnel {Command} failed.")]
    private static partial void LogHandlerFailed(
        ILogger logger,
        Exception exception,
        string command
    );

    // Called once the status is Stopped, which comes after the exit code.
    private DevTunnelsCliException StoppedException(TStatus status) =>
        _stopReason is null && _exitCode > 0
            ? CliErrors.From(Command, _exitCode, status.Reason ?? "")
            : new DevTunnelsCliException(
                DevTunnelError.Failed,
                status.Reason ?? $"devtunnel {Command} has stopped.",
                _exitCode
            );

    private async Task SayGoodbyeAsync(CancellationToken ct)
    {
        _ = _process.Signal(PosixSignal.SIGINT);
        try
        {
            await Completion.WaitAsync(_goodbye, Time, ct).ConfigureAwait(false);
        }
        catch (Exception exception)
            when (exception is TimeoutException or OperationCanceledException)
        {
            LogKilled(Logger, Command, ProcessId);
        }
    }

    private async Task FollowAsync()
    {
        await foreach (ProcessOutputLine line in _process.ReadAllLinesAsync().ConfigureAwait(false))
        {
            TellOutput(line);
            if (line.StandardError)
            {
                Remember(line.Content);
            }
            else if (RelayOutput.Read(line.Content) is { } signal)
            {
                _ = Update(status => Apply(status, signal));
            }
        }

        ProcessExitStatus exit = await _process.WaitForExitStatusAsync().ConfigureAwait(false);
        _exitCode = exit.ExitCode;
        HasCleanedUp = exit is { ExitCode: 0, Signal: null };
        LogStopped(Logger, Command, ProcessId, exit.ExitCode);
        string error = CliErrors.Summarize(string.Join('\n', _errors));
        _ = Update(status =>
            With(
                status,
                DevTunnelRelayState.Stopped,
                _stopReason ?? (error.Length > 0 ? error : null)
            )
        );
        _changes.Writer.Complete();
    }

    private void Remember(string error)
    {
        if (_errors.Count == KeptErrorLines)
        {
            _ = _errors.Dequeue();
        }

        _errors.Enqueue(error);
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "The callback is the caller's; its fault must not end the tunnel."
    )]
    private void TellOutput(ProcessOutputLine line)
    {
        try
        {
            _output?.Invoke(new DevTunnelOutputLine(line.Content, line.StandardError));
        }
        catch (Exception exception)
        {
            LogHandlerFailed(Logger, exception, Command);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "The handlers are the caller's; their faults must not hide later changes."
    )]
    private async Task RaiseChangesAsync()
    {
        await foreach (
            DevTunnelStatusChangedEventArgs<TStatus> change in _changes
                .Reader.ReadAllAsync()
                .ConfigureAwait(false)
        )
        {
            try
            {
                StatusChanged?.Invoke(this, change);
            }
            catch (Exception exception)
            {
                LogHandlerFailed(Logger, exception, Command);
            }
        }
    }
}
