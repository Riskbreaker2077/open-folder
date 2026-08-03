using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;

namespace OpenFolder.App.Bootstrap;

public sealed class AppLifetimeCoordinator : IAsyncDisposable
{
    private readonly EngineGroup engineGroup;
    private readonly WindowsMdnsPublisher mdnsPublisher;
    private readonly WindowsNetworkInventory networkInventory;
    private readonly SingleInstanceCoordinator singleInstance;
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool stopped;
    private bool disposed;

    public AppLifetimeCoordinator(
        EngineGroup engineGroup,
        WindowsMdnsPublisher mdnsPublisher,
        WindowsNetworkInventory networkInventory,
        SingleInstanceCoordinator singleInstance)
    {
        ArgumentNullException.ThrowIfNull(engineGroup);
        ArgumentNullException.ThrowIfNull(mdnsPublisher);
        ArgumentNullException.ThrowIfNull(networkInventory);
        ArgumentNullException.ThrowIfNull(singleInstance);
        this.engineGroup = engineGroup;
        this.mdnsPublisher = mdnsPublisher;
        this.networkInventory = networkInventory;
        this.singleInstance = singleInstance;
    }

    public async Task ShutdownAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (stopped)
            {
                return;
            }

            await mdnsPublisher.UnpublishAsync(cancellationToken);
            _ = await engineGroup.StopAsync(cancellationToken);
            stopped = true;
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        await ShutdownAsync(CancellationToken.None);
        disposed = true;
        await mdnsPublisher.DisposeAsync();
        networkInventory.Dispose();
        await engineGroup.DisposeAsync();
        await singleInstance.DisposeAsync();
        gate.Dispose();
    }
}
