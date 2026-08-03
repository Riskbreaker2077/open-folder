using System.Net;
using System.Net.Sockets;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;

namespace OpenFolder.IntegrationTests.Engine;

[TestClass]
public sealed class EngineGroupTests
{
    private string testRoot = null!;
    private string sharedFolder = null!;
    private string engineDirectory = null!;
    private EngineLeaseStore leaseStore = null!;

    [TestInitialize]
    public void Initialize()
    {
        string repositoryRoot = FindRepositoryRoot();
        engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.EngineGroupTests",
            Guid.NewGuid().ToString("N"));
        sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);
        File.WriteAllText(Path.Combine(sharedFolder, "marker.txt"), "ready");
        leaseStore = new EngineLeaseStore(
            Path.Combine(testRoot, "runtime", "engine-lease.json"));
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        for (int attempt = 0; attempt < 10 && Directory.Exists(testRoot); attempt++)
        {
            try
            {
                Directory.Delete(testRoot, recursive: true);
            }
            catch (IOException) when (attempt < 9)
            {
                await Task.Delay(100);
            }
        }
    }

    [TestMethod]
    public async Task StartAsyncPublishesLeaseOnlyAfterHealthAndStopClosesSocket()
    {
        int port = GetAvailableLoopbackPort();
        await using var group = CreateGroup();

        EngineGroupResult result = await group.StartAsync(
            sharedFolder,
            port,
            [LoopbackCandidate()],
            diagnosticMode: true);

        Assert.AreEqual(EngineGroupStatus.Started, result.Status);
        Assert.AreEqual(RuntimeState.Sharing, result.Snapshot.State);
        Assert.IsNotNull(result.Lease);
        Assert.AreEqual(port, result.Lease.ExternalPort);
        Assert.HasCount(1, result.Lease.Members);
        Assert.IsNotNull(await leaseStore.LoadAsync());

        using (var client = new TcpClient())
        {
            await client.ConnectAsync(IPAddress.Loopback, port);
            Assert.IsTrue(client.Connected);
        }

        EngineGroupResult stopped = await group.StopAsync();

        Assert.AreEqual(EngineGroupStatus.Stopped, stopped.Status);
        Assert.IsNull(await leaseStore.LoadAsync());
        using var afterStop = new TcpClient();
        await Assert.ThrowsAsync<SocketException>(
            () => afterStop.ConnectAsync(IPAddress.Loopback, port));
    }

    [TestMethod]
    public async Task StartAsyncUsesFallbackWhenPreferredPortIsOccupied()
    {
        var occupied = new TcpListener(IPAddress.Loopback, 0);
        occupied.Start();
        int preferred = ((IPEndPoint)occupied.LocalEndpoint).Port;
        await using var group = CreateGroup();
        try
        {
            EngineGroupResult result = await group.StartAsync(
                sharedFolder,
                preferred,
                [LoopbackCandidate()],
                diagnosticMode: true);

            Assert.AreEqual(EngineGroupStatus.Started, result.Status);
            Assert.IsNotNull(result.Lease);
            Assert.AreNotEqual(preferred, result.Lease.ExternalPort);
            Assert.AreEqual(
                result.Lease.ExternalPort,
                result.Snapshot.PrimaryIpAddress!.Port);
        }
        finally
        {
            occupied.Stop();
        }
    }

    [TestMethod]
    public async Task StartAsyncWithoutInterfacesReturnsNoPrivateNetwork()
    {
        await using var group = CreateGroup();

        EngineGroupResult result = await group.StartAsync(
            sharedFolder,
            8080,
            Array.Empty<NetworkCandidate>());

        Assert.AreEqual(EngineGroupStatus.NoPrivateNetwork, result.Status);
        Assert.AreEqual(RuntimeState.NoPrivateNetwork, result.Snapshot.State);
        Assert.IsNull(result.Lease);
        Assert.IsNull(await leaseStore.LoadAsync());
    }

    [TestMethod]
    public async Task StartAsyncWithMissingEngineFailsWithoutLease()
    {
        await using var group = new EngineGroup(
            Path.Combine(testRoot, "missing-engine"),
            Path.Combine(testRoot, "runtime"),
            leaseStore);

        EngineGroupResult result = await group.StartAsync(
            sharedFolder,
            8080,
            [LoopbackCandidate()],
            diagnosticMode: true);

        Assert.AreEqual(EngineGroupStatus.Failed, result.Status);
        Assert.AreEqual(EngineFailureCode.Missing, result.FailureCode);
        Assert.IsNull(await leaseStore.LoadAsync());
    }

    private EngineGroup CreateGroup()
    {
        return new EngineGroup(
            engineDirectory,
            Path.Combine(testRoot, "runtime"),
            leaseStore);
    }

    private static NetworkCandidate LoopbackCandidate()
    {
        return new NetworkCandidate
        {
            InterfaceId = "diagnostic-loopback",
            Address = IPAddress.Loopback,
            IsUp = true,
            Profile = NetworkProfile.Private,
            HasGateway = true,
            Kind = NetworkInterfaceKind.Loopback,
            Metric = 1,
            InterfaceIndex = 1,
        };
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
