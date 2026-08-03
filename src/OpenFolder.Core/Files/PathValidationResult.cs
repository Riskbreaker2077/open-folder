namespace OpenFolder.Core.Files;

public sealed record PathValidationResult(
    bool IsValid,
    string? FullPath,
    string? ErrorCode)
{
    public static PathValidationResult Valid(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        return new PathValidationResult(true, fullPath, null);
    }

    public static PathValidationResult Invalid(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new PathValidationResult(false, null, errorCode);
    }
}
