namespace DevTunnels.Client.Installer.Internal;

/// <summary>A way to install the CLI, with its commands.</summary>
internal sealed record PackageTool(
    DevTunnelCliSource Source,
    PackageCommand Install,
    PackageCommand Uninstall,
    IReadOnlyList<string> InstalledPaths
)
{
    private const string WinGetId = "Microsoft.devtunnel";
    private const string ScriptUri = "https://aka.ms/DevTunnelCliInstall";

    // APPINSTALLER_CLI_ERROR_UPDATE_NOT_APPLICABLE: the latest version is installed already.
    private const int WinGetUpToDate = unchecked((int)0x8A15002B);

    // APPINSTALLER_CLI_ERROR_NO_APPLICATIONS_FOUND: the package is not installed.
    private const int WinGetNotInstalled = unchecked((int)0x8A150014);

    // A program started from the macOS desktop does not have Homebrew in its PATH.
    private static readonly string[] _homebrewFolders = ["/opt/homebrew/bin", "/usr/local/bin"];

    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>Finds the tool this computer has.</summary>
    public static PackageTool? Find()
    {
        if (OperatingSystem.IsWindows())
        {
            return FindProgram("winget.exe") is { } winGet ? WinGet(winGet) : null;
        }

        if (
            OperatingSystem.IsMacOS()
            && _homebrewFolders
                .Select(static folder => Path.Combine(folder, "brew"))
                .FirstOrDefault(File.Exists)
                is { } brew
        )
        {
            return Homebrew(brew);
        }

        return (FindProgram("curl"), FindProgram("wget")) switch
        {
            ({ } curl, _) => InstallScript($"'{curl}' -fsSL {ScriptUri}"),
            (null, { } wget) => InstallScript($"'{wget}' -qO- {ScriptUri}"),
            _ => null,
        };
    }

    // The user's own copy needs no administrator.
    public static PackageTool WinGet(string program) =>
        new(
            DevTunnelCliSource.WinGet,
            new PackageCommand(
                program,
                [
                    "install",
                    "--id",
                    WinGetId,
                    "--exact",
                    "--scope",
                    "user",
                    "--silent",
                    "--disable-interactivity",
                    "--accept-source-agreements",
                    "--accept-package-agreements",
                ],
                WinGetUpToDate
            ),
            new PackageCommand(
                program,
                [
                    "uninstall",
                    "--id",
                    WinGetId,
                    "--exact",
                    "--scope",
                    "user",
                    "--silent",
                    "--disable-interactivity",
                    "--accept-source-agreements",
                ],
                WinGetNotInstalled
            ),
            [
                Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft",
                    "WinGet",
                    "Links",
                    "devtunnel.exe"
                ),
            ]
        );

    // Homebrew updates a cask only when asked to, and fails to do so for one that is missing.
    public static PackageTool Homebrew(string program) =>
        new(
            DevTunnelCliSource.Homebrew,
            Shell(
                $"if '{program}' list --cask devtunnel >/dev/null 2>&1; then '{program}' upgrade --cask devtunnel; else '{program}' install --cask devtunnel; fi"
            ),
            Shell(
                $"if '{program}' list --cask devtunnel >/dev/null 2>&1; then '{program}' uninstall --cask devtunnel; fi"
            ),
            [.. _homebrewFolders.Select(static folder => Path.Combine(folder, "devtunnel"))]
        );

    // pipefail makes a failed download fail the command, which would otherwise run an empty script with success.
    public static PackageTool InstallScript(string download) =>
        new(
            DevTunnelCliSource.InstallScript,
            Shell($"set -o pipefail; {download} | bash"),
            Shell("rm -f \"$HOME/bin/devtunnel\""),
            [Path.Combine(Home, "bin", "devtunnel")]
        );

    private static PackageCommand Shell(string script) => new("bash", ["-c", script]);

    private static string? FindProgram(string name) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(
                Path.PathSeparator,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
            .Select(folder => Path.Combine(folder, name))
            .FirstOrDefault(File.Exists);
}
