#if !NET11_0_OR_GREATER
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Channels;

namespace DevTunnels.Client.Compatibility;

/// <summary>The members of the .NET 11 process API the library uses, for .NET 10.</summary>
internal static class ProcessExtensions
{
    extension(Process)
    {
        public static async Task<ProcessExitStatus> RunAsync(
            ProcessStartInfo startInfo,
            CancellationToken cancellationToken
        )
        {
            using Process process = Process.Start(startInfo) ?? throw NotStarted();
            bool canceled = false;
            try
            {
                await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                canceled = true;
                process.Kill();
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            }

            return new ProcessExitStatus(process.ExitCode, canceled);
        }

        public static async Task<ProcessTextOutput> RunAndCaptureTextAsync(
            ProcessStartInfo startInfo,
            CancellationToken cancellationToken
        )
        {
            using Process process = Process.Start(startInfo) ?? throw NotStarted();
            try
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);
                Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);
                _ = await Task.WhenAll(output, error).ConfigureAwait(false);
                await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                return new ProcessTextOutput(
                    new ProcessExitStatus(process.ExitCode, Canceled: false),
                    await output.ConfigureAwait(false),
                    await error.ConfigureAwait(false),
                    process.Id
                );
            }
            catch (OperationCanceledException)
            {
                process.Kill();
                throw;
            }
        }
    }

    extension(Process process)
    {
        public async Task<ProcessExitStatus> WaitForExitStatusAsync(
            CancellationToken cancellationToken = default
        )
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

            // .NET 10 reports a process ended by a signal as 128 plus the number of the signal.
            return new ProcessExitStatus(process.ExitCode, Canceled: false);
        }

        public async IAsyncEnumerable<ProcessOutputLine> ReadAllLinesAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            var lines = Channel.CreateUnbounded<ProcessOutputLine>(new() { SingleReader = true });
            Task pump = PumpAsync(process, lines.Writer, cancellationToken);
            await foreach (
                ProcessOutputLine line in lines
                    .Reader.ReadAllAsync(cancellationToken)
                    .ConfigureAwait(false)
            )
            {
                yield return line;
            }

            await pump.ConfigureAwait(false);
        }

        public bool Signal(PosixSignal signal)
        {
            // Asking for SIGINT is all the library does, and Windows has no signals in .NET 11 either.
            if (signal is not PosixSignal.SIGINT || OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException();
            }

            return !process.HasExited && SendSignal(process.Id, 2) is 0;
        }
    }

    private static InvalidOperationException NotStarted() => new("The process did not start.");

    private static async Task PumpAsync(
        Process process,
        ChannelWriter<ProcessOutputLine> lines,
        CancellationToken ct
    )
    {
        try
        {
            await Task.WhenAll(
                    ReadAsync(process.StandardOutput, isError: false),
                    ReadAsync(process.StandardError, isError: true)
                )
                .ConfigureAwait(false);
        }
        finally
        {
            lines.Complete();
        }

        async Task ReadAsync(StreamReader reader, bool isError)
        {
            while (await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
            {
                await lines
                    .WriteAsync(new ProcessOutputLine(line, isError), ct)
                    .ConfigureAwait(false);
            }
        }
    }

    [SuppressMessage(
        "Interoperability",
        "SYSLIB1054:Use 'LibraryImportAttribute' instead of 'DllImportAttribute'",
        Justification = "Two numbers need no generated marshalling."
    )]
    [DllImport("libc", EntryPoint = "kill", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern safe int SendSignal(int processId, int signal);
}
#endif
