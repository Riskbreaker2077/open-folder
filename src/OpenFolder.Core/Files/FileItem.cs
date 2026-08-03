namespace OpenFolder.Core.Files;

public enum FileItemKind
{
    File,
    Directory,
}

public sealed record FileItem(
    string Name,
    string RelativePath,
    FileItemKind Kind,
    long? Size,
    DateTimeOffset ModifiedAt);
