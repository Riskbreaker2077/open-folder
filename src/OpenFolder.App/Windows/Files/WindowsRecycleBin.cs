using System.IO;
using Microsoft.VisualBasic.FileIO;
using OpenFolder.Core.Files;

namespace OpenFolder.App.Windows.Files;

public sealed class WindowsRecycleBin : IRecycleBin
{
    public Task<bool> RecycleAsync(
        string fullPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        return Task.Run(
            () => Recycle(fullPath, cancellationToken),
            cancellationToken);
    }

    private static bool Recycle(string fullPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            if (Directory.Exists(fullPath))
            {
                FileSystem.DeleteDirectory(
                    fullPath,
                    UIOption.OnlyErrorDialogs,
                    RecycleOption.SendToRecycleBin,
                    UICancelOption.DoNothing);
            }
            else if (File.Exists(fullPath))
            {
                FileSystem.DeleteFile(
                    fullPath,
                    UIOption.OnlyErrorDialogs,
                    RecycleOption.SendToRecycleBin,
                    UICancelOption.DoNothing);
            }
            else
            {
                return false;
            }

            return !File.Exists(fullPath) && !Directory.Exists(fullPath);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return false;
        }
    }
}
