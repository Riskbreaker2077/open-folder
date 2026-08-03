using System.Net;

namespace OpenFolder.Core.Networking;

public enum NetworkProfile
{
    Unknown,
    Private,
    Public,
    DomainAuthenticated,
}

public enum NetworkInterfaceKind
{
    Physical,
    Loopback,
    Tunnel,
    Virtual,
}

public sealed record NetworkCandidate
{
    public required string InterfaceId { get; init; }
    public required IPAddress Address { get; init; }
    public required bool IsUp { get; init; }
    public required NetworkProfile Profile { get; init; }
    public required bool HasGateway { get; init; }
    public required NetworkInterfaceKind Kind { get; init; }
    public required int Metric { get; init; }
    public required int InterfaceIndex { get; init; }
}
