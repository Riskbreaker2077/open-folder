namespace OpenFolder.Core.Engine;

public sealed record EngineLease
{
    public required int SchemaVersion { get; init; }
    public required Guid AppInstanceId { get; init; }
    public required DateTimeOffset CreatedAtUtc { get; init; }
    public required string EngineVersion { get; init; }
    public required string EngineSha256 { get; init; }
    public required int ExternalPort { get; init; }
    public required IReadOnlyList<EngineMember> Members { get; init; }
}

public sealed record EngineMember
{
    public required int ProcessId { get; init; }
    public required DateTimeOffset ProcessStartedAtUtc { get; init; }
    public required string ExecutablePath { get; init; }
    public required string InterfaceId { get; init; }
    public required string ListenAddress { get; init; }
    public required string WorkingDirectory { get; init; }
}
