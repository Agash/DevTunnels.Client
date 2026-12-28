using System.Diagnostics;
using System.Text;

namespace DevTunnels.Client.Installer.Internal;

/// <summary>A command of a package tool.</summary>
/// <param name="FileName">The program.</param>
/// <param name="Arguments">Its arguments.</param>
/// <param name="HarmlessExitCodes">Codes that say there was nothing to do.</param>
internal sealed record PackageCommand(
    string FileName,
    IReadOnlyList<string> Arguments,
    params IReadOnlyList<int> HarmlessExitCodes
)
{
    public ProcessStartInfo CreateStartInfo()
    {
        var startInfo = new ProcessStartInfo(FileName, Arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        startInfo.Environment["HOMEBREW_NO_AUTO_UPDATE"] = "1";
        startInfo.Environment["HOMEBREW_NO_ENV_HINTS"] = "1";
        return startInfo;
    }
}
