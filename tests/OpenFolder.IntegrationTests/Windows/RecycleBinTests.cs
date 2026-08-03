using OpenFolder.App.Windows.Files;

namespace OpenFolder.IntegrationTests.Windows;

[TestClass]
public sealed class RecycleBinTests
{
    [TestMethod]
    public async Task RecycleAsyncMovesTemporaryDirectoryToWindowsRecycleBin()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.RecycleTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, "marker.txt"), "Open Folder test");
        var recycleBin = new WindowsRecycleBin();

        bool recycled = await recycleBin.RecycleAsync(directory);

        Assert.IsTrue(recycled);
        Assert.IsFalse(Directory.Exists(directory));
    }
}
