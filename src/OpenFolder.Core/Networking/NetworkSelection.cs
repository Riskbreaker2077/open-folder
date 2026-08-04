using System.Net;
using System.Net.Sockets;

namespace OpenFolder.Core.Networking;

public static class NetworkSelection
{
    public static IReadOnlyList<NetworkCandidate> SelectApproved(
        IEnumerable<NetworkCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        return candidates
            .Where(IsApproved)
            .GroupBy(candidate => candidate.Address)
            .Select(group => group
                .OrderBy(candidate => candidate.Metric)
                .ThenBy(candidate => candidate.InterfaceIndex)
                .First())
            .OrderBy(candidate => candidate.Metric)
            .ThenBy(candidate => candidate.InterfaceIndex)
            .ThenBy(candidate => AddressAsUInt32(candidate.Address))
            .ToArray();
    }

    public static bool IsRfc1918(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        byte[] bytes = address.GetAddressBytes();
        return bytes[0] == 10 ||
            (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) ||
            (bytes[0] == 192 && bytes[1] == 168);
    }

    private static bool IsApproved(NetworkCandidate candidate)
    {
        return candidate.IsUp &&
            candidate.Profile is NetworkProfile.Private or NetworkProfile.Public &&
            candidate.HasGateway &&
            candidate.Kind == NetworkInterfaceKind.Physical &&
            candidate.Metric >= 0 &&
            candidate.InterfaceIndex > 0 &&
            IsRfc1918(candidate.Address);
    }

    private static uint AddressAsUInt32(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        return ((uint)bytes[0] << 24) |
            ((uint)bytes[1] << 16) |
            ((uint)bytes[2] << 8) |
            bytes[3];
    }
}
