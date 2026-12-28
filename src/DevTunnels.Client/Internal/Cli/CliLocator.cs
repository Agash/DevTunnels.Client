namespace DevTunnels.Client.Internal.Cli;

/// <summary>Finds the CLI.</summary>
internal static class CliLocator
{
    private const string PathVariable = "DEVTUNNEL_CLI_PATH";

    private static string FileName => OperatingSystem.IsWindows() ? "devtunnel.exe" : "devtunnel";

    /// <summary>Gets the path of the CLI, or null when it is not installed.</summary>
    public static string? Find(DevTunnelsClientOptions options)
    {
        string? chosen = options.CliPath ?? Environment.GetEnvironmentVariable(PathVariable);
        return string.IsNullOrWhiteSpace(chosen)
            ? InstallLocations()
                .Concat(SearchPath())
                .Select(static folder => Path.Combine(folder, FileName))
                .FirstOrDefault(File.Exists)
            : ResolveChosen(chosen.Trim());
    }

    // A path is taken as it is; a bare name is looked up like a shell would.
    private static string? ResolveChosen(string chosen) =>
        Path.GetFileName(chosen) == chosen
            ? SearchPath()
                .Select(folder => Path.Combine(folder, chosen))
                .Prepend(chosen)
                .FirstOrDefault(File.Exists)
            : Existing(chosen);

    private static string? Existing(string path) => File.Exists(path) ? path : null;

    // Where WinGet, Homebrew and the install script put it. A program started before the installation does not have
    // these in its PATH yet, and one started from the macOS desktop never has.
    private static IEnumerable<string> InstallLocations()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsWindows())
        {
            string local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData
            );
            yield return Path.Combine(local, "Microsoft", "WinGet", "Links");
            yield return Path.Combine(local, "Microsoft", "DevTunnels");
            yield return Path.Combine(home, ".devtunnels", "bin");
        }
        else
        {
            yield return "/opt/homebrew/bin";
            yield return "/usr/local/bin";
            yield return Path.Combine(home, ".local", "bin");
        }

        yield return Path.Combine(home, "bin");
    }

    private static string[] SearchPath() =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(
            Path.PathSeparator,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
}
