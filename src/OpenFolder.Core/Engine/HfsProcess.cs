using System.Diagnostics;

namespace OpenFolder.Core.Engine;

public sealed class HfsProcess : IAsyncDisposable
{
    private readonly Process process;
    private bool disposed;

    private HfsProcess(Process process)
    {
        this.process = process;
        StartedAtUtc = new DateTimeOffset(
            process.StartTime.ToUniversalTime(),
            TimeSpan.Zero);
    }

    public int ProcessId => process.Id;

    public DateTimeOffset StartedAtUtc { get; }

    public bool HasExited => process.HasExited;

    public static HfsProcess Start(
        string executable,
        string workingDirectory,
        string configPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);

        string canonicalExecutable = Path.GetFullPath(executable);
        string canonicalWorkingDirectory = Path.GetFullPath(workingDirectory);
        string canonicalConfigPath = Path.GetFullPath(configPath);
        if (!File.Exists(canonicalExecutable))
        {
            throw new FileNotFoundException("The HFS executable is missing.");
        }

        if (!File.Exists(canonicalConfigPath))
        {
            throw new FileNotFoundException("The HFS configuration is missing.");
        }

        Directory.CreateDirectory(canonicalWorkingDirectory);
        var startInfo = new ProcessStartInfo
        {
            FileName = canonicalExecutable,
            WorkingDirectory = canonicalWorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add("--cwd");
        startInfo.ArgumentList.Add(canonicalWorkingDirectory);
        startInfo.ArgumentList.Add("--config");
        startInfo.ArgumentList.Add(canonicalConfigPath);
        startInfo.ArgumentList.Add("--no-central");
        startInfo.Environment["DISABLE_UPDATE"] = "1";

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };

        if (!process.Start())
        {
            process.Dispose();
            throw new InvalidOperationException("HFS could not be started.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return new HfsProcess(process);
    }

    public async Task StopAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (process.HasExited)
        {
            return;
        }

        try
        {
            await process.StandardInput.WriteLineAsync("quit");
            await process.StandardInput.FlushAsync(cancellationToken);
        }
        catch (Exception exception) when (
            exception is IOException or InvalidOperationException)
        {
            // The process may already be exiting; the bounded wait below decides.
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(cancellationToken);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        try
        {
            await StopAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            process.Dispose();
        }
    }
}
