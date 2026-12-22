using DevTunnels.Client.Hosting;
using DevTunnels.Client.Internal;
using DevTunnels.Client.Internal.Process;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevTunnels.Client.Tests;

[TestClass]
public sealed class SystemProcessExecutorTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task HostSession_CanceledWaits_LeaveTheSessionRunningAndStoppable()
    {
        // A process that outlives the test unless it is stopped.
        ProcessSpec longRunning = OperatingSystem.IsWindows()
            ? new(
                "ping",
                ["-n", "120", "127.0.0.1"],
                UseShellExecute: false,
                WorkingDirectory: null
            )
            : new("sleep", ["120"], UseShellExecute: false, WorkingDirectory: null);
        IRunningProcess process = await new SystemProcessExecutor().StartAsync(
            longRunning,
            CancellationToken.None
        );
        await using DevTunnelHostSession session = new(
            process,
            new DevTunnelHostStartOptions(),
            NullLogger.Instance
        );
        using CancellationTokenSource canceled = new();
        await canceled.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await session.WaitForReadyAsync(canceled.Token)
        );
        _ = await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await session.WaitForExitAsync(canceled.Token)
        );
        Assert.AreEqual(DevTunnelHostState.Starting, session.State);
        Assert.IsNull(process.ExitCode);

        await session.StopAsync(TestContext.CancellationToken);

        Assert.IsNotNull(process.ExitCode);
    }
}
