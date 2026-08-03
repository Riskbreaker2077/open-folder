using System.Text.Json;

namespace OpenFolder.Core.Engine;

public sealed record EngineManifest
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public required int SchemaVersion { get; init; }

    public required string EngineVersion { get; init; }

    public required string Executable { get; init; }

    public required string ExecutableSha256 { get; init; }

    public required string ArchiveSha256 { get; init; }

    public required string ReleaseUrl { get; init; }

    public static async Task<EngineManifest> LoadAsync(
        string manifestPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestPath);
        await using FileStream stream = new(
            manifestPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);
        EngineManifest? manifest = await JsonSerializer.DeserializeAsync<EngineManifest>(
            stream,
            SerializerOptions,
            cancellationToken);
        return manifest ?? throw new InvalidDataException("The engine manifest is empty.");
    }
}
