using OpenFolder.Core.Files;

namespace OpenFolder.Core.Tests.Files;

[TestClass]
public sealed class CopyOperationTests
{
    private string testRoot = null!;
    private string sourceRoot = null!;

    [TestInitialize]
    public void Initialize()
    {
        string root = Path.Combine(Path.GetTempPath(), "OpenFolder.Tests", Guid.NewGuid().ToString("N"));
        testRoot = Path.Combine(root, "Shared");
        sourceRoot = Path.Combine(root, "Sources");
        Directory.CreateDirectory(testRoot);
        Directory.CreateDirectory(sourceRoot);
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
    public async Task CopyAsyncCopiesFileAndKeepsOriginal()
    {
        string source = Path.Combine(sourceRoot, "guia.txt");
        await File.WriteAllTextAsync(source, "contenido");
        var service = new FileCopyService(testRoot);

        CopyResult result = await service.CopyAsync(source, "", CopyConflictPolicy.Cancel);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("guia.txt", result.DestinationRelativePath);
        Assert.AreEqual(CopyOperationState.Completed, result.Operation.State);
        Assert.AreEqual("contenido", await File.ReadAllTextAsync(source));
        Assert.AreEqual(
            "contenido",
            await File.ReadAllTextAsync(Path.Combine(testRoot, "guia.txt")));
    }

    [TestMethod]
    public async Task CopyAsyncCancelsByDefaultOnNameConflict()
    {
        string source = Path.Combine(sourceRoot, "guia.txt");
        string destination = Path.Combine(testRoot, "guia.txt");
        await File.WriteAllTextAsync(source, "nuevo");
        await File.WriteAllTextAsync(destination, "anterior");
        var service = new FileCopyService(testRoot);

        CopyResult result = await service.CopyAsync(source, "");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.Cancelled", result.ErrorCode);
        Assert.AreEqual("anterior", await File.ReadAllTextAsync(destination));
    }

    [TestMethod]
    public async Task CopyAsyncKeepsBothWithStableWindowsName()
    {
        string source = Path.Combine(sourceRoot, "guia.txt");
        await File.WriteAllTextAsync(source, "nuevo");
        await File.WriteAllTextAsync(Path.Combine(testRoot, "guia.txt"), "anterior");
        var service = new FileCopyService(testRoot);

        CopyResult result = await service.CopyAsync(
            source,
            "",
            CopyConflictPolicy.KeepBoth);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("guia (2).txt", result.DestinationRelativePath);
        Assert.AreEqual(
            "nuevo",
            await File.ReadAllTextAsync(Path.Combine(testRoot, "guia (2).txt")));
    }

    [TestMethod]
    public async Task CopyAsyncReplacesOnlyAfterNewContentIsComplete()
    {
        string source = Path.Combine(sourceRoot, "guia.txt");
        string destination = Path.Combine(testRoot, "guia.txt");
        await File.WriteAllTextAsync(source, "nuevo");
        await File.WriteAllTextAsync(destination, "anterior");
        var service = new FileCopyService(testRoot);

        CopyResult result = await service.CopyAsync(
            source,
            "",
            CopyConflictPolicy.Replace);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("nuevo", await File.ReadAllTextAsync(destination));
        Assert.IsFalse(
            Directory.EnumerateFileSystemEntries(testRoot)
                .Any(path => Path.GetFileName(path).StartsWith(".openfolder-", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task CopyAsyncRejectsCopyingFolderIntoItsDescendant()
    {
        string source = Path.Combine(testRoot, "Material");
        string child = Path.Combine(source, "Copias");
        Directory.CreateDirectory(child);
        var service = new FileCopyService(testRoot);

        CopyResult result = await service.CopyAsync(
            source,
            @"Material\Copias",
            CopyConflictPolicy.Cancel);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.RecursiveCopy", result.ErrorCode);
        Assert.IsEmpty(Directory.EnumerateFileSystemEntries(child));
    }
}
