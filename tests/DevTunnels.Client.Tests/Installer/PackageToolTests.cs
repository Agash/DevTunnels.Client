using System.Diagnostics;
using DevTunnels.Client.Installer;
using DevTunnels.Client.Installer.Internal;

namespace DevTunnels.Client.Tests.Installer;

[TestClass]
public sealed class PackageToolTests(TestContext testContext)
{
    [TestMethod]
    public void WinGet_NothingToDo_CountsAsDone()
    {
        var tool = PackageTool.WinGet("winget.exe");

        Assert.Contains(-1978335189, tool.Install.HarmlessExitCodes);
        Assert.Contains(-1978335212, tool.Uninstall.HarmlessExitCodes);
        Assert.AreEqual(DevTunnelCliSource.WinGet, tool.Source);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    [DataRow("echo exit 0", 0)]
    [DataRow("false", 1)]
    [DataRow("echo exit 7", 7)]
    public async Task InstallScript_Download_DecidesTheExitCode(string download, int expected)
    {
        ProcessStartInfo startInfo = PackageTool.InstallScript(download).Install.CreateStartInfo();
        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("bash is missing.");

        await process.WaitForExitAsync(testContext.CancellationToken);

        Assert.AreEqual(expected, process.ExitCode);
    }

    [TestMethod]
    public void FindSource_ThisComputer_HasTheOneForItsSystem()
    {
        DevTunnelCliSource? source = new DevTunnelCliInstaller().FindSource();

        if (source is { } found)
        {
            Assert.AreEqual(OperatingSystem.IsWindows(), found is DevTunnelCliSource.WinGet);
        }
    }
}
