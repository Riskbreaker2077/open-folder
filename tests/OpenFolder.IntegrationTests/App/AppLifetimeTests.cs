using System.Net;
using System.Net.Sockets;
using OpenFolder.App.Bootstrap;
using OpenFolder.App.Presentation;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;

namespace OpenFolder.IntegrationTests.App;

[TestClass]
public sealed class AppLifetimeTests
{
    [STATestMethod]
    public void FatalDialogUsesSafeSpanishMessageWithoutTechnicalPaths()
    {
        var dialog = new FatalErrorDialog(EngineFailureCode.Missing);

        StringAssert.Contains(dialog.Message, "componente");
        Assert.IsFalse(dialog.Message.Contains(":\\", StringComparison.Ordinal));
        Assert.AreEqual(EngineFailureCode.Missing, dialog.FailureCode);
        dialog.Close();
    }

    [TestMethod]
    public async Task ShutdownStopsOwnedEngineAndDeletesLease()
    {
        string repositoryRoot = FindRepositoryRoot();
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.AppLifetimeTests",
            Guid.NewGuid().ToString("N"));
        string shared = Path.Combine(testRoot, "Shared");
        string runtime = Path.Combine(testRoot, "runtime");
        string leasePath = Path.Combine(runtime, "engine-lease.json");
        Directory.CreateDirectory(shared);
        EngineLeaseStore leaseStore = new(leasePath);
        var group = new EngineGroup(
            Path.Combine(repositoryRoot, "engines", "hfs"),
            runtime,
            leaseStore);
        var mdns = new WindowsMdnsPublisher();
        var inventory = new WindowsNetworkInventory();
        var single = SingleInstanceCoordinator.Acquire(
            Guid.NewGuid().ToString("N"),
            () => { });
        var lifetime = new AppLifetimeCoordinator(
            group,
            mdns,
            inventory,
            single);
        int port = GetAvailableLoopbackPort();
        EngineGroupResult started = await group.StartAsync(
            shared,
            port,
            [LoopbackCandidate()],
            diagnosticMode: true);
        Assert.AreEqual(EngineGroupStatus.Started, started.Status);

        await lifetime.ShutdownAsync();

        Assert.IsNull(await leaseStore.LoadAsync());
        using var client = new TcpClient();
        await Assert.ThrowsAsync<SocketException>(
            () => client.ConnectAsync(IPAddress.Loopback, port));
        await lifetime.DisposeAsync();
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
