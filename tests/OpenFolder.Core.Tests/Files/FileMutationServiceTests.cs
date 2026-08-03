using OpenFolder.Core.Files;

namespace OpenFolder.Core.Tests.Files;

[TestClass]
public sealed class FileMutationServiceTests
{
    private string testRoot = null!;

    [TestInitialize]
    public void Initialize()
    {
        testRoot = Path.Combine(Path.GetTempPath(), "OpenFolder.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testRoot);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(testRoot))
        {
            Directory.Delete(testRoot, recursive: true);
        }
    }

    [TestMethod]
    public async Task RenameAsyncRenamesWithoutReplacingExistingItem()
    {
        string source = Path.Combine(testRoot, "anterior.txt");
        await File.WriteAllTextAsync(source, "contenido");
        var service = new FileMutationService(testRoot, new RecordingRecycleBin());

        FileMutationResult result = await service.RenameAsync("anterior.txt", "nuevo.txt");

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(File.Exists(source));
        Assert.AreEqual(
            "contenido",
            await File.ReadAllTextAsync(Path.Combine(testRoot, "nuevo.txt")));
    }

    [TestMethod]
    public async Task RenameAsyncReturnsConflictAndPreservesBothItems()
    {
        await File.WriteAllTextAsync(Path.Combine(testRoot, "uno.txt"), "uno");
        await File.WriteAllTextAsync(Path.Combine(testRoot, "dos.txt"), "dos");
        var service = new FileMutationService(testRoot, new RecordingRecycleBin());

        FileMutationResult result = await service.RenameAsync("uno.txt", "dos.txt");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.NameConflict", result.ErrorCode);
        Assert.AreEqual("uno", await File.ReadAllTextAsync(Path.Combine(testRoot, "uno.txt")));
        Assert.AreEqual("dos", await File.ReadAllTextAsync(Path.Combine(testRoot, "dos.txt")));
    }

    [TestMethod]
    [DataRow("../escape.txt")]
    [DataRow("CON")]
    [DataRow("carpeta/nombre.txt")]
    public async Task RenameAsyncRejectsInvalidNewName(string newName)
    {
        await File.WriteAllTextAsync(Path.Combine(testRoot, "origen.txt"), "contenido");
        var service = new FileMutationService(testRoot, new RecordingRecycleBin());

        FileMutationResult result = await service.RenameAsync("origen.txt", newName);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.InvalidName", result.ErrorCode);
        Assert.IsTrue(File.Exists(Path.Combine(testRoot, "origen.txt")));
    }

    [TestMethod]
    public async Task DeleteAsyncRequiresExplicitConfirmation()
    {
        string file = Path.Combine(testRoot, "guia.txt");
        await File.WriteAllTextAsync(file, "contenido");
        var recycleBin = new RecordingRecycleBin();
        var service = new FileMutationService(testRoot, recycleBin);

        FileMutationResult result = await service.DeleteAsync("guia.txt", confirmed: false);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.Cancelled", result.ErrorCode);
        Assert.IsNull(recycleBin.LastPath);
        Assert.IsTrue(File.Exists(file));
    }

    [TestMethod]
    public async Task DeleteAsyncUsesRecycleBinWithCanonicalConfinedPath()
    {
        string file = Path.Combine(testRoot, "guia.txt");
        await File.WriteAllTextAsync(file, "contenido");
        var recycleBin = new RecordingRecycleBin();
        var service = new FileMutationService(testRoot, recycleBin);

        FileMutationResult result = await service.DeleteAsync("guia.txt", confirmed: true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(file, recycleBin.LastPath);
    }

    [TestMethod]
    public async Task DeleteAsyncPreservesItemWhenRecycleBinFails()
    {
        string file = Path.Combine(testRoot, "guia.txt");
        await File.WriteAllTextAsync(file, "contenido");
        var recycleBin = new RecordingRecycleBin { Result = false };
        var service = new FileMutationService(testRoot, recycleBin);

        FileMutationResult result = await service.DeleteAsync("guia.txt", confirmed: true);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.RecycleUnavailable", result.ErrorCode);
        Assert.IsTrue(File.Exists(file));
    }

    private sealed class RecordingRecycleBin : IRecycleBin
    {
        public bool Result { get; init; } = true;

        public string? LastPath { get; private set; }

        public Task<bool> RecycleAsync(
            string fullPath,
            CancellationToken cancellationToken = default)
        {
            LastPath = fullPath;
            return Task.FromResult(Result);
        }
    }
}
