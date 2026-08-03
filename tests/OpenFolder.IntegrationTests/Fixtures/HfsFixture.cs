using System.Net;
using System.Net.Sockets;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;

namespace OpenFolder.IntegrationTests.Fixtures;

internal sealed class HfsFixture : IAsyncDisposable
{
    private readonly string testRoot;
    private readonly EngineGroup group;

    private HfsFixture(
        string testRoot,
        string sharedFolder,
        EngineGroup group,
        Uri address)
    {
        this.testRoot = testRoot;
        SharedFolder = sharedFolder;
        this.group = group;
        Address = address;
        Client = new HttpClient(new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
        })
        {
            BaseAddress = address,
            Timeout = TimeSpan.FromSeconds(5),
        };
    }

    public string SharedFolder { get; }

    public Uri Address { get; }

    public HttpClient Client { get; }

    public static async Task<HfsFixture> StartAsync()
    {
        string repositoryRoot = FindRepositoryRoot();
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.HfsFixture",
            Guid.NewGuid().ToString("N"));
        string sharedFolder = Path.Combine(testRoot, "Shared");
        string runtime = Path.Combine(testRoot, "runtime");
        Directory.CreateDirectory(sharedFolder);
        int port = GetAvailableLoopbackPort();
        var leaseStore = new EngineLeaseStore(
            Path.Combine(runtime, "engine-lease.json"));
        var group = new EngineGroup(
            Path.Combine(repositoryRoot, "engines", "hfs"),
            runtime,
            leaseStore);
        EngineGroupResult result = await group.StartAsync(
            sharedFolder,
            port,
            [LoopbackCandidate()],
            diagnosticMode: true);
        if (result.Status != EngineGroupStatus.Started)
        {
            await group.DisposeAsync();
            throw new InvalidOperationException(
                $"HFS fixture failed: {result.FailureCode}");
        }

        return new HfsFixture(
            testRoot,
            sharedFolder,
            group,
            new Uri($"http://127.0.0.1:{result.Lease!.ExternalPort}/"));
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await group.DisposeAsync();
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

        throw new InvalidOperationException(
            "No se encontró la raíz del repositorio.");
    }
}
