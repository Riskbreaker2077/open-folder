using System.Collections.ObjectModel;

namespace OpenFolder.Core.Files;

public sealed record CatalogReadResult(
    bool IsSuccess,
    IReadOnlyList<FileItem> Items,
    string? ErrorCode)
{
    public static CatalogReadResult Success(IReadOnlyList<FileItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new CatalogReadResult(true, items, null);
    }

    public static CatalogReadResult Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new CatalogReadResult(false, Array.Empty<FileItem>(), errorCode);
    }
}

public sealed record CreateDirectoryResult(
    bool IsCreated,
    FileItem? Item,
    string? ErrorCode)
{
    public static CreateDirectoryResult Created(FileItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new CreateDirectoryResult(true, item, null);
    }

    public static CreateDirectoryResult Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new CreateDirectoryResult(false, null, errorCode);
    }
}

public sealed class SharedFolderCatalog
{
    private readonly string root;

    public SharedFolderCatalog(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        this.root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        Directory.CreateDirectory(this.root);
    }

    public Task<CatalogReadResult> ListAsync(
        string relativeDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(relativeDirectory);
        return Task.Run(
            () => ListCore(relativeDirectory, cancellationToken),
            cancellationToken);
    }

    public Task<CreateDirectoryResult> CreateDirectoryAsync(
        string relativeParent,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(relativeParent);
        ArgumentNullException.ThrowIfNull(name);
        return Task.Run(
            () => CreateDirectoryCore(relativeParent, name, cancellationToken),
            cancellationToken);
    }

    private CatalogReadResult ListCore(
        string relativeDirectory,
        CancellationToken cancellationToken)
    {
        PathValidationResult validation = PathConfinement.Resolve(root, relativeDirectory);
        if (!validation.IsValid)
        {
            return CatalogReadResult.Failure(validation.ErrorCode!);
        }

        try
        {
            if (!Directory.Exists(validation.FullPath))
            {
                return CatalogReadResult.Failure("Files.InvalidName");
            }

            var items = new List<FileItem>();
            foreach (string path in Directory.EnumerateFileSystemEntries(validation.FullPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (FileCopyService.IsTemporaryName(Path.GetFileName(path)))
                {
                    continue;
                }

                FileAttributes attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }

                items.Add(Project(path, attributes));
            }

            FileItem[] ordered = items
                .OrderBy(item =>
                    item.Kind == FileItemKind.Directory ? 0 : 1)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return CatalogReadResult.Success(new ReadOnlyCollection<FileItem>(ordered));
        }
        catch (UnauthorizedAccessException)
        {
            return CatalogReadResult.Failure("Files.AccessDenied");
        }
        catch (IOException)
        {
            return CatalogReadResult.Failure("Files.StorageFull");
        }
    }

    private CreateDirectoryResult CreateDirectoryCore(
        string relativeParent,
        string name,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(name) ||
            name.Contains(Path.DirectorySeparatorChar) ||
            name.Contains(Path.AltDirectorySeparatorChar))
        {
            return CreateDirectoryResult.Failure("Files.InvalidName");
        }

        PathValidationResult parent = PathConfinement.Resolve(root, relativeParent);
        if (!parent.IsValid)
        {
            return CreateDirectoryResult.Failure(parent.ErrorCode!);
        }

        PathValidationResult child = PathConfinement.Resolve(
            root,
            Path.Combine(relativeParent, name));
        if (!child.IsValid)
        {
            return CreateDirectoryResult.Failure(
                child.ErrorCode == "Files.OutsideRoot"
                    ? "Files.InvalidName"
                    : child.ErrorCode!);
        }

        try
        {
            if (!Directory.Exists(parent.FullPath))
            {
                return CreateDirectoryResult.Failure("Files.InvalidName");
            }

            if (Directory.Exists(child.FullPath) || File.Exists(child.FullPath))
            {
                return CreateDirectoryResult.Failure("Files.NameConflict");
            }

            DirectoryInfo created = Directory.CreateDirectory(child.FullPath!);
            return CreateDirectoryResult.Created(
                Project(created.FullName, created.Attributes));
        }
        catch (UnauthorizedAccessException)
        {
            return CreateDirectoryResult.Failure("Files.AccessDenied");
        }
        catch (IOException)
        {
            return CreateDirectoryResult.Failure("Files.StorageFull");
        }
    }

    private FileItem Project(string path, FileAttributes attributes)
    {
        bool isDirectory = (attributes & FileAttributes.Directory) != 0;
        var info = new FileInfo(path);
        return new FileItem(
            Path.GetFileName(path),
            Path.GetRelativePath(root, path),
            isDirectory ? FileItemKind.Directory : FileItemKind.File,
            isDirectory ? null : info.Length,
            new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero));
    }
}
