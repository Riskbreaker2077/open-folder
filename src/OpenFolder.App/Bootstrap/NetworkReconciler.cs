using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;
using OpenFolder.Core.Settings;

namespace OpenFolder.App.Bootstrap;

public sealed class NetworkReconciler : IAsyncDisposable
{
    private readonly EngineGroup engineGroup;
    private readonly Func<IReadOnlyList<NetworkCandidate>> getSnapshot;
    private readonly Func<AppSettings> getSettings;
    private readonly Func<
        string,
        int,
        IReadOnlyCollection<NetworkCandidate>,
        CancellationToken,
        Task<MdnsPublishResult>> publishHostName;
    private readonly Func<CancellationToken, Task> unpublishAlias;
    private readonly Func<
        IEnumerable<string>,
        IReadOnlyCollection<NetworkCandidate>,
        CancellationToken,
        Task<MdnsResponderStatus>>? startResponder;
    private readonly Func<CancellationToken, Task>? stopResponder;
    private readonly Action<RuntimeSnapshot> applySnapshot;
    private readonly bool diagnosticMode;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly CancellationTokenSource lifetime = new();
    private bool disposed;

    public NetworkReconciler(
        EngineGroup engineGroup,
        Func<IReadOnlyList<NetworkCandidate>> getSnapshot,
        Func<AppSettings> getSettings,
        Func<
            string,
            int,
            IReadOnlyCollection<NetworkCandidate>,
            CancellationToken,
            Task<MdnsPublishResult>> publishHostName,
        Func<CancellationToken, Task> unpublishAlias,
        Action<RuntimeSnapshot> applySnapshot,
        bool diagnosticMode = false,
        Func<
            IEnumerable<string>,
            IReadOnlyCollection<NetworkCandidate>,
            CancellationToken,
            Task<MdnsResponderStatus>>? startResponder = null,
        Func<CancellationToken, Task>? stopResponder = null)
    {
        ArgumentNullException.ThrowIfNull(engineGroup);
        ArgumentNullException.ThrowIfNull(getSnapshot);
        ArgumentNullException.ThrowIfNull(getSettings);
        ArgumentNullException.ThrowIfNull(publishHostName);
        ArgumentNullException.ThrowIfNull(unpublishAlias);
        ArgumentNullException.ThrowIfNull(applySnapshot);
        this.engineGroup = engineGroup;
        this.getSnapshot = getSnapshot;
        this.getSettings = getSettings;
        this.publishHostName = publishHostName;
        this.unpublishAlias = unpublishAlias;
        this.startResponder = startResponder;
        this.stopResponder = stopResponder;
        this.applySnapshot = applySnapshot;
        this.diagnosticMode = diagnosticMode;
    }

    public async Task<RuntimeSnapshot> ReconcileAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            lifetime.Token,
            cancellationToken);
        await gate.WaitAsync(linked.Token);
        try
        {
            applySnapshot(RuntimeSnapshot.Starting());
            await unpublishAlias(linked.Token);
            if (stopResponder is not null)
            {
                await stopResponder(linked.Token);
            }

            if (engineGroup.ActiveLease is not null)
            {
                _ = await engineGroup.StopAsync(linked.Token);
            }

            AppSettings settings = getSettings();
            IReadOnlyList<NetworkCandidate> raw = getSnapshot();
            NetworkCandidate[] selected = diagnosticMode
                ? raw.ToArray()
                : NetworkSelection.SelectApproved(raw).ToArray();
            EngineGroupResult started = await engineGroup.StartAsync(
                settings.SharedFolder,
                settings.PreferredPort,
                selected,
                diagnosticMode,
                linked.Token);
            if (started.Status == EngineGroupStatus.Failed)
            {
                applySnapshot(started.Snapshot);
                return started.Snapshot;
            }

            if (started.Status == EngineGroupStatus.NoPrivateNetwork)
            {
                applySnapshot(started.Snapshot);
                return started.Snapshot;
            }

            int externalPort = started.Lease!.ExternalPort;
            MdnsPublishResult published = await publishHostName(
                Environment.MachineName,
                externalPort,
                selected,
                linked.Token);
            Uri? computerNameAddress = ComputerNameAddress.Build(
                Environment.MachineName,
                externalPort);
            Uri? aliasAddress = await StartResponderAsync(
                settings.Alias,
                computerNameAddress?.Host,
                externalPort,
                selected,
                linked.Token);
            RuntimeSnapshot snapshot = RuntimeSnapshot.Sharing(
                aliasAddress,
                published.HostAddress,
                started.Snapshot.PrimaryIpAddress!,
                started.Snapshot.AlternativeAddresses,
                aliasAddress is not null
                    ? AliasStatus.Published
                    : AliasStatus.Unavailable,
                computerNameAddress);
            applySnapshot(snapshot);
            return snapshot;
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
            return RuntimeSnapshot.Stopped();
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Serves the alias and the computer name over the own responder. The
    /// alias address only exists while every approved interface answers, so a
    /// partial activation never reaches the teacher as available.
    /// </summary>
    private async Task<Uri?> StartResponderAsync(
        string alias,
        string? computerName,
        int externalPort,
        IReadOnlyCollection<NetworkCandidate> selected,
        CancellationToken cancellationToken)
    {
        if (startResponder is null || string.IsNullOrWhiteSpace(alias))
        {
            return null;
        }

        List<string> names = [$"{alias}.local"];
        if (!string.IsNullOrWhiteSpace(computerName))
        {
            names.Add($"{computerName}.local");
        }

        MdnsResponderStatus status = await startResponder(
            names,
            selected,
            cancellationToken);
        return status == MdnsResponderStatus.Active
            ? new Uri($"http://{alias}.local:{externalPort}/")
            : null;
    }

    public async Task<RuntimeSnapshot> CheckHealthAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        RuntimeSnapshot health =
            await engineGroup.CheckHealthAsync(cancellationToken);
        if (health.State == RuntimeState.Error)
        {
            await unpublishAlias(cancellationToken);
            applySnapshot(health);
        }

        return health;
    }

    public async Task StopAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            await unpublishAlias(cancellationToken);
            _ = await engineGroup.StopAsync(cancellationToken);
            applySnapshot(RuntimeSnapshot.Stopped());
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

        lifetime.Cancel();
        await gate.WaitAsync();
        disposed = true;
        gate.Release();
        gate.Dispose();
        lifetime.Dispose();
    }
}
