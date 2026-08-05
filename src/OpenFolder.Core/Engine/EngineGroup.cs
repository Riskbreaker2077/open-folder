using System.Net;
using System.Net.Sockets;
using OpenFolder.Core.Networking;
using OpenFolder.Core.Runtime;

namespace OpenFolder.Core.Engine;

public sealed class EngineGroup : IAsyncDisposable
{
    private static readonly TimeSpan StartupBudget = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ShutdownBudget = TimeSpan.FromSeconds(5);

    private readonly string engineDirectory;
    private readonly string runtimeDirectory;
    private readonly EngineLeaseStore leaseStore;
    private readonly Guid appInstanceId;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly List<ActiveMember> members = [];
    private bool disposed;

    public EngineGroup(
        string engineDirectory,
        string runtimeDirectory,
        EngineLeaseStore leaseStore,
        Guid? appInstanceId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(engineDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(runtimeDirectory);
        ArgumentNullException.ThrowIfNull(leaseStore);
        this.engineDirectory = Path.GetFullPath(engineDirectory);
        this.runtimeDirectory = Path.GetFullPath(runtimeDirectory);
        this.leaseStore = leaseStore;
        this.appInstanceId = appInstanceId ?? Guid.NewGuid();
    }

    public EngineLease? ActiveLease { get; private set; }

    public async Task<EngineGroupResult> StartAsync(
        string sharedFolder,
        int preferredPort,
        IReadOnlyCollection<NetworkCandidate> interfaces,
        bool diagnosticMode = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(sharedFolder);
        ArgumentNullException.ThrowIfNull(interfaces);
        ArgumentOutOfRangeException.ThrowIfLessThan(preferredPort, 1024);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(preferredPort, 65535);

        await gate.WaitAsync(cancellationToken);
        try
        {
            if (members.Count > 0)
            {
                throw new InvalidOperationException("The engine group is already running.");
            }

            if (!Directory.Exists(Path.GetFullPath(sharedFolder)))
            {
                return EngineGroupResult.Failed(EngineFailureCode.FolderUnavailable);
            }

            EngineManifest manifest;
            try
            {
                manifest = await EngineManifest.LoadAsync(
                    Path.Combine(engineDirectory, "manifest.json"),
                    cancellationToken);
            }
            catch (Exception exception) when (
                exception is FileNotFoundException or
                DirectoryNotFoundException or
                InvalidDataException or
                UnauthorizedAccessException or
                IOException)
            {
                return EngineGroupResult.Failed(EngineFailureCode.Missing);
            }

            EngineIntegrityResult integrity =
                await EngineIntegrityVerifier.VerifyAsync(
                    engineDirectory,
                    manifest,
                    cancellationToken);
            if (!integrity.IsValid)
            {
                return EngineGroupResult.Failed(integrity.ErrorCode!);
            }

            NetworkCandidate[] selected = interfaces.ToArray();
            if (!diagnosticMode)
            {
                NetworkCandidate[] approved =
                    NetworkSelection.SelectApproved(selected).ToArray();
                if (approved.Length != selected.Length)
                {
                    return EngineGroupResult.Failed(
                        "Network.InterfaceNotApproved");
                }
            }
            else if (selected.Any(candidate =>
                !IPAddress.IsLoopback(candidate.Address)))
            {
                return EngineGroupResult.Failed(
                    "Network.InterfaceNotApproved");
            }

            if (selected.Length == 0)
            {
                return EngineGroupResult.NoPrivateNetwork();
            }

            using var budget = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);
            budget.CancelAfter(StartupBudget);
            try
            {
                PortSelectionResult port = await PortSelection.SelectAsync(
                    preferredPort,
                    selected.Select(candidate => candidate.Address).ToArray(),
                    new TcpPortAvailabilityProbe(),
                    StartupBudget,
                    budget.Token);
                if (!port.IsSelected)
                {
                    return EngineGroupResult.Failed(
                        port.ErrorCode ?? EngineFailureCode.PortUnavailable);
                }

                int externalPort = port.Port!.Value;
                string executable = Path.Combine(
                    engineDirectory,
                    manifest.Executable);
                foreach (NetworkCandidate candidate in selected)
                {
                    string memberDirectory = Path.Combine(
                        runtimeDirectory,
                        "instances",
                        $"{candidate.InterfaceIndex}-{candidate.Address}");
                    HfsConfig config = HfsConfig.Create(
                        sharedFolder,
                        candidate.Address,
                        externalPort,
                        diagnosticMode);
                    string configPath = await HfsConfigWriter.WriteAsync(
                        memberDirectory,
                        config,
                        budget.Token);
                    HfsProcess process = HfsProcess.Start(
                        executable,
                        memberDirectory,
                        configPath);
                    var probe = new HfsHealthProbe();
                    var active = new ActiveMember(candidate, memberDirectory, process, probe);
                    members.Add(active);

                    HfsHealthResult health = await probe.WaitUntilReadyAsync(
                        BuildAddress(candidate.Address, externalPort),
                        manifest.EngineVersion,
                        StartupBudget,
                        budget.Token);
                    if (!health.IsHealthy)
                    {
                        await RollbackAsync(CancellationToken.None);
                        return EngineGroupResult.Failed(
                            health.ErrorCode ?? EngineFailureCode.StartTimeout);
                    }
                }

                EngineLease lease = BuildLease(manifest, externalPort, executable);
                await leaseStore.SaveAsync(lease, budget.Token);
                ActiveLease = lease;
                Uri[] addresses = selected
                    .Select(candidate => BuildAddress(candidate.Address, externalPort))
                    .ToArray();
                RuntimeSnapshot snapshot = RuntimeSnapshot.Sharing(
                    aliasAddress: null,
                    mdnsAddress: null,
                    primaryIpAddress: addresses[0],
                    alternativeAddresses: addresses.Skip(1),
                    aliasStatus: AliasStatus.Unavailable);
                return EngineGroupResult.Started(snapshot, lease);
            }
            catch (OperationCanceledException) when (
                !cancellationToken.IsCancellationRequested)
            {
                await RollbackAsync(CancellationToken.None);
                return EngineGroupResult.Failed(EngineFailureCode.StartTimeout);
            }
            catch (Exception exception) when (
                exception is IOException or
                UnauthorizedAccessException or
                InvalidOperationException or
                ArgumentException)
            {
                await RollbackAsync(CancellationToken.None);
                return EngineGroupResult.Failed(
                    ClassifyStartupException(exception));
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<RuntimeSnapshot> CheckHealthAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (ActiveLease is null || members.Count == 0)
            {
                return RuntimeSnapshot.Stopped();
            }

            foreach (ActiveMember member in members)
            {
                if (member.Process.HasExited)
                {
                    return RuntimeSnapshot.Error(EngineFailureCode.Exited);
                }

                HfsHealthResult health = await member.Probe.ProbeAsync(
                    BuildAddress(member.Candidate.Address, ActiveLease.ExternalPort),
                    ActiveLease.EngineVersion,
                    cancellationToken);
                if (!health.IsHealthy)
                {
                    return RuntimeSnapshot.Error(
                        health.ErrorCode ?? EngineFailureCode.Exited);
                }
            }

            Uri[] addresses = members
                .Select(member => BuildAddress(
                    member.Candidate.Address,
                    ActiveLease.ExternalPort))
                .ToArray();
            return RuntimeSnapshot.Sharing(
                aliasAddress: null,
                mdnsAddress: null,
                primaryIpAddress: addresses[0],
                alternativeAddresses: addresses.Skip(1),
                aliasStatus: AliasStatus.Unavailable);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<EngineGroupResult> StopAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            await RollbackAsync(cancellationToken);
            return EngineGroupResult.Stopped();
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

        await gate.WaitAsync();
        try
        {
            await RollbackAsync();
            disposed = true;
        }
        finally
        {
            gate.Release();
            gate.Dispose();
        }
    }

    private EngineLease BuildLease(
        EngineManifest manifest,
        int port,
        string executable)
    {
        return new EngineLease
        {
            SchemaVersion = 1,
            AppInstanceId = appInstanceId,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            EngineVersion = manifest.EngineVersion,
            EngineSha256 = manifest.ExecutableSha256,
            ExternalPort = port,
            Members = members.Select(member => new EngineMember
            {
                ProcessId = member.Process.ProcessId,
                ProcessStartedAtUtc = member.Process.StartedAtUtc,
                ExecutablePath = Path.GetFullPath(executable),
                InterfaceId = member.Candidate.InterfaceId,
                ListenAddress = member.Candidate.Address.ToString(),
                WorkingDirectory = member.WorkingDirectory,
            }).ToArray(),
        };
    }

    private async Task RollbackAsync(
        CancellationToken cancellationToken = default)
    {
        foreach (ActiveMember member in members.AsEnumerable().Reverse())
        {
            try
            {
                await member.Process.StopAsync(ShutdownBudget, cancellationToken);
            }
            finally
            {
                await member.Process.DisposeAsync();
                member.Probe.Dispose();
            }
        }

        members.Clear();
        ActiveLease = null;
        await leaseStore.DeleteAsync(cancellationToken);
    }

    private static Uri BuildAddress(IPAddress address, int port)
    {
        return new UriBuilder(Uri.UriSchemeHttp, address.ToString(), port).Uri;
    }

    private static string ClassifyStartupException(Exception exception)
    {
        return exception switch
        {
            UnauthorizedAccessException => EngineFailureCode.FolderUnavailable,
            ArgumentException => EngineFailureCode.ConfigRejected,
            _ => EngineFailureCode.StartTimeout,
        };
    }

    private sealed record ActiveMember(
        NetworkCandidate Candidate,
        string WorkingDirectory,
        HfsProcess Process,
        HfsHealthProbe Probe);

    private sealed class TcpPortAvailabilityProbe : IPortAvailabilityProbe
    {
        public ValueTask<bool> CanReserveAsync(
            IPAddress address,
            int port,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TcpListener? listener = null;
            try
            {
                listener = new TcpListener(address, port);
                listener.Start();
                return ValueTask.FromResult(true);
            }
            catch (SocketException)
            {
                return ValueTask.FromResult(false);
            }
            finally
            {
                listener?.Stop();
            }
        }
    }
}
