using System.Net;
using System.Net.Sockets;

namespace OpenFolder.Core.Networking;

public enum MdnsResponderStatus
{
    Active,
    PartiallyActive,
    Unavailable,
}

/// <summary>
/// Answers mDNS address queries for the names this computer publishes.
/// Windows answers legacy unicast queries only over multicast, which networks
/// that isolate clients discard before the answer reaches a tablet; this
/// responder answers those queries by unicast instead.
/// </summary>
public sealed class MdnsResponder : IAsyncDisposable
{
    public const int MulticastPort = 5353;

    private static readonly IPAddress GroupAddress =
        IPAddress.Parse("224.0.0.251");

    private const int MaxDatagramLength = 4096;

    private readonly int port;
    private readonly SemaphoreSlim gate = new(1, 1);
    private HashSet<string> answeredNames = new(StringComparer.Ordinal);
    private IPAddress[] answerAddresses = [];
    private CancellationTokenSource? pumpLifetime;
    private Socket? socket;
    private Task? pump;
    private bool disposed;

    public MdnsResponder(int port = MulticastPort)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
        this.port = port;
    }

    public MdnsResponderStatus Status { get; private set; } =
        MdnsResponderStatus.Unavailable;

    public int Port => port;

    public async Task<MdnsResponderStatus> StartAsync(
        IEnumerable<string> hostNames,
        IReadOnlyCollection<NetworkCandidate> interfaces,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(hostNames);
        ArgumentNullException.ThrowIfNull(interfaces);

        string[] names = hostNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (names.Length == 0)
        {
            throw new ArgumentException(
                "At least one host name is required.",
                nameof(hostNames));
        }

        NetworkCandidate[] approved =
            NetworkSelection.SelectApproved(interfaces).ToArray();
        if (approved.Length != interfaces.Count)
        {
            throw new ArgumentException(
                "All responder interfaces must be approved.",
                nameof(interfaces));
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            await StopCoreAsync();
            if (approved.Length == 0)
            {
                return Status;
            }

            var created = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Dgram,
                ProtocolType.Udp);
            try
            {
                // The native responder already owns this port; sharing it is
                // what lets both answer on the same machine.
                created.SetSocketOption(
                    SocketOptionLevel.Socket,
                    SocketOptionName.ReuseAddress,
                    true);
                created.Bind(new IPEndPoint(IPAddress.Any, port));
            }
            catch (SocketException)
            {
                created.Dispose();
                return Status;
            }

            List<IPAddress> joined = [];
            foreach (NetworkCandidate candidate in approved)
            {
                try
                {
                    created.SetSocketOption(
                        SocketOptionLevel.IP,
                        SocketOptionName.AddMembership,
                        new MulticastOption(GroupAddress, candidate.Address));
                    joined.Add(candidate.Address);
                }
                catch (SocketException)
                {
                    // This interface stays unannounced.
                }
            }

            if (joined.Count == 0)
            {
                created.Dispose();
                return Status;
            }

            answeredNames = new HashSet<string>(names, StringComparer.Ordinal);
            answerAddresses = [.. joined];
            socket = created;
            pumpLifetime = new CancellationTokenSource();
            pump = PumpAsync(created, pumpLifetime.Token);
            Status = joined.Count == approved.Length
                ? MdnsResponderStatus.Active
                : MdnsResponderStatus.PartiallyActive;
            return Status;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            await StopCoreAsync();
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
            await StopCoreAsync();
            disposed = true;
        }
        finally
        {
            gate.Release();
            gate.Dispose();
        }
    }

    /// <summary>
    /// Picks the approved address that shares the longest prefix with the
    /// asking client, so a machine on several networks answers with the one
    /// the client can actually reach.
    /// </summary>
    public static IPAddress SelectAnswerAddress(
        IPAddress remote,
        IReadOnlyList<IPAddress> candidates)
    {
        IPAddress best = candidates[0];
        int bestScore = -1;
        byte[] remoteBytes = remote.GetAddressBytes();
        foreach (IPAddress candidate in candidates)
        {
            byte[] candidateBytes = candidate.GetAddressBytes();
            if (candidateBytes.Length != remoteBytes.Length)
            {
                continue;
            }

            int score = 0;
            for (int index = 0; index < remoteBytes.Length; index++)
            {
                int difference = remoteBytes[index] ^ candidateBytes[index];
                if (difference == 0)
                {
                    score += 8;
                    continue;
                }

                while ((difference & 0x80) == 0)
                {
                    score++;
                    difference <<= 1;
                }

                break;
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    private async Task StopCoreAsync()
    {
        if (pumpLifetime is not null)
        {
            await pumpLifetime.CancelAsync();
        }

        // Disposing the socket releases a receive that is already blocked.
        socket?.Dispose();
        if (pump is not null)
        {
            try
            {
                await pump;
            }
            catch (OperationCanceledException)
            {
                // Expected while stopping.
            }
            catch (SocketException)
            {
                // The socket was already gone.
            }
            catch (ObjectDisposedException)
            {
                // The socket was already gone.
            }
        }

        pumpLifetime?.Dispose();
        pumpLifetime = null;
        pump = null;
        socket = null;
        answeredNames = new HashSet<string>(StringComparer.Ordinal);
        answerAddresses = [];
        Status = MdnsResponderStatus.Unavailable;
    }

    private async Task PumpAsync(Socket active, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[MaxDatagramLength];
        var any = new IPEndPoint(IPAddress.Any, 0);
        while (!cancellationToken.IsCancellationRequested)
        {
            SocketReceiveFromResult received;
            try
            {
                received = await active.ReceiveFromAsync(
                    buffer,
                    SocketFlags.None,
                    any,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                continue;
            }

            if (received.RemoteEndPoint is not IPEndPoint remote ||
                remote.AddressFamily != AddressFamily.InterNetwork)
            {
                continue;
            }

            MdnsQuestion? question = MdnsMessage.ParseQuestion(
                buffer.AsSpan(0, received.ReceivedBytes));
            if (question is null ||
                !answeredNames.Contains(question.Name) ||
                (question.Type != MdnsMessage.TypeA &&
                    question.Type != MdnsMessage.TypeAny))
            {
                continue;
            }

            bool legacy = remote.Port != port;
            byte[] answer = MdnsMessage.BuildAnswer(
                question,
                SelectAnswerAddress(remote.Address, answerAddresses),
                legacy ? MdnsResponseMode.Unicast : MdnsResponseMode.Multicast);
            EndPoint destination = legacy
                ? remote
                : new IPEndPoint(GroupAddress, port);
            try
            {
                await active.SendToAsync(
                    answer,
                    SocketFlags.None,
                    destination,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                // A single unreachable client never stops the responder.
            }
        }
    }
}
