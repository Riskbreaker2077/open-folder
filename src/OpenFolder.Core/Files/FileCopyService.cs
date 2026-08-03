namespace OpenFolder.Core.Files;

public delegate Task StreamCopyHandler(
    Stream input,
    Stream output,
    IProgress<long>? progress,
    CancellationToken cancellationToken);

public sealed class FileCopyService
{
    private const string TemporaryPrefix = ".openfolder-";
    private readonly string root;
    private readonly StreamCopyHandler streamCopy;

    public FileCopyService(string root, StreamCopyHandler? streamCopy = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        this.root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        Directory.CreateDirectory(this.root);
        this.streamCopy = streamCopy ?? CopyStreamAsync;
    }

    public async Task<CopyResult> CopyAsync(
        string source,
        string destinationRelativeDirectory,
        CopyConflictPolicy conflictPolicy = CopyConflictPolicy.Cancel,
        IProgress<CopyProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentNullException.ThrowIfNull(destinationRelativeDirectory);

        string canonicalSource = Path.GetFullPath(source);
        PathValidationResult directoryValidation =
            PathConfinement.Resolve(root, destinationRelativeDirectory);
        string sourceName = Path.GetFileName(
            Path.TrimEndingDirectorySeparator(canonicalSource));
        string temporaryName = $"{TemporaryPrefix}copy-{Guid.NewGuid():N}.tmp";
        long totalBytes = GetTotalBytes(canonicalSource);
        var operation = new CopyOperation(
            canonicalSource,
            Path.Combine(destinationRelativeDirectory, sourceName),
            temporaryName,
            totalBytes);

        if (!directoryValidation.IsValid || !Directory.Exists(directoryValidation.FullPath))
        {
            return Fail(operation, directoryValidation.ErrorCode ?? "Files.InvalidName");
        }

        if (!File.Exists(canonicalSource) && !Directory.Exists(canonicalSource))
        {
            return Fail(operation, "Files.InvalidName");
        }

        if (IsReparsePoint(canonicalSource))
        {
            return Fail(operation, "Files.ReparsePoint");
        }

        if (Directory.Exists(canonicalSource) &&
            PathConfinement.IsRecursiveCopy(canonicalSource, directoryValidation.FullPath!))
        {
            return Fail(operation, "Files.RecursiveCopy");
        }

        string destination = Path.Combine(directoryValidation.FullPath!, sourceName);
        if (Exists(destination))
        {
            if (conflictPolicy == CopyConflictPolicy.Cancel)
            {
                operation.SetState(CopyOperationState.Cancelled);
                return new CopyResult(false, null, "Files.Cancelled", operation);
            }

            if (conflictPolicy == CopyConflictPolicy.KeepBoth)
            {
                destination = FindAvailableName(directoryValidation.FullPath!, sourceName);
                operation.DestinationRelativePath = Path.GetRelativePath(root, destination);
            }
        }

        string temporary = Path.Combine(directoryValidation.FullPath!, temporaryName);
        var byteProgress = new InlineProgress<long>(count =>
        {
            operation.AddBytes(count);
            progress?.Report(new CopyProgress(operation.BytesCopied, operation.TotalBytes));
        });

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            operation.SetState(CopyOperationState.Copying);
            if (Directory.Exists(canonicalSource))
            {
                await CopyDirectoryAsync(
                    canonicalSource,
                    temporary,
                    byteProgress,
                    cancellationToken);
            }
            else
            {
                await CopyFileAsync(
                    canonicalSource,
                    temporary,
                    byteProgress,
                    cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            operation.SetState(CopyOperationState.Promoting);
            Promote(
                temporary,
                destination,
                conflictPolicy == CopyConflictPolicy.Replace);
            operation.SetState(CopyOperationState.Completed);
            return new CopyResult(
                true,
                Path.GetRelativePath(root, destination),
                null,
                operation);
        }
        catch (OperationCanceledException)
        {
            operation.SetState(CopyOperationState.Cancelled);
            return new CopyResult(false, null, "Files.Cancelled", operation);
        }
        catch (CopyValidationException exception)
        {
            return Fail(operation, exception.ErrorCode);
        }
        catch (UnauthorizedAccessException)
        {
            return Fail(operation, "Files.AccessDenied");
        }
        catch (IOException)
        {
            return Fail(operation, "Files.StorageFull");
        }
        finally
        {
            DeleteTemporary(temporary);
        }
    }

    public static bool IsTemporaryName(string name)
    {
        return name.StartsWith(TemporaryPrefix, StringComparison.Ordinal);
    }

    private async Task CopyDirectoryAsync(
        string source,
        string destination,
        IProgress<long> progress,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(destination);
        foreach (string directory in Directory.EnumerateDirectories(
            source,
            "*",
            SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsReparsePoint(directory))
            {
                throw new CopyValidationException("Files.ReparsePoint");
            }

            Directory.CreateDirectory(
                Path.Combine(destination, Path.GetRelativePath(source, directory)));
        }

        foreach (string file in Directory.EnumerateFiles(
            source,
            "*",
            SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsReparsePoint(file))
            {
                throw new CopyValidationException("Files.ReparsePoint");
            }

            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await CopyFileAsync(file, target, progress, cancellationToken);
        }
    }

    private async Task CopyFileAsync(
        string source,
        string destination,
        IProgress<long> progress,
        CancellationToken cancellationToken)
    {
        await using FileStream input = new(
            source,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);
        await using FileStream output = new(
            destination,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            options: FileOptions.Asynchronous | FileOptions.WriteThrough);
        await streamCopy(input, output, progress, cancellationToken);
        await output.FlushAsync(cancellationToken);
        output.Flush(flushToDisk: true);
    }

    private static async Task CopyStreamAsync(
        Stream input,
        Stream output,
        IProgress<long>? progress,
        CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            progress?.Report(read);
        }
    }

    private static long GetTotalBytes(string source)
    {
        try
        {
            if (File.Exists(source))
            {
                return new FileInfo(source).Length;
            }

            if (Directory.Exists(source))
            {
                return Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
                    .Sum(path => new FileInfo(path).Length);
            }
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            return 0;
        }

        return 0;
    }

    private static string FindAvailableName(string directory, string originalName)
    {
        string extension = Path.GetExtension(originalName);
        string stem = Path.GetFileNameWithoutExtension(originalName);
        for (int index = 2; index < int.MaxValue; index++)
        {
            string candidate = Path.Combine(directory, $"{stem} ({index}){extension}");
            if (!Exists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException("No available destination name.");
    }

    private static void Promote(string temporary, string destination, bool replace)
    {
        if (!replace || !Exists(destination))
        {
            Move(temporary, destination);
            return;
        }

        string backup = Path.Combine(
            Path.GetDirectoryName(destination)!,
            $"{TemporaryPrefix}backup-{Guid.NewGuid():N}.tmp");
        bool destinationMoved = false;
        bool promoted = false;
        try
        {
            Move(destination, backup);
            destinationMoved = true;
            Move(temporary, destination);
            promoted = true;
            DeleteTemporary(backup);
        }
        catch
        {
            if (destinationMoved && !promoted && !Exists(destination))
            {
                Move(backup, destination);
            }

            throw;
        }
    }

    private static void Move(string source, string destination)
    {
        if (Directory.Exists(source))
        {
            Directory.Move(source, destination);
        }
        else
        {
            File.Move(source, destination);
        }
    }

    private static bool Exists(string path)
    {
        return File.Exists(path) || Directory.Exists(path);
    }

    private static bool IsReparsePoint(string path)
    {
        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }

    private static CopyResult Fail(CopyOperation operation, string errorCode)
    {
        operation.SetState(CopyOperationState.Failed);
        return new CopyResult(false, null, errorCode, operation);
    }

    private static void DeleteTemporary(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            // Cleanup is best effort; temporary names are never shown by the catalog.
        }
    }

    private sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value)
        {
            report(value);
        }
    }

    private sealed class CopyValidationException(string errorCode) : Exception
    {
        public string ErrorCode { get; } = errorCode;
    }
}
