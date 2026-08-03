using System.Security.Cryptography;
using System.Text.RegularExpressions;
using OpenFolder.Core.Files;

namespace OpenFolder.Core.Engine;

public sealed record EngineIntegrityResult(bool IsValid, string? ErrorCode)
{
    public static EngineIntegrityResult Valid { get; } = new(true, null);

    public static EngineIntegrityResult Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new EngineIntegrityResult(false, errorCode);
    }
}

public static partial class EngineIntegrityVerifier
{
    public static async Task<EngineIntegrityResult> VerifyAsync(
        string engineDirectory,
        EngineManifest manifest,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(engineDirectory);
        ArgumentNullException.ThrowIfNull(manifest);

        if (!IsSupportedManifest(manifest))
        {
            return EngineIntegrityResult.Failure("Engine.Incompatible");
        }

        string canonicalDirectory = Path.GetFullPath(engineDirectory);
        string executable = Path.GetFullPath(
            Path.Combine(canonicalDirectory, manifest.Executable));
        if (!PathConfinement.IsWithinRoot(canonicalDirectory, executable))
        {
            return EngineIntegrityResult.Failure("Engine.Incompatible");
        }

        if (!File.Exists(executable))
        {
            return EngineIntegrityResult.Failure("Engine.Missing");
        }

        try
        {
            await using FileStream stream = new(
                executable,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);
            byte[] actualHash = await SHA256.HashDataAsync(stream, cancellationToken);
            byte[] expectedHash = Convert.FromHexString(manifest.ExecutableSha256);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash)
                ? EngineIntegrityResult.Valid
                : EngineIntegrityResult.Failure("Engine.ChecksumMismatch");
        }
        catch (UnauthorizedAccessException)
        {
            return EngineIntegrityResult.Failure("Engine.Missing");
        }
        catch (IOException)
        {
            return EngineIntegrityResult.Failure("Engine.Missing");
        }
    }

    private static bool IsSupportedManifest(EngineManifest manifest)
    {
        return manifest.SchemaVersion == 1 &&
            string.Equals(manifest.EngineVersion, "3.2.2", StringComparison.Ordinal) &&
            string.Equals(manifest.Executable, "hfs.exe", StringComparison.OrdinalIgnoreCase) &&
            Sha256Pattern().IsMatch(manifest.ExecutableSha256) &&
            Sha256Pattern().IsMatch(manifest.ArchiveSha256) &&
            Uri.TryCreate(manifest.ReleaseUrl, UriKind.Absolute, out Uri? releaseUri) &&
            string.Equals(releaseUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex("^[a-fA-F0-9]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Sha256Pattern();
}
