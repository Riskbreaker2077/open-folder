using System.Net;
using System.Net.Sockets;
using System.Text;

namespace OpenFolder.Core.Networking;

public enum MdnsResponseMode
{
    Unicast,
    Multicast,
}

public sealed record MdnsQuestion
{
    public required string Name { get; init; }
    public required ushort Type { get; init; }
    public required ushort TransactionId { get; init; }
    public required byte[] QuestionSection { get; init; }
}

/// <summary>
/// Parses mDNS queries and builds address answers. Pure format handling:
/// no sockets, no state and no exceptions for malformed input.
/// </summary>
public static class MdnsMessage
{
    public const ushort TypeA = 1;
    public const ushort TypeAny = 255;

    private const int HeaderLength = 12;
    private const int MaxLabelLength = 63;
    private const ushort ResponseFlags = 0x8400;
    private const ushort ClassInternet = 0x0001;
    private const ushort ClassInternetCacheFlush = 0x8001;
    private const uint UnicastTtlSeconds = 10;
    private const uint MulticastTtlSeconds = 120;

    public static MdnsQuestion? ParseQuestion(ReadOnlySpan<byte> datagram)
    {
        if (datagram.Length < HeaderLength)
        {
            return null;
        }

        ushort flags = ReadUInt16(datagram, 2);
        bool isResponse = (flags & 0x8000) != 0;
        if (isResponse || ReadUInt16(datagram, 4) < 1)
        {
            return null;
        }

        List<string> labels = [];
        int index = HeaderLength;
        while (true)
        {
            if (index >= datagram.Length)
            {
                return null;
            }

            int length = datagram[index];
            if (length == 0)
            {
                break;
            }

            // Anything above a plain label is either a compression pointer or
            // corrupt; the question of an mDNS query never needs either.
            if (length > MaxLabelLength || index + 1 + length > datagram.Length)
            {
                return null;
            }

            labels.Add(Encoding.ASCII.GetString(
                datagram.Slice(index + 1, length)));
            index += 1 + length;
        }

        if (labels.Count == 0)
        {
            return null;
        }

        int questionEnd = index + 1 + 4;
        if (questionEnd > datagram.Length)
        {
            return null;
        }

        return new MdnsQuestion
        {
            Name = string.Join('.', labels).ToLowerInvariant(),
            Type = ReadUInt16(datagram, index + 1),
            TransactionId = ReadUInt16(datagram, 0),
            QuestionSection = datagram[HeaderLength..questionEnd].ToArray(),
        };
    }

    public static byte[] BuildAnswer(
        MdnsQuestion question,
        IPAddress address,
        MdnsResponseMode mode)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(address);
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new ArgumentException(
                "Only IPv4 addresses are announced.",
                nameof(address));
        }

        bool unicast = mode == MdnsResponseMode.Unicast;
        List<byte> message = [];

        // A legacy responder must echo the identifier and the question so the
        // asking resolver can match the answer; a multicast answer carries
        // neither.
        AddUInt16(message, unicast ? question.TransactionId : (ushort)0);
        AddUInt16(message, ResponseFlags);
        AddUInt16(message, unicast ? (ushort)1 : (ushort)0);
        AddUInt16(message, 1);
        AddUInt16(message, 0);
        AddUInt16(message, 0);

        if (unicast)
        {
            message.AddRange(question.QuestionSection);
        }

        foreach (string label in question.Name.Split(
            '.',
            StringSplitOptions.RemoveEmptyEntries))
        {
            message.Add((byte)label.Length);
            message.AddRange(Encoding.ASCII.GetBytes(label));
        }

        message.Add(0);
        AddUInt16(message, TypeA);
        AddUInt16(message, unicast ? ClassInternet : ClassInternetCacheFlush);
        AddUInt32(message, unicast ? UnicastTtlSeconds : MulticastTtlSeconds);

        byte[] addressBytes = address.GetAddressBytes();
        AddUInt16(message, (ushort)addressBytes.Length);
        message.AddRange(addressBytes);
        return [.. message];
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> buffer, int offset) =>
        (ushort)((buffer[offset] << 8) | buffer[offset + 1]);

    private static void AddUInt16(List<byte> message, ushort value)
    {
        message.Add((byte)(value >> 8));
        message.Add((byte)(value & 0xFF));
    }

    private static void AddUInt32(List<byte> message, uint value)
    {
        message.Add((byte)(value >> 24));
        message.Add((byte)((value >> 16) & 0xFF));
        message.Add((byte)((value >> 8) & 0xFF));
        message.Add((byte)(value & 0xFF));
    }
}
