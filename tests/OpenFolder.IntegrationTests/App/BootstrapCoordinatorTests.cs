using System.Net;
using OpenFolder.App.Bootstrap;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;
using OpenFolder.Core.Settings;

namespace OpenFolder.IntegrationTests.App;

[TestClass]
public sealed class BootstrapCoordinatorTests
{
    private string testRoot = null!;
    private string documents = null!;
    private string settingsPath = null!;
    private string leasePath = null!;
    private string repositoryRoot = null!;

    [TestInitialize]
    public void Initialize()
    {
        repositoryRoot = FindRepositoryRoot();
        testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.BootstrapTests",
            Guid.NewGuid().ToString("N"));
        documents = Path.Combine(testRoot, "Documents");
        settingsPath = Path.Combine(testRoot, "settings.json");
        leasePath = Path.Combine(testRoot, "runtime", "engine-lease.json");
        Directory.CreateDirectory(documents);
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
    public async Task MissingEngineNeverAuthorizesMainWindow()
    {
        EngineLeaseStore leaseStore = new(leasePath);
        await using var group = new EngineGroup(
            Path.Combine(testRoot, "missing-engine"),
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        BootstrapCoordinator bootstrap = CreateBootstrap(
            group,
            leaseStore,
            Path.Combine(testRoot, "missing-engine"),
            []);

        BootstrapResult result = await bootstrap.StartAsync();

        Assert.IsFalse(result.CanCreateMainWindow);
        Assert.AreEqual(RuntimeState.Error, result.Snapshot.State);
        Assert.AreEqual(EngineFailureCode.Missing, result.Snapshot.LastFailure);
    }

    [TestMethod]
    public async Task NoPrivateNetworkStillAuthorizesDiagnosticWindow()
    {
        string engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        EngineLeaseStore leaseStore = new(leasePath);
        await using var group = new EngineGroup(
            engineDirectory,
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        BootstrapCoordinator bootstrap = CreateBootstrap(
            group,
            leaseStore,
            engineDirectory,
            []);

        BootstrapResult result = await bootstrap.StartAsync();

        Assert.IsTrue(result.CanCreateMainWindow);
        Assert.AreEqual(RuntimeState.NoPrivateNetwork, result.Snapshot.State);
        Assert.IsTrue(Directory.Exists(result.Settings.SharedFolder));
        Assert.IsTrue(result.RequiresHttpNotice);
    }

    [TestMethod]
    public async Task HealthyEngineAuthorizesWindowOnlyAfterAliasResult()
    {
        string engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        EngineLeaseStore leaseStore = new(leasePath);
        await using var group = new EngineGroup(
            engineDirectory,
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        NetworkCandidate loopback = LoopbackCandidate();
        bool aliasCalled = false;
        var bootstrap = new BootstrapCoordinator(
            new SettingsStore(settingsPath, documents),
            leaseStore,
            group,
            engineDirectory,
            () => [loopback],
            (alias, port, interfaces, cancellationToken) =>
            {
                aliasCalled = true;
                return Task.FromResult(new MdnsPublishResult(
                    MdnsPublishStatus.Published,
                    new Uri($"http://{alias}.local:{port}/")));
            },
            diagnosticMode: true,
            startResponder: (names, interfaces, cancellationToken) =>
                Task.FromResult(MdnsResponderStatus.Active));

        BootstrapResult result = await bootstrap.StartAsync();

        Assert.IsTrue(aliasCalled);
        Assert.IsTrue(result.CanCreateMainWindow);
        Assert.AreEqual(RuntimeState.Sharing, result.Snapshot.State);
        Assert.AreEqual(AliasStatus.Published, result.Snapshot.AliasStatus);
        Assert.IsNotNull(result.Snapshot.AliasAddress);
        Assert.IsNotNull(result.Snapshot.MdnsAddress);
        Assert.AreEqual(
            ComputerNameAddress.Build(
                Environment.MachineName,
                result.Snapshot.PrimaryIpAddress!.Port),
            result.Snapshot.ComputerNameAddress);
        Assert.IsFalse(result.RequiresPublicNetworkNotice);
    }

    [TestMethod]
    public async Task PublicProfileRequiresLocalWarningBeforeWindow()
    {
        string engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        EngineLeaseStore leaseStore = new(leasePath);
        await using var group = new EngineGroup(
            engineDirectory,
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        NetworkCandidate publicLoopback = LoopbackCandidate() with
        {
            Profile = NetworkProfile.Public,
        };
        var bootstrap = new BootstrapCoordinator(
            new SettingsStore(settingsPath, documents),
            leaseStore,
            group,
            engineDirectory,
            () => [publicLoopback],
            (alias, port, _, _) => Task.FromResult(
                new MdnsPublishResult(
                    MdnsPublishStatus.Published,
                    new Uri($"http://{alias}.local:{port}/"))),
            diagnosticMode: true);

        BootstrapResult result = await bootstrap.StartAsync();

        Assert.IsTrue(result.CanCreateMainWindow);
        Assert.AreEqual(RuntimeState.Sharing, result.Snapshot.State);
        Assert.IsTrue(result.RequiresPublicNetworkNotice);
    }

    [TestMethod]
    public async Task HealthyEngineAuthorizesWindowOnlyAfterHostNameResult()
    {
        string engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        EngineLeaseStore leaseStore = new(leasePath);
        await using var group = new EngineGroup(
            engineDirectory,
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        NetworkCandidate loopback = LoopbackCandidate();
        Uri? observedMdns = null;
        var bootstrap = new BootstrapCoordinator(
            new SettingsStore(settingsPath, documents),
            leaseStore,
            group,
            engineDirectory,
            () => [loopback],
            (computerName, port, _, _) =>
            {
                observedMdns = new Uri($"http://{computerName}.local:{port}/");
                return Task.FromResult(new MdnsPublishResult(
                    MdnsPublishStatus.Published,
                    observedMdns));
            },
            diagnosticMode: true);

        BootstrapResult result = await bootstrap.StartAsync();

        Assert.IsNotNull(observedMdns);
        Assert.AreEqual(RuntimeState.Sharing, result.Snapshot.State);
        // Without a responder the DNS-SD address still stands, but the alias
        // is never presented as usable.
        Assert.AreEqual(AliasStatus.Unavailable, result.Snapshot.AliasStatus);
        Assert.IsNull(result.Snapshot.AliasAddress);
        Assert.AreEqual(observedMdns, result.Snapshot.MdnsAddress);
    }

    [TestMethod]
    public async Task UnreachableHostNamePublishesUnavailableWithoutAlias()
    {
        string engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        EngineLeaseStore leaseStore = new(leasePath);
        await using var group = new EngineGroup(
            engineDirectory,
            Path.Combine(testRoot, "runtime"),
            leaseStore);
        NetworkCandidate loopback = LoopbackCandidate();
        var bootstrap = new BootstrapCoordinator(
            new SettingsStore(settingsPath, documents),
            leaseStore,
            group,
            engineDirectory,
            () => [loopback],
            (_, _, _, _) => Task.FromResult(
                new MdnsPublishResult(MdnsPublishStatus.Unavailable, null)),
            diagnosticMode: true);

        BootstrapResult result = await bootstrap.StartAsync();

        Assert.AreEqual(RuntimeState.Sharing, result.Snapshot.State);
        Assert.AreEqual(AliasStatus.Unavailable, result.Snapshot.AliasStatus);
        Assert.IsNull(result.Snapshot.MdnsAddress);
        Assert.IsNull(result.Snapshot.AliasAddress);
    }

    private BootstrapCoordinator CreateBootstrap(
        EngineGroup group,
        EngineLeaseStore leaseStore,
        string engineDirectory,
        IReadOnlyList<NetworkCandidate> candidates)
    {
        return new BootstrapCoordinator(
            new SettingsStore(settingsPath, documents),
            leaseStore,
            group,
            engineDirectory,
            () => candidates,
            (_, _, _, _) => Task.FromResult(
                new MdnsPublishResult(MdnsPublishStatus.Unavailable, null)));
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
