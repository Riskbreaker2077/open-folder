using System.IO;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Engine;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;
using OpenFolder.Core.Settings;

namespace OpenFolder.App.Bootstrap;

public sealed record BootstrapResult(
    RuntimeSnapshot Snapshot,
    AppSettings Settings,
    bool SettingsRecovered,
    bool RequiresHttpNotice,
    bool RequiresPublicNetworkNotice)
{
    public bool CanCreateMainWindow => Snapshot.CanOpenMainWindow;
}

public sealed class BootstrapCoordinator
{
    private readonly SettingsStore settingsStore;
    private readonly EngineLeaseStore leaseStore;
    private readonly EngineGroup engineGroup;
    private readonly string enginePackageRoot;
    private readonly Func<IReadOnlyList<NetworkCandidate>> getNetworkSnapshot;
    private readonly Func<
        string,
        int,
        IReadOnlyCollection<NetworkCandidate>,
        CancellationToken,
        Task<MdnsPublishResult>> publishHostName;
    private readonly Func<
        IEnumerable<string>,
        IReadOnlyCollection<NetworkCandidate>,
        CancellationToken,
        Task<MdnsResponderStatus>>? startResponder;
    private readonly bool diagnosticMode;

    public BootstrapCoordinator(
        SettingsStore settingsStore,
        EngineLeaseStore leaseStore,
        EngineGroup engineGroup,
        string enginePackageRoot,
        Func<IReadOnlyList<NetworkCandidate>> getNetworkSnapshot,
        Func<
            string,
            int,
            IReadOnlyCollection<NetworkCandidate>,
            CancellationToken,
            Task<MdnsPublishResult>> publishHostName,
        bool diagnosticMode = false,
        Func<
            IEnumerable<string>,
            IReadOnlyCollection<NetworkCandidate>,
            CancellationToken,
            Task<MdnsResponderStatus>>? startResponder = null)
    {
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(leaseStore);
        ArgumentNullException.ThrowIfNull(engineGroup);
        ArgumentException.ThrowIfNullOrWhiteSpace(enginePackageRoot);
        ArgumentNullException.ThrowIfNull(getNetworkSnapshot);
        ArgumentNullException.ThrowIfNull(publishHostName);
        this.settingsStore = settingsStore;
        this.leaseStore = leaseStore;
        this.engineGroup = engineGroup;
        this.enginePackageRoot = Path.GetFullPath(enginePackageRoot);
        this.getNetworkSnapshot = getNetworkSnapshot;
        this.publishHostName = publishHostName;
        this.startResponder = startResponder;
        this.diagnosticMode = diagnosticMode;
    }

    public async Task<BootstrapResult> StartAsync(
        CancellationToken cancellationToken = default)
    {
        SettingsLoadResult loaded = await settingsStore.LoadAsync(cancellationToken);
        AppSettings settings = loaded.Settings;

        EngineLease? priorLease;
        try
        {
            priorLease = await leaseStore.LoadAsync(cancellationToken);
        }
        catch (InvalidDataException)
        {
            return Failure(
                settings,
                loaded,
                EngineFailureCode.OwnershipUnverified);
        }

        if (priorLease is not null)
        {
            OrphanRecoveryResult recovery = await OrphanRecovery.RecoverAsync(
                priorLease,
                enginePackageRoot,
                cancellationToken);
            if (recovery.Status == OrphanRecoveryStatus.OwnershipUnverified)
            {
                return Failure(
                    settings,
                    loaded,
                    EngineFailureCode.OwnershipUnverified);
            }

            await leaseStore.DeleteAsync(cancellationToken);
        }

        IReadOnlyList<NetworkCandidate> snapshot = getNetworkSnapshot();
        NetworkCandidate[] approved = diagnosticMode
            ? snapshot.ToArray()
            : NetworkSelection.SelectApproved(snapshot).ToArray();
        bool usesPublicNetwork = approved.Any(
            candidate => candidate.Profile == NetworkProfile.Public);
        EngineGroupResult engine = await engineGroup.StartAsync(
            settings.SharedFolder,
            settings.PreferredPort,
            approved,
            diagnosticMode,
            cancellationToken);
        if (engine.Status == EngineGroupStatus.Failed)
        {
            return Failure(
                settings,
                loaded,
                engine.FailureCode ?? EngineFailureCode.StartTimeout);
        }

        RuntimeSnapshot runtime = engine.Snapshot;
        if (engine.Status == EngineGroupStatus.Started)
        {
            MdnsPublishResult published = await publishHostName(
                Environment.MachineName,
                engine.Lease!.ExternalPort,
                approved,
                cancellationToken);
            int externalPort = engine.Lease.ExternalPort;
            Uri? computerNameAddress = ComputerNameAddress.Build(
                Environment.MachineName,
                externalPort);
            Uri? aliasAddress = await StartResponderAsync(
                settings.Alias,
                computerNameAddress?.Host,
                externalPort,
                approved,
                cancellationToken);
            runtime = RuntimeSnapshot.Sharing(
                aliasAddress,
                published.HostAddress,
                engine.Snapshot.PrimaryIpAddress!,
                engine.Snapshot.AlternativeAddresses,
                aliasAddress is not null
                    ? AliasStatus.Published
                    : AliasStatus.Unavailable,
                computerNameAddress);
        }

        return new BootstrapResult(
            runtime,
            settings,
            loaded.Status == SettingsLoadStatus.Recovered,
            !settings.HttpNoticeAccepted,
            usesPublicNetwork);
    }

    private async Task<Uri?> StartResponderAsync(
        string alias,
        string? computerName,
        int externalPort,
        IReadOnlyCollection<NetworkCandidate> approved,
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
            approved,
            cancellationToken);
        return status == MdnsResponderStatus.Active
            ? new Uri($"http://{alias}.local:{externalPort}/")
            : null;
    }

    private static BootstrapResult Failure(
        AppSettings settings,
        SettingsLoadResult loaded,
        string failureCode)
    {
        return new BootstrapResult(
            RuntimeSnapshot.Error(failureCode),
            settings,
            loaded.Status == SettingsLoadStatus.Recovered,
            !settings.HttpNoticeAccepted,
            false);
    }
}
