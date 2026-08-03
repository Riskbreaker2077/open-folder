using System.Text.Json;

namespace OpenFolder.Core.Engine;

public sealed class EngineLeaseStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string leasePath;

    public EngineLeaseStore(string leasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(leasePath);
        this.leasePath = Path.GetFullPath(leasePath);
    }

    public async Task<EngineLease?> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(leasePath))
        {
            return null;
        }

        await using FileStream stream = new(
            leasePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);
        EngineLease? lease = await JsonSerializer.DeserializeAsync<EngineLease>(
            stream,
            SerializerOptions,
            cancellationToken);
        return lease is not null && IsStructurallyValid(lease)
            ? lease
            : throw new InvalidDataException("The engine lease is invalid.");
    }

    public async Task SaveAsync(
        EngineLease lease,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lease);
        if (!IsStructurallyValid(lease))
        {
            throw new ArgumentException("The engine lease is invalid.", nameof(lease));
        }

        string directory = Path.GetDirectoryName(leasePath)!;
        string temporary = Path.Combine(directory, $".engine-lease-{Guid.NewGuid():N}.tmp");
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
                    lease,
                    SerializerOptions,
                    cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, leasePath, overwrite: true);
        }
        finally
        {
            TryDelete(temporary);
        }
    }

    public Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? directory = Path.GetDirectoryName(leasePath);
        if (directory is not null && Directory.Exists(directory))
        {
            File.Delete(leasePath);
        }

        return Task.CompletedTask;
    }

    private static bool IsStructurallyValid(EngineLease lease)
    {
        return lease.SchemaVersion == 1 &&
            lease.AppInstanceId != Guid.Empty &&
            lease.CreatedAtUtc.Offset == TimeSpan.Zero &&
            string.Equals(lease.EngineVersion, "3.2.2", StringComparison.Ordinal) &&
            lease.EngineSha256 is { Length: 64 } &&
            lease.ExternalPort is >= 1024 and <= 65535 &&
            lease.Members is not null &&
            lease.Members.All(member =>
                member.ProcessId > 0 &&
                member.ProcessStartedAtUtc.Offset == TimeSpan.Zero &&
                !string.IsNullOrWhiteSpace(member.ExecutablePath) &&
                !string.IsNullOrWhiteSpace(member.InterfaceId) &&
                !string.IsNullOrWhiteSpace(member.ListenAddress) &&
                !string.IsNullOrWhiteSpace(member.WorkingDirectory));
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
            // Best effort; a temporary lease never grants process ownership.
        }
    }
}
