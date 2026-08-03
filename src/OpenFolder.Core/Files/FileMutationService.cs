namespace OpenFolder.Core.Files;

public sealed record FileMutationResult(bool IsSuccess, string? ErrorCode)
{
    public static FileMutationResult Success { get; } = new(true, null);

    public static FileMutationResult Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new FileMutationResult(false, errorCode);
    }
}

public sealed class FileMutationService
{
    private readonly string root;
    private readonly IRecycleBin recycleBin;

    public FileMutationService(string root, IRecycleBin recycleBin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        ArgumentNullException.ThrowIfNull(recycleBin);
        this.root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        this.recycleBin = recycleBin;
    }

    public Task<FileMutationResult> RenameAsync(
        string relativePath,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        ArgumentNullException.ThrowIfNull(newName);
        return Task.Run(
            () => RenameCore(relativePath, newName, cancellationToken),
            cancellationToken);
    }

    public async Task<FileMutationResult> DeleteAsync(
        string relativePath,
        bool confirmed,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        if (!confirmed)
        {
            return FileMutationResult.Failure("Files.Cancelled");
        }

        PathValidationResult validation = PathConfinement.Resolve(root, relativePath);
        if (!validation.IsValid)
        {
            return FileMutationResult.Failure(validation.ErrorCode!);
        }

        if (!File.Exists(validation.FullPath) && !Directory.Exists(validation.FullPath))
        {
            return FileMutationResult.Failure("Files.InvalidName");
        }

        try
        {
            bool recycled = await recycleBin.RecycleAsync(
                validation.FullPath!,
                cancellationToken);
            return recycled
                ? FileMutationResult.Success
                : FileMutationResult.Failure("Files.RecycleUnavailable");
        }
        catch (OperationCanceledException)
        {
            return FileMutationResult.Failure("Files.Cancelled");
        }
        catch (UnauthorizedAccessException)
        {
            return FileMutationResult.Failure("Files.AccessDenied");
        }
        catch (IOException)
        {
            return FileMutationResult.Failure("Files.RecycleUnavailable");
        }
    }

    private FileMutationResult RenameCore(
        string relativePath,
        string newName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(newName) ||
            newName.Contains(Path.DirectorySeparatorChar) ||
            newName.Contains(Path.AltDirectorySeparatorChar))
        {
            return FileMutationResult.Failure("Files.InvalidName");
        }

        PathValidationResult source = PathConfinement.Resolve(root, relativePath);
        if (!source.IsValid)
        {
            return FileMutationResult.Failure(source.ErrorCode!);
        }

        string parentRelative = Path.GetDirectoryName(relativePath) ?? "";
        PathValidationResult destination = PathConfinement.Resolve(
            root,
            Path.Combine(parentRelative, newName));
        if (!destination.IsValid)
        {
            return FileMutationResult.Failure(
                destination.ErrorCode == "Files.OutsideRoot"
                    ? "Files.InvalidName"
                    : destination.ErrorCode!);
        }

        try
        {
            bool sourceIsDirectory = Directory.Exists(source.FullPath);
            if (!sourceIsDirectory && !File.Exists(source.FullPath))
            {
                return FileMutationResult.Failure("Files.InvalidName");
            }

            bool sameWindowsPath = string.Equals(
                source.FullPath,
                destination.FullPath,
                StringComparison.OrdinalIgnoreCase);
            if (!sameWindowsPath &&
                (Directory.Exists(destination.FullPath) || File.Exists(destination.FullPath)))
            {
                return FileMutationResult.Failure("Files.NameConflict");
            }

            if (sourceIsDirectory)
            {
                Directory.Move(source.FullPath!, destination.FullPath!);
            }
            else
            {
                File.Move(source.FullPath!, destination.FullPath!);
            }

            return FileMutationResult.Success;
        }
        catch (UnauthorizedAccessException)
        {
            return FileMutationResult.Failure("Files.AccessDenied");
        }
        catch (IOException)
        {
            return FileMutationResult.Failure("Files.NameConflict");
        }
    }
}
