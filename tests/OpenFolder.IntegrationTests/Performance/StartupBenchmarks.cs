using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Runtime.ExceptionServices;
using OpenFolder.App.Bootstrap;
using OpenFolder.App.Presentation;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Files;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Settings;

namespace OpenFolder.IntegrationTests.Performance;

[TestClass]
public sealed class StartupBenchmarks
{
    [TestMethod]
    [TestCategory("Performance")]
    public async Task ReadyToShowMeetsFiveSecondBudgetInAtLeast95Of100Runs()
    {
        RequirePerformanceOptIn();
        string root = CreateRoot();
        string shared = Path.Combine(root, "Shared");
        string documents = Path.Combine(root, "Documents");
        Directory.CreateDirectory(shared);
        Directory.CreateDirectory(documents);
        for (int index = 0; index < 1000; index++)
        {
            await File.WriteAllTextAsync(
                Path.Combine(shared, $"material-{index:D4}.txt"),
                "contenido");
        }

        var settingsStore = new SettingsStore(
            Path.Combine(root, "settings.json"),
            documents);
        AppSettings settings = AppSettings.CreateDefault(documents) with
        {
            SharedFolder = shared,
            HttpNoticeAccepted = true,
        };
        Assert.IsTrue((await settingsStore.SaveAsync(settings)).IsSaved);
        int withinBudget = 0;
        var measurements = new List<double>(100);
        for (int run = 0; run < 100; run++)
        {
            string runtime = Path.Combine(
                root,
                "runtime",
                run.ToString(CultureInfo.InvariantCulture));
            var leaseStore = new EngineLeaseStore(
                Path.Combine(runtime, "engine-lease.json"));
            await using var group = new EngineGroup(
                Path.Combine(FindRepositoryRoot(), "engines", "hfs"),
                runtime,
                leaseStore);
            var bootstrap = new BootstrapCoordinator(
                settingsStore,
                leaseStore,
                group,
                Path.Combine(FindRepositoryRoot(), "engines", "hfs"),
                () => [LoopbackCandidate()],
                (alias, port, _, _) => Task.FromResult(
                    new MdnsPublishResult(
                        MdnsPublishStatus.Published,
                        new Uri($"http://{alias}.local:{port}/"))),
                diagnosticMode: true);
            var stopwatch = Stopwatch.StartNew();
            BootstrapResult result = await bootstrap.StartAsync();
            Assert.IsTrue(result.CanCreateMainWindow);
            var viewModel = new MainViewModel(
                result.Snapshot,
                new SharedFolderCatalog(shared),
                new FileCopyService(shared),
                new FileMutationService(shared, new NoOpRecycleBin()));
            await viewModel.RefreshAsync();
            ConstructWindowOnSta(viewModel);
            stopwatch.Stop();
            measurements.Add(stopwatch.Elapsed.TotalMilliseconds);
            if (stopwatch.Elapsed < TimeSpan.FromSeconds(5))
            {
                withinBudget++;
            }
        }

        measurements.Sort();
        TestContext.WriteLine(
            $"withinBudget={withinBudget}/100; " +
            $"p50={Percentile(measurements, 50):F0}ms; " +
            $"p95={Percentile(measurements, 95):F0}ms; " +
            $"max={measurements[^1]:F0}ms");
        Assert.IsGreaterThanOrEqualTo(95, withinBudget);
        await DeleteWithRetryAsync(root);
    }

    public TestContext TestContext { get; set; } = null!;

    private static void RequirePerformanceOptIn()
    {
        if (!string.Equals(
            Environment.GetEnvironmentVariable("OPEN_FOLDER_RUN_PERFORMANCE"),
            "1",
            StringComparison.Ordinal))
        {
            Assert.Inconclusive(
                "Set OPEN_FOLDER_RUN_PERFORMANCE=1 to run 100 startup cycles.");
        }
    }

    private static double Percentile(List<double> values, int percentile)
    {
        int index = (int)Math.Ceiling(values.Count * percentile / 100d) - 1;
        return values[Math.Clamp(index, 0, values.Count - 1)];
    }

    private static void ConstructWindowOnSta(MainViewModel viewModel)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new MainWindow(viewModel);
                _ = window.Title;
                window.Close();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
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

    private static string CreateRoot()
    {
        string root = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.StartupBenchmarks",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static async Task DeleteWithRetryAsync(string path)
    {
        for (int attempt = 0; attempt < 20 && Directory.Exists(path); attempt++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
            }
            catch (IOException) when (attempt < 19)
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

    private sealed class NoOpRecycleBin : IRecycleBin
    {
        public Task<bool> RecycleAsync(
            string path,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(true);
        }
    }
}
