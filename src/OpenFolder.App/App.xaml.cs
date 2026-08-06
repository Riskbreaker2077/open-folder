using System.IO;
using System.Windows;
using System.Windows.Threading;
using OpenFolder.App.Bootstrap;
using OpenFolder.App.Presentation;
using OpenFolder.App.Windows.Files;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Files;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;
using OpenFolder.Core.Settings;

namespace OpenFolder.App;

public partial class App : Application, IAsyncDisposable
{
    private SingleInstanceCoordinator? singleInstance;
    private AppLifetimeCoordinator? lifetime;
    private MainWindow? mainWindow;
    private WindowsNetworkInventory? networkInventory;
    private NetworkReconciler? networkReconciler;
    private MdnsResponder? mdnsResponder;
    private DispatcherTimer? healthTimer;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        singleInstance = SingleInstanceCoordinator.Acquire(
            Environment.UserName,
            () => Dispatcher.Invoke(ActivateMainWindow));
        if (!singleInstance.IsPrimary)
        {
            await singleInstance.DisposeAsync();
            singleInstance = null;
            Shutdown();
            return;
        }

        string localData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OpenFolder");
        string engineDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "engines",
            "hfs");
        string runtimeDirectory = Path.Combine(localData, "runtime");
        var settingsStore = new SettingsStore(
            Path.Combine(localData, "settings.json"),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        var leaseStore = new EngineLeaseStore(
            Path.Combine(runtimeDirectory, "engine-lease.json"));
        var engineGroup = new EngineGroup(
            engineDirectory,
            runtimeDirectory,
            leaseStore);
        networkInventory = new WindowsNetworkInventory();
        var mdnsPublisher = new WindowsMdnsPublisher();
        mdnsResponder = new MdnsResponder();
        lifetime = new AppLifetimeCoordinator(
            engineGroup,
            mdnsPublisher,
            networkInventory,
            singleInstance);
        var bootstrap = new BootstrapCoordinator(
            settingsStore,
            leaseStore,
            engineGroup,
            engineDirectory,
            networkInventory.GetSnapshot,
            mdnsPublisher.PublishAsync,
            diagnosticMode: false,
            startResponder: mdnsResponder.StartAsync);

        BootstrapResult result = await bootstrap.StartAsync();
        if (!result.CanCreateMainWindow)
        {
            var fatal = new FatalErrorDialog(
                result.Snapshot.LastFailure ?? EngineFailureCode.StartTimeout);
            _ = fatal.ShowDialog();
            await lifetime.DisposeAsync();
            lifetime = null;
            singleInstance = null;
            Shutdown(1);
            return;
        }

        AppSettings settings = result.Settings;
        bool requiresNotice =
            result.RequiresHttpNotice || result.RequiresPublicNetworkNotice;
        bool guideIsDue =
            settings.GuideViewCount < GuideWindow.AutomaticShowLimit;
        if (requiresNotice || guideIsDue)
        {
            string? notice = requiresNotice ? BuildNotice(result) : null;
            int shown = Math.Min(
                settings.GuideViewCount + 1,
                GuideWindow.AutomaticShowLimit);
            var guide = new GuideWindow(
                notice,
                GuideWindow.AutomaticShowLimit - shown);
            bool acknowledged = guide.ShowDialog() == true;
            if (requiresNotice && !acknowledged)
            {
                await lifetime.DisposeAsync();
                lifetime = null;
                singleInstance = null;
                Shutdown();
                return;
            }

            AppSettings updated = settings with
            {
                HttpNoticeAccepted =
                    settings.HttpNoticeAccepted || result.RequiresHttpNotice,
                GuideViewCount = shown,
            };
            SettingsSaveResult saved = await settingsStore.SaveAsync(updated);
            if (saved.IsSaved)
            {
                settings = updated;
            }
            else if (result.RequiresHttpNotice)
            {
                // Losing the acknowledgement would re-ask forever; losing only
                // the guide counter is harmless, so it is not fatal.
                var fatal = new FatalErrorDialog(saved.ErrorCode!);
                _ = fatal.ShowDialog();
                await lifetime.DisposeAsync();
                lifetime = null;
                singleInstance = null;
                Shutdown(1);
                return;
            }
        }

        var viewModel = new MainViewModel(
            result.Snapshot,
            new SharedFolderCatalog(settings.SharedFolder),
            new FileCopyService(settings.SharedFolder),
            new FileMutationService(
                settings.SharedFolder,
                new WindowsRecycleBin()),
            async (alias, cancellationToken) =>
            {
                AppSettings updated = settings with { Alias = alias };
                SettingsSaveResult saved =
                    await settingsStore.SaveAsync(updated, cancellationToken);
                if (!saved.IsSaved)
                {
                    return null;
                }

                settings = updated;
                return networkReconciler is null
                    ? null
                    : await networkReconciler.ReconcileAsync(cancellationToken);
            });
        networkReconciler = new NetworkReconciler(
            engineGroup,
            networkInventory.GetSnapshot,
            () => settings,
            mdnsPublisher.PublishAsync,
            mdnsPublisher.UnpublishAsync,
            snapshot => Dispatcher.Invoke(() => viewModel.ApplySnapshot(snapshot)),
            diagnosticMode: false,
            startResponder: mdnsResponder.StartAsync,
            stopResponder: mdnsResponder.StopAsync);
        networkInventory.Changed += OnNetworkChanged;
        healthTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2),
        };
        healthTimer.Tick += OnHealthTimerTick;
        healthTimer.Start();
        mainWindow = new MainWindow(viewModel);
        mainWindow.ServiceToggleRequested += async (_, _) =>
        {
            if (viewModel.CanStop)
            {
                await networkReconciler.StopAsync();
            }
            else if (viewModel.TryBeginManualRestart())
            {
                _ = await networkReconciler.ReconcileAsync();
            }
        };
        mainWindow.Closed += async (_, _) =>
        {
            await DisposeAsync();
            Shutdown();
        };
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private static string BuildNotice(BootstrapResult result)
    {
        string notice =
            "Open Folder comparte archivos por HTTP únicamente dentro de la " +
            "red local. La conexión no está cifrada: comparte solo material " +
            "de clase que no sea sensible.";
        if (result.RequiresPublicNetworkNotice)
        {
            notice +=
                "\n\nWindows marca esta conexión como Pública. Open Folder " +
                "puede usarla, pero otros dispositivos conectados a la misma " +
                "LAN podrán intentar descargar el material compartido.";
        }

        return notice;
    }

    private async void OnNetworkChanged(object? sender, EventArgs eventArgs)
    {
        if (networkReconciler is not null)
        {
            _ = await networkReconciler.ReconcileAsync();
        }
    }

    private async void OnHealthTimerTick(object? sender, EventArgs eventArgs)
    {
        if (networkReconciler is not null &&
            mainWindow?.ViewModel.Snapshot.State == RuntimeState.Sharing)
        {
            _ = await networkReconciler.CheckHealthAsync();
        }
    }

    private void ActivateMainWindow()
    {
        if (mainWindow is null)
        {
            return;
        }

        if (mainWindow.WindowState == WindowState.Minimized)
        {
            mainWindow.WindowState = WindowState.Normal;
        }

        mainWindow.Activate();
        mainWindow.Topmost = true;
        mainWindow.Topmost = false;
        mainWindow.Focus();
    }

    public async ValueTask DisposeAsync()
    {
        healthTimer?.Stop();
        if (healthTimer is not null)
        {
            healthTimer.Tick -= OnHealthTimerTick;
            healthTimer = null;
        }

        if (networkInventory is not null)
        {
            networkInventory.Changed -= OnNetworkChanged;
        }

        if (networkReconciler is not null)
        {
            await networkReconciler.DisposeAsync();
            networkReconciler = null;
        }

        if (mdnsResponder is not null)
        {
            await mdnsResponder.DisposeAsync();
            mdnsResponder = null;
        }

        if (lifetime is not null)
        {
            await lifetime.DisposeAsync();
            lifetime = null;
            singleInstance = null;
            networkInventory = null;
        }
        else if (singleInstance is not null)
        {
            await singleInstance.DisposeAsync();
            singleInstance = null;
        }

        GC.SuppressFinalize(this);
    }
}
