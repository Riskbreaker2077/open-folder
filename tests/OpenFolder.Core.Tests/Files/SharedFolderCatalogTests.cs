using OpenFolder.Core.Files;

namespace OpenFolder.Core.Tests.Files;

[TestClass]
public sealed class SharedFolderCatalogTests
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
    public async Task ListAsyncProjectsFilesAndDirectoriesWithoutAbsolutePaths()
    {
        string folder = Path.Combine(testRoot, "Guias");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(testRoot, "bienvenida.txt"), "hola");
        var catalog = new SharedFolderCatalog(testRoot);

        CatalogReadResult result = await catalog.ListAsync("");

        Assert.IsTrue(result.IsSuccess);
        Assert.HasCount(2, result.Items);
        FileItem directory = result.Items.Single(item => item.Name == "Guias");
        FileItem file = result.Items.Single(item => item.Name == "bienvenida.txt");
        Assert.AreEqual(FileItemKind.Directory, directory.Kind);
        Assert.IsNull(directory.Size);
        Assert.AreEqual("Guias", directory.RelativePath);
        Assert.AreEqual(FileItemKind.File, file.Kind);
        Assert.AreEqual(4L, file.Size);
        Assert.AreEqual("bienvenida.txt", file.RelativePath);
        Assert.IsFalse(Path.IsPathRooted(file.RelativePath));
    }

    [TestMethod]
    public async Task ListAsyncRejectsDirectoryOutsideRoot()
    {
        var catalog = new SharedFolderCatalog(testRoot);

        CatalogReadResult result = await catalog.ListAsync("..");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Files.OutsideRoot", result.ErrorCode);
        Assert.IsEmpty(result.Items);
    }

    [TestMethod]
    public async Task CreateDirectoryAsyncCreatesOnlyOneValidatedChild()
    {
        Directory.CreateDirectory(Path.Combine(testRoot, "Cursos"));
        var catalog = new SharedFolderCatalog(testRoot);

        CreateDirectoryResult result = await catalog.CreateDirectoryAsync(
            "Cursos",
            "Sexto A");

        Assert.IsTrue(result.IsCreated);
        Assert.IsNotNull(result.Item);
        Assert.AreEqual(@"Cursos\Sexto A", result.Item.RelativePath);
        Assert.AreEqual(FileItemKind.Directory, result.Item.Kind);
        Assert.IsTrue(Directory.Exists(Path.Combine(testRoot, "Cursos", "Sexto A")));
    }

    [TestMethod]
    public async Task CreateDirectoryAsyncRejectsConflictWithoutReplacing()
    {
        string existing = Path.Combine(testRoot, "Material");
        Directory.CreateDirectory(existing);
        var catalog = new SharedFolderCatalog(testRoot);

        CreateDirectoryResult result = await catalog.CreateDirectoryAsync("", "Material");

        Assert.IsFalse(result.IsCreated);
        Assert.AreEqual("Files.NameConflict", result.ErrorCode);
        Assert.IsTrue(Directory.Exists(existing));
    }

    [TestMethod]
    [DataRow("../Escape")]
    [DataRow("CON")]
    [DataRow("dos/niveles")]
    [DataRow("nombre.")]
    public async Task CreateDirectoryAsyncRejectsInvalidName(string name)
    {
        var catalog = new SharedFolderCatalog(testRoot);

        CreateDirectoryResult result = await catalog.CreateDirectoryAsync("", name);

        Assert.IsFalse(result.IsCreated);
        Assert.AreEqual("Files.InvalidName", result.ErrorCode);
    }

    [TestMethod]
    public async Task ListAsyncHandlesOneThousandItemsOffTheCallingThread()
    {
        for (int index = 0; index < 1000; index++)
        {
            await File.WriteAllTextAsync(
                Path.Combine(testRoot, $"archivo-{index:D4}.txt"),
                "");
        }

        var catalog = new SharedFolderCatalog(testRoot);

        CatalogReadResult result = await catalog.ListAsync("");

        Assert.IsTrue(result.IsSuccess);
        Assert.HasCount(1000, result.Items);
    }
}
