using OpenFolder.Core.Runtime;

namespace OpenFolder.Core.Engine;

public enum EngineGroupStatus
{
    Started,
    NoPrivateNetwork,
    Failed,
    Stopped,
}

public sealed record EngineGroupResult(
    EngineGroupStatus Status,
    RuntimeSnapshot Snapshot,
    EngineLease? Lease,
    string? FailureCode)
{
    public static EngineGroupResult Started(
        RuntimeSnapshot snapshot,
        EngineLease lease)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(lease);
        return new EngineGroupResult(
            EngineGroupStatus.Started,
            snapshot,
            lease,
            null);
    }

    public static EngineGroupResult NoPrivateNetwork()
    {
        return new EngineGroupResult(
            EngineGroupStatus.NoPrivateNetwork,
            RuntimeSnapshot.NoPrivateNetwork(),
            null,
            null);
    }

    public static EngineGroupResult Failed(string failureCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCode);
        return new EngineGroupResult(
            EngineGroupStatus.Failed,
            RuntimeSnapshot.Error(failureCode),
            null,
            failureCode);
    }

    public static EngineGroupResult Stopped()
    {
        return new EngineGroupResult(
            EngineGroupStatus.Stopped,
            RuntimeSnapshot.Stopped(),
            null,
            null);
    }
}
