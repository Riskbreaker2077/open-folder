namespace OpenFolder.Core.Files;

public static class PathConfinement
{
    private static readonly HashSet<string> ReservedNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CON",
            "PRN",
            "AUX",
            "NUL",
            "COM1",
            "COM2",
            "COM3",
            "COM4",
            "COM5",
            "COM6",
            "COM7",
            "COM8",
            "COM9",
            "LPT1",
            "LPT2",
            "LPT3",
            "LPT4",
            "LPT5",
            "LPT6",
            "LPT7",
            "LPT8",
            "LPT9",
        };

    public static PathValidationResult Resolve(string root, string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        ArgumentNullException.ThrowIfNull(relativePath);

        if (IsDevicePath(relativePath) || Path.IsPathRooted(relativePath))
        {
            return PathValidationResult.Invalid("Files.OutsideRoot");
        }

        string[] segments = relativePath.Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.None);
        foreach (string segment in segments)
        {
            if (segment is "." or "..")
            {
                return PathValidationResult.Invalid("Files.OutsideRoot");
            }

            if (segment.Length == 0 && relativePath.Length != 0)
            {
                return PathValidationResult.Invalid("Files.InvalidName");
            }

            if (segment.Length > 0 && !IsValidName(segment))
            {
                return PathValidationResult.Invalid("Files.InvalidName");
            }
        }

        try
        {
            string canonicalRoot = Path.GetFullPath(root);
            string candidate = Path.GetFullPath(Path.Combine(canonicalRoot, relativePath));
            if (!IsWithinRoot(canonicalRoot, candidate))
            {
                return PathValidationResult.Invalid("Files.OutsideRoot");
            }

            if (ContainsReparsePoint(canonicalRoot, candidate))
            {
                return PathValidationResult.Invalid("Files.ReparsePoint");
            }

            return PathValidationResult.Valid(candidate);
        }
        catch (Exception exception) when (
            exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return PathValidationResult.Invalid("Files.InvalidName");
        }
        catch (UnauthorizedAccessException)
        {
            return PathValidationResult.Invalid("Files.AccessDenied");
        }
    }

    public static bool IsWithinRoot(string root, string candidate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        ArgumentException.ThrowIfNullOrWhiteSpace(candidate);

        try
        {
            string canonicalRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            string canonicalCandidate =
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate));
            if (string.Equals(
                canonicalRoot,
                canonicalCandidate,
                StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string rootPrefix = canonicalRoot + Path.DirectorySeparatorChar;
            return canonicalCandidate.StartsWith(
                rootPrefix,
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (
            exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    public static bool IsRecursiveCopy(string sourceDirectory, string destinationDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);

        string source = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(sourceDirectory));
        string destination = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(destinationDirectory));
        return IsWithinRoot(source, destination);
    }

    private static bool IsValidName(string name)
    {
        if (name.EndsWith(' ') ||
            name.EndsWith('.') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return false;
        }

        string stem = name.Split('.', 2)[0];
        return !ReservedNames.Contains(stem);
    }

    private static bool IsDevicePath(string path)
    {
        return path.StartsWith(@"\\?\", StringComparison.Ordinal) ||
            path.StartsWith(@"\\.\", StringComparison.Ordinal) ||
            path.StartsWith(@"\??\", StringComparison.Ordinal);
    }

    private static bool ContainsReparsePoint(string root, string candidate)
    {
        if (IsReparsePoint(root))
        {
            return true;
        }

        string relative = Path.GetRelativePath(root, candidate);
        if (relative == ".")
        {
            return false;
        }

        string current = root;
        foreach (string segment in relative.Split(
            Path.DirectorySeparatorChar,
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (IsReparsePoint(current))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsReparsePoint(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return false;
        }

        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }
}
