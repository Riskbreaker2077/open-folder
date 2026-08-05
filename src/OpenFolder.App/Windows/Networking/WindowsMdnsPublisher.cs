using System.Text.RegularExpressions;
using OpenFolder.Core.Networking;

namespace OpenFolder.App.Windows.Networking;

public enum MdnsPublishStatus
{
    Published,
    PartiallyAvailable,
    Unavailable,
}

public sealed record MdnsPublishResult(
    MdnsPublishStatus Status,
    Uri? HostAddress);

public sealed partial class WindowsMdnsPublisher : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly List<DnsServiceInterop.Registration> registrations = [];
    private bool disposed;

    public bool IsPublished => registrations.Any(
        registration => registration.IsRegistered);

    public async Task<MdnsPublishResult> PublishAsync(
        string computerName,
        int port,
        IReadOnlyCollection<NetworkCandidate> interfaces,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        string normalized = NormalizeComputerNameOrThrow(computerName);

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
                    normalized,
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
                new Uri($"http://{normalized}.local:{port}/"));
        }
        finally
        {
            gate.Release();
        }
    }

    internal static string NormalizeComputerNameOrThrow(string computerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(computerName);
        string normalized = computerName.ToLowerInvariant();
        if (!ComputerNamePattern().IsMatch(normalized))
        {
            throw new ArgumentException(
                "The computer name must be a valid DNS label (1-63 ASCII letters, digits or hyphens, no leading/trailing hyphen).",
                nameof(computerName));
        }
        return normalized;
    }

    [GeneratedRegex(
        "^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ComputerNamePattern();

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
