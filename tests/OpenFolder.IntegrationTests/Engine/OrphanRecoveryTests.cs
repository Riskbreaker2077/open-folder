using System.Net;
using System.Net.Sockets;
using OpenFolder.Core.Engine;

namespace OpenFolder.IntegrationTests.Engine;

[TestClass]
public sealed class OrphanRecoveryTests
{
    [TestMethod]
    public async Task RecoverAsyncStopsOnlyFullyVerifiedHfsProcess()
    {
        string repositoryRoot = FindRepositoryRoot();
        string executable = Path.Combine(repositoryRoot, "engines", "hfs", "hfs.exe");
        string engineSha256 = (
            await EngineManifest.LoadAsync(
                Path.Combine(repositoryRoot, "engines", "hfs", "manifest.json")))
            .ExecutableSha256;
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.OrphanTests",
            Guid.NewGuid().ToString("N"));
        string sharedFolder = Path.Combine(testRoot, "Shared");
        string workingDirectory = Path.Combine(testRoot, "instances", "loopback");
        Directory.CreateDirectory(sharedFolder);
        int port = GetAvailableLoopbackPort();
        string configPath = await HfsConfigWriter.WriteAsync(
            workingDirectory,
            HfsConfig.Create(
                sharedFolder,
                IPAddress.Loopback,
                port,
                diagnosticMode: true));

        await using HfsProcess process = HfsProcess.Start(
            executable,
            workingDirectory,
            configPath);
        var lease = new EngineLease
        {
            SchemaVersion = 1,
            AppInstanceId = Guid.NewGuid(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            EngineVersion = "3.2.2",
            EngineSha256 = engineSha256,
            ExternalPort = port,
            Members =
            [
                new EngineMember
                {
                    ProcessId = process.ProcessId,
                    ProcessStartedAtUtc = process.StartedAtUtc,
                    ExecutablePath = executable,
                    InterfaceId = "loopback-test",
                    ListenAddress = IPAddress.Loopback.ToString(),
                    WorkingDirectory = workingDirectory,
                },
            ],
        };

        OrphanRecoveryResult result = await OrphanRecovery.RecoverAsync(
            lease,
            Path.Combine(repositoryRoot, "engines", "hfs"));

        Assert.AreEqual(OrphanRecoveryStatus.Recovered, result.Status);
        Assert.IsTrue(process.HasExited);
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
