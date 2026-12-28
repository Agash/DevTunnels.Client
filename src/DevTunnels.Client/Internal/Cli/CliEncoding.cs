using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace DevTunnels.Client.Internal.Cli;

/// <summary>
/// The encoding the CLI prints in. On Windows that is the code page of the console window it gets, which is the
/// system's OEM code page; elsewhere it is UTF-8.
/// </summary>
internal static class CliEncoding
{
    public static Encoding Current { get; } =
        OperatingSystem.IsWindows()
            ? CodePagesEncodingProvider.Instance.GetEncoding(GetOemCodePage()) ?? Encoding.UTF8
            : Encoding.UTF8;

    [SuppressMessage(
        "Interoperability",
        "SYSLIB1054:Use 'LibraryImportAttribute' instead of 'DllImportAttribute'",
        Justification = "One number needs no generated marshalling."
    )]
    [DllImport("kernel32.dll", EntryPoint = "GetOEMCP", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern safe int GetOemCodePage();
}
