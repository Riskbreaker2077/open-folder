using System.Diagnostics;
using System.Security.Cryptography;
using OpenFolder.Core.Files;

namespace OpenFolder.Core.Engine;

public enum OrphanRecoveryStatus
{
    NoOrphan,
    Recovered,
    OwnershipUnverified,
}

public sealed record OrphanRecoveryResult(
    OrphanRecoveryStatus Status,
    string? ErrorCode = null);

public static class OrphanRecovery
{
    public static async Task<OrphanRecoveryResult> RecoverAsync(
        EngineLease lease,
        string enginePackageRoot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lease);
        ArgumentException.ThrowIfNullOrWhiteSpace(enginePackageRoot);

        if (lease.SchemaVersion != 1 ||
            !string.Equals(lease.EngineVersion, "3.2.2", StringComparison.Ordinal) ||
            lease.EngineSha256 is not { Length: 64 })
        {
            return Unverified();
        }

        string packageRoot = Path.GetFullPath(enginePackageRoot);
        var ownedProcesses = new List<Process>();
        try
        {
            foreach (EngineMember member in lease.Members)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Process? process = TryGetProcess(member.ProcessId);
                if (process is null)
                {
                    continue;
                }

                if (!await VerifyOwnershipAsync(
                    process,
                    member,
                    packageRoot,
                    lease.EngineSha256,
                    cancellationToken))
                {
                    process.Dispose();
                    return Unverified();
                }

                ownedProcesses.Add(process);
            }

            if (ownedProcesses.Count == 0)
            {
                return new OrphanRecoveryResult(OrphanRecoveryStatus.NoOrphan);
            }

            foreach (Process process in ownedProcesses)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }

            foreach (Process process in ownedProcesses)
            {
                if (!process.HasExited)
                {
                    await process.WaitForExitAsync(cancellationToken);
                }
            }

            return new OrphanRecoveryResult(OrphanRecoveryStatus.Recovered);
        }
        finally
        {
            foreach (Process process in ownedProcesses)
            {
                process.Dispose();
            }
        }
    }

    private static async Task<bool> VerifyOwnershipAsync(
        Process process,
        EngineMember member,
        string packageRoot,
        string expectedSha256,
        CancellationToken cancellationToken)
    {
        try
        {
            string actualExecutable = Path.GetFullPath(process.MainModule!.FileName);
            string expectedExecutable = Path.GetFullPath(member.ExecutablePath);
            DateTimeOffset actualStart =
                new(process.StartTime.ToUniversalTime(), TimeSpan.Zero);
            if (!PathConfinement.IsWithinRoot(packageRoot, actualExecutable) ||
                !string.Equals(
                    actualExecutable,
                    expectedExecutable,
                    StringComparison.OrdinalIgnoreCase) ||
                actualStart != member.ProcessStartedAtUtc)
            {
                return false;
            }

            await using FileStream stream = new(
                actualExecutable,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);
            byte[] actualHash = await SHA256.HashDataAsync(stream, cancellationToken);
            byte[] expectedHash = Convert.FromHexString(expectedSha256);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (Exception exception) when (
            exception is InvalidOperationException or System.ComponentModel.Win32Exception or
            IOException or UnauthorizedAccessException or FormatException)
        {
            return false;
        }
    }

    private static Process? TryGetProcess(int processId)
    {
        try
        {
            Process process = Process.GetProcessById(processId);
            if (process.HasExited)
            {
                process.Dispose();
                return null;
            }

            return process;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static OrphanRecoveryResult Unverified()
    {
        return new OrphanRecoveryResult(
            OrphanRecoveryStatus.OwnershipUnverified,
            EngineFailureCode.OwnershipUnverified);
    }
}
