using OpenFolder.Core.Files;

namespace OpenFolder.Core.Tests.Files;

[TestClass]
public sealed class CopyFaultTests
{
    private string testRoot = null!;
    private string source = null!;

    [TestInitialize]
    public async Task Initialize()
    {
        string root = Path.Combine(Path.GetTempPath(), "OpenFolder.Tests", Guid.NewGuid().ToString("N"));
        testRoot = Path.Combine(root, "Shared");
        source = Path.Combine(root, "source.bin");
        Directory.CreateDirectory(testRoot);
        await File.WriteAllBytesAsync(source, new byte[32]);
    }

    [TestCleanup]
    public void Cleanup()
    {
        string? root = Path.GetDirectoryName(testRoot);
        if (root is not null && Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task CopyAsyncRemovesPartialFileAfterStorageFailure()
    {
        static async Task FailAfterPartialWrite(
            Stream input,
            Stream output,
            IProgress<long>? progress,
            CancellationToken cancellationToken)
        {
            await output.WriteAsync(new byte[8], cancellationToken);
            progress?.Report(8);
            throw new IOException("Synthetic storage failure.");
        }

        var service = new FileCopyService(testRoot, FailAfterPartialWrite);

        CopyResult result = await service.CopyAsync(source, "");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.StorageFull", result.ErrorCode);
        Assert.AreEqual(CopyOperationState.Failed, result.Operation.State);
        Assert.IsFalse(File.Exists(Path.Combine(testRoot, "source.bin")));
        Assert.IsEmpty(Directory.EnumerateFileSystemEntries(testRoot));
        Assert.IsTrue(File.Exists(source));
    }

    [TestMethod]
    public async Task CopyAsyncRemovesPartialFileWhenCancelled()
    {
        static async Task WaitForCancellation(
            Stream input,
            Stream output,
            IProgress<long>? progress,
            CancellationToken cancellationToken)
        {
            await output.WriteAsync(new byte[8], cancellationToken);
            progress?.Report(8);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        using var cancellation = new CancellationTokenSource();
        var service = new FileCopyService(testRoot, WaitForCancellation);
        Task<CopyResult> copy = service.CopyAsync(
            source,
            "",
            CopyConflictPolicy.Cancel,
            cancellationToken: cancellation.Token);
        cancellation.Cancel();

        CopyResult result = await copy;

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.Cancelled", result.ErrorCode);
        Assert.AreEqual(CopyOperationState.Cancelled, result.Operation.State);
        Assert.IsEmpty(Directory.EnumerateFileSystemEntries(testRoot));
        Assert.IsTrue(File.Exists(source));
    }
}
