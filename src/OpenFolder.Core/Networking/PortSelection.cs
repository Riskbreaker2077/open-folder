using System.Diagnostics;
using System.Net;
using OpenFolder.Core.Engine;

namespace OpenFolder.Core.Networking;

public interface IPortAvailabilityProbe
{
    ValueTask<bool> CanReserveAsync(
        IPAddress address,
        int port,
        CancellationToken cancellationToken = default);
}

public sealed record PortSelectionResult(
    bool IsSelected,
    int? Port,
    string? ErrorCode)
{
    public static PortSelectionResult Selected(int port)
    {
        return new PortSelectionResult(true, port, null);
    }

    public static PortSelectionResult Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new PortSelectionResult(false, null, errorCode);
    }
}

public static class PortSelection
{
    public static async Task<PortSelectionResult> SelectAsync(
        int preferredPort,
        IReadOnlyCollection<IPAddress> addresses,
        IPortAvailabilityProbe probe,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(preferredPort, 1024);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(preferredPort, 65535);
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(probe);
        if (addresses.Count == 0)
        {
            return PortSelectionResult.Failure("Network.NoPrivateInterface");
        }

        var stopwatch = Stopwatch.StartNew();
        IEnumerable<int> candidates = CandidatePorts(preferredPort);
        foreach (int port in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan remaining = timeout - stopwatch.Elapsed;
            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            using var attemptSource = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);
            attemptSource.CancelAfter(remaining);
            try
            {
                bool common = true;
                foreach (IPAddress address in addresses)
                {
                    if (!await probe.CanReserveAsync(
                        address,
                        port,
                        attemptSource.Token))
                    {
                        common = false;
                        break;
                    }
                }

                if (common)
                {
                    return PortSelectionResult.Selected(port);
                }
            }
            catch (OperationCanceledException) when (
                !cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        return PortSelectionResult.Failure(EngineFailureCode.PortUnavailable);
    }

    private static IEnumerable<int> CandidatePorts(int preferredPort)
    {
        yield return preferredPort;
        for (int port = 8081; port <= 65535; port++)
        {
            if (port != preferredPort)
            {
                yield return port;
            }
        }
    }
}
