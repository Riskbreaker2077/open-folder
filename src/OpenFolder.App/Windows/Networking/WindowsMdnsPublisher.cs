using OpenFolder.Core.Networking;
using OpenFolder.Core.Settings;

namespace OpenFolder.App.Windows.Networking;

public enum MdnsPublishStatus
{
    Published,
    PartiallyAvailable,
    Unavailable,
}

public sealed record MdnsPublishResult(
    MdnsPublishStatus Status,
    Uri? AliasAddress);

public sealed class WindowsMdnsPublisher : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly List<DnsServiceInterop.Registration> registrations = [];
    private bool disposed;

    public bool IsPublished => registrations.Any(
        registration => registration.IsRegistered);

    public async Task<MdnsPublishResult> PublishAsync(
        string alias,
        int port,
        IReadOnlyCollection<NetworkCandidate> interfaces,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!SettingsValidation.IsValidAlias(alias))
        {
            throw new ArgumentException("The alias is invalid.", nameof(alias));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1024);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
        ArgumentNullException.ThrowIfNull(interfaces);

        NetworkCandidate[] approved =
            NetworkSelection.SelectApproved(interfaces).ToArray();
        if (approved.Length != interfaces.Count)
        {
            throw new ArgumentException(
                "All mDNS interfaces must be approved.",
                nameof(interfaces));
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            await UnpublishCoreAsync(cancellationToken);
            int succeeded = 0;
            foreach (NetworkCandidate candidate in approved)
            {
                var registration = new DnsServiceInterop.Registration(
                    alias,
                    candidate.Address,
                    port,
                    candidate.InterfaceIndex);
                registrations.Add(registration);
                try
                {
                    if (await registration.RegisterAsync(
                        TimeSpan.FromSeconds(3),
                        cancellationToken))
                    {
                        succeeded++;
                    }
                }
                catch (TimeoutException)
                {
                    // This interface remains unavailable.
                }
            }

            if (succeeded == 0)
            {
                return new MdnsPublishResult(MdnsPublishStatus.Unavailable, null);
            }

            if (succeeded != approved.Length)
            {
                return new MdnsPublishResult(
                    MdnsPublishStatus.PartiallyAvailable,
                    null);
            }

            return new MdnsPublishResult(
                MdnsPublishStatus.Published,
                new Uri($"http://{alias}.local:{port}/"));
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task UnpublishAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            await UnpublishCoreAsync(cancellationToken);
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
            await UnpublishCoreAsync(CancellationToken.None);
            disposed = true;
        }
        finally
        {
            gate.Release();
            gate.Dispose();
        }
    }

    private async Task UnpublishCoreAsync(CancellationToken cancellationToken)
    {
        foreach (DnsServiceInterop.Registration registration in registrations)
        {
            try
            {
                await registration.UnregisterAsync(
                    TimeSpan.FromSeconds(3),
                    cancellationToken);
            }
            catch (TimeoutException)
            {
                // Dispose still releases the local registration resources.
            }

            await registration.DisposeAsync();
        }

        registrations.Clear();
    }
}
