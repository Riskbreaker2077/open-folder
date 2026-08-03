namespace OpenFolder.Core.Files;

public enum CopyOperationState
{
    Validating,
    Copying,
    Promoting,
    Completed,
    Cancelled,
    Failed,
}

public sealed record CopyProgress(long BytesCopied, long TotalBytes);

public sealed class CopyOperation
{
    private readonly object syncRoot = new();
    private long bytesCopied;
    private CopyOperationState state = CopyOperationState.Validating;

    internal CopyOperation(
        string source,
        string destinationRelativePath,
        string temporaryName,
        long totalBytes)
    {
        OperationId = Guid.NewGuid();
        Source = source;
        DestinationRelativePath = destinationRelativePath;
        TemporaryName = temporaryName;
        TotalBytes = totalBytes;
        StartedAt = DateTimeOffset.UtcNow;
    }

    public Guid OperationId { get; }

    public string Source { get; }

    public string DestinationRelativePath { get; internal set; }

    public string TemporaryName { get; }

    public long BytesCopied => Interlocked.Read(ref bytesCopied);

    public long TotalBytes { get; }

    public DateTimeOffset StartedAt { get; }

    public CopyOperationState State
    {
        get
        {
            lock (syncRoot)
            {
                return state;
            }
        }
    }

    public bool ShouldShowProgress =>
        State == CopyOperationState.Copying &&
        DateTimeOffset.UtcNow - StartedAt >= TimeSpan.FromMilliseconds(500);

    internal void AddBytes(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Interlocked.Add(ref bytesCopied, count);
    }

    internal void SetState(CopyOperationState next)
    {
        lock (syncRoot)
        {
            state = next;
        }
    }
}

public sealed record CopyResult(
    bool IsSuccess,
    string? DestinationRelativePath,
    string? ErrorCode,
    CopyOperation Operation);
