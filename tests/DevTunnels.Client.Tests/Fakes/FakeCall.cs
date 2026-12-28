using System.Globalization;

namespace DevTunnels.Client.Tests.Fakes;

/// <summary>One run of the fake CLI, which prints and exits as told.</summary>
internal sealed class FakeCall(
    IReadOnlyList<string> arguments,
    string input,
    StreamReader reader,
    StreamWriter writer
)
{
    /// <summary>Gets the arguments without the ones every command has.</summary>
    public IReadOnlyList<string> Arguments { get; } =
    [.. arguments.Where(static argument => argument is not ("--json" or "--nologo"))];

    /// <summary>Gets the arguments in one line.</summary>
    public string Command => string.Join(' ', Arguments);

    /// <summary>Gets the line that came through standard input.</summary>
    public string Input { get; } = input;

    /// <summary>Gets the value of an option, or null when it is missing.</summary>
    public string? Option(string name) => Options(name).FirstOrDefault();

    /// <summary>Gets the values of an option that is repeated.</summary>
    public IEnumerable<string> Options(string name) =>
        Arguments
            .Index()
            .Where(item => item.Item == name)
            .Select(item => Arguments[item.Index + 1]);

    public async Task PrintAsync(string text) => await WriteAsync('O', text);

    public async Task PrintErrorAsync(string text) => await WriteAsync('E', text);

    public Task ExitAsync(int exitCode = 0) =>
        writer.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"X{exitCode}"));

    /// <summary>Waits until the CLI is asked to stop, or is killed.</summary>
    /// <returns>Whether it was asked.</returns>
    public async Task<bool> WaitForInterruptAsync()
    {
        try
        {
            return await reader.ReadLineAsync() is "SIGINT";
        }
        catch (IOException)
        {
            return false;
        }
    }

    private async Task WriteAsync(char kind, string text)
    {
        foreach (string line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            await writer.WriteLineAsync($"{kind}{line}");
        }
    }
}
