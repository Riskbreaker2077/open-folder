namespace OpenFolder.Core.Files;

public interface IRecycleBin
{
    Task<bool> RecycleAsync(
        string fullPath,
        CancellationToken cancellationToken = default);
}
