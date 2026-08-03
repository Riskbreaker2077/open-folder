using System.Net;
using System.Net.Sockets;
using OpenFolder.Core.Engine;

namespace OpenFolder.IntegrationTests.Engine;

[TestClass]
public sealed class HfsProcessTests
{
    [TestMethod]
    public async Task StartAndStopAsyncOwnsAHiddenLoopbackProcess()
    {
        string repositoryRoot = FindRepositoryRoot();
        string executable = Path.Combine(repositoryRoot, "engines", "hfs", "hfs.exe");
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.HfsTests",
            Guid.NewGuid().ToString("N"));
        string sharedFolder = Path.Combine(testRoot, "Shared");
        string workingDirectory = Path.Combine(testRoot, "Runtime");
        Directory.CreateDirectory(sharedFolder);
        await File.WriteAllTextAsync(Path.Combine(sharedFolder, "marker.txt"), "ready");
        int port = GetAvailableLoopbackPort();
        HfsConfig config = HfsConfig.Create(
            sharedFolder,
            IPAddress.Loopback,
            port,
            diagnosticMode: true);
        string configPath = await HfsConfigWriter.WriteAsync(workingDirectory, config);
        using var probe = new HfsHealthProbe();

        await using HfsProcess process = HfsProcess.Start(
            executable,
            workingDirectory,
            configPath);
        HfsHealthResult health = await probe.WaitUntilReadyAsync(
            new Uri($"http://127.0.0.1:{port}/"),
            "3.2.2",
            TimeSpan.FromSeconds(5));

        Assert.IsTrue(health.IsHealthy, health.ErrorCode);
        Assert.IsFalse(process.HasExited);
        Assert.IsGreaterThan(0, process.ProcessId);

        await process.StopAsync(TimeSpan.FromSeconds(5));

        Assert.IsTrue(process.HasExited);
        using var client = new TcpClient();
        await Assert.ThrowsAsync<SocketException>(
            () => client.ConnectAsync(IPAddress.Loopback, port));
        Directory.Delete(testRoot, recursive: true);
    }

    private static int GetAvailableLoopbackPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OpenFolder.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        Assert.Fail("No se encontró la raíz del repositorio.");
        return "";
    }
}
