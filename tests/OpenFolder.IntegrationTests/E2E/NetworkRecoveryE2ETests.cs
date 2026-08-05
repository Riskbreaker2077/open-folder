using System.Diagnostics;
using System.Net;
using OpenFolder.App.Bootstrap;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;
using OpenFolder.Core.Settings;

namespace OpenFolder.IntegrationTests.E2E;

[TestClass]
public sealed class NetworkRecoveryE2ETests
{
    [TestMethod]
    public async Task ReconcileMovesFromNoNetworkToSharingAndBackWithoutStaleLease()
    {
        string testRoot = CreateTestRoot();
        string shared = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(shared);
        var candidates = new List<NetworkCandidate>();
        var observed = new List<RuntimeState>();
        EngineLeaseStore leaseStore = new(
            Path.Combine(testRoot, "runtime", "engine-lease.json"));
        await using var group = new EngineGroup(
            Path.Combine(FindRepositoryRoot(), "engines", "hfs"),
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        AppSettings settings = AppSettings.CreateDefault(
            Path.Combine(testRoot, "Documents")) with
        {
            SharedFolder = shared,
        };
        await using var reconciler = new NetworkReconciler(
            group,
            () => candidates,
            () => settings,
            (alias, port, _, _) => Task.FromResult(
                new MdnsPublishResult(
                    MdnsPublishStatus.Published,
                    new Uri($"http://{alias}.local:{port}/"))),
            _ => Task.CompletedTask,
            snapshot => observed.Add(snapshot.State),
            diagnosticMode: true);

        RuntimeSnapshot noNetwork = await reconciler.ReconcileAsync();
        Assert.AreEqual(RuntimeState.NoPrivateNetwork, noNetwork.State);

        candidates.Add(LoopbackCandidate());
        RuntimeSnapshot sharing = await reconciler.ReconcileAsync();
        Assert.AreEqual(RuntimeState.Sharing, sharing.State);
        // No responder is wired here, so the alias stays unavailable while
        // the DNS-SD address by computer name is still announced.
        Assert.AreEqual(AliasStatus.Unavailable, sharing.AliasStatus);
        Assert.IsNull(sharing.AliasAddress);
        // The DNS-SD address carries the .local suffix; the router-resolved
        // one does not.
        Assert.AreEqual(
            new Uri(
                $"http://{Environment.MachineName.ToLowerInvariant()}.local:{sharing.PrimaryIpAddress!.Port}/"),
            sharing.MdnsAddress);
        Assert.AreEqual(
            ComputerNameAddress.Build(
                Environment.MachineName,
                sharing.PrimaryIpAddress!.Port),
            sharing.ComputerNameAddress);
        Assert.IsNotNull(await leaseStore.LoadAsync());

        candidates.Clear();
        RuntimeSnapshot removed = await reconciler.ReconcileAsync();
        Assert.AreEqual(RuntimeState.NoPrivateNetwork, removed.State);
        Assert.IsNull(await leaseStore.LoadAsync());
        CollectionAssert.Contains(observed, RuntimeState.Starting);
        CollectionAssert.Contains(observed, RuntimeState.Sharing);
        await DeleteWithRetryAsync(testRoot);
    }

    [TestMethod]
    public async Task UnexpectedOwnedEngineExitRemovesPublishedAddresses()
    {
        string testRoot = CreateTestRoot();
        string shared = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(shared);
        RuntimeSnapshot? observed = null;
        EngineLeaseStore leaseStore = new(
            Path.Combine(testRoot, "runtime", "engine-lease.json"));
        await using var group = new EngineGroup(
            Path.Combine(FindRepositoryRoot(), "engines", "hfs"),
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        AppSettings settings = AppSettings.CreateDefault(
            Path.Combine(testRoot, "Documents")) with
        {
            SharedFolder = shared,
        };
        bool unpublished = false;
        await using var reconciler = new NetworkReconciler(
            group,
            () => [LoopbackCandidate()],
            () => settings,
            (alias, port, _, _) => Task.FromResult(
                new MdnsPublishResult(
                    MdnsPublishStatus.Published,
                    new Uri($"http://{alias}.local:{port}/"))),
            _ =>
            {
                unpublished = true;
                return Task.CompletedTask;
            },
            snapshot => observed = snapshot,
            diagnosticMode: true);
        RuntimeSnapshot sharing = await reconciler.ReconcileAsync();
        Assert.AreEqual(RuntimeState.Sharing, sharing.State);
        unpublished = false;
        using (Process process = Process.GetProcessById(
            group.ActiveLease!.Members[0].ProcessId))
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }

        RuntimeSnapshot health = await reconciler.CheckHealthAsync();

        Assert.AreEqual(RuntimeState.Error, health.State);
        Assert.AreEqual(EngineFailureCode.Exited, health.LastFailure);
        Assert.IsTrue(unpublished);
        Assert.AreEqual(RuntimeState.Error, observed!.State);
        await group.StopAsync();
        await DeleteWithRetryAsync(testRoot);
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

    private static string CreateTestRoot()
    {
        return Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.NetworkRecoveryTests",
            Guid.NewGuid().ToString("N"));
    }

    private static async Task DeleteWithRetryAsync(string path)
    {
        for (int attempt = 0; attempt < 10 && Directory.Exists(path); attempt++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
            }
            catch (IOException) when (attempt < 9)
            {
                await Task.Delay(100);
            }
        }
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

        throw new InvalidOperationException(
            "No se encontró la raíz del repositorio.");
    }
}
