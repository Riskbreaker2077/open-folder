using System.Text.Json;

namespace OpenFolder.Core.Engine;

public static class HfsConfigWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    public static async Task<string> WriteAsync(
        string workingDirectory,
        HfsConfig config,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);
        ArgumentNullException.ThrowIfNull(config);

        string directory = Path.GetFullPath(workingDirectory);
        string destination = Path.Combine(directory, "config.yaml");
        string temporary = Path.Combine(
            directory,
            $".config-{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(directory);
            await using (FileStream stream = new(
                temporary,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                options: FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    config,
                    SerializerOptions,
                    cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, destination, overwrite: true);
            return destination;
        }
        finally
        {
            TryDelete(temporary);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            // Best effort; config publication has already succeeded or failed.
        }
    }
}
