using System.Net;
using System.Text.Json;
using OpenFolder.Core.Engine;

namespace OpenFolder.Core.Tests.Engine;

[TestClass]
public sealed class HfsConfigWriterTests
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
    public async Task WriteAsyncProducesDeterministicReadOnlyHfsConfiguration()
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        string workingDirectory = Path.Combine(testRoot, "Runtime");
        Directory.CreateDirectory(sharedFolder);
        HfsConfig config = HfsConfig.Create(
            sharedFolder,
            IPAddress.Parse("192.168.1.25"),
            8080);

        string firstPath = await HfsConfigWriter.WriteAsync(workingDirectory, config);
        string first = await File.ReadAllTextAsync(firstPath);
        string secondPath = await HfsConfigWriter.WriteAsync(workingDirectory, config);
        string second = await File.ReadAllTextAsync(secondPath);

        Assert.AreEqual(firstPath, secondPath);
        Assert.AreEqual(first, second);
        Assert.AreEqual(Path.Combine(workingDirectory, "config.yaml"), firstPath);

        using JsonDocument document = JsonDocument.Parse(first);
        JsonElement root = document.RootElement;
        Assert.AreEqual(8080, root.GetProperty("port").GetInt32());
        Assert.AreEqual("192.168.1.25", root.GetProperty("listen_interface").GetString());
        Assert.IsFalse(root.GetProperty("open_browser_at_start").GetBoolean());
        Assert.IsFalse(root.GetProperty("localhost_admin").GetBoolean());
        Assert.IsFalse(root.GetProperty("track_ips").GetBoolean());
        Assert.IsEmpty(root.GetProperty("enable_plugins").EnumerateArray());

        JsonElement vfs = root.GetProperty("vfs");
        Assert.AreEqual(sharedFolder, vfs.GetProperty("source").GetString());
        Assert.IsTrue(vfs.GetProperty("can_read").GetBoolean());
        Assert.IsTrue(vfs.GetProperty("can_list").GetBoolean());
        Assert.IsFalse(vfs.GetProperty("can_upload").GetBoolean());
        Assert.IsFalse(vfs.GetProperty("can_delete").GetBoolean());
        Assert.IsFalse(vfs.GetProperty("can_archive").GetBoolean());

        string[] forbidden =
        [
            "accounts",
            "password",
            "https",
            "dynamic_dns",
            "admin_net",
        ];
        foreach (string property in forbidden)
        {
            Assert.IsFalse(root.TryGetProperty(property, out _));
        }
    }

    [TestMethod]
    public void CreateRejectsLoopbackOutsideDiagnosticMode()
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);

        Assert.Throws<ArgumentException>(
            () => HfsConfig.Create(sharedFolder, IPAddress.Loopback, 8080));
    }

    [TestMethod]
    public void CreateAllowsLoopbackOnlyInDiagnosticMode()
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);

        HfsConfig config = HfsConfig.Create(
            sharedFolder,
            IPAddress.Loopback,
            8080,
            diagnosticMode: true);

        Assert.AreEqual("127.0.0.1", config.ListenInterface);
    }

    [TestMethod]
    [DataRow(1023)]
    [DataRow(65536)]
    public void CreateRejectsInvalidPort(int port)
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => HfsConfig.Create(
                sharedFolder,
                IPAddress.Parse("192.168.1.25"),
                port));
    }

    [TestMethod]
    public void CreateRejectsMissingOrNonLocalRoot()
    {
        string missing = Path.Combine(testRoot, "Missing");

        Assert.Throws<ArgumentException>(
            () => HfsConfig.Create(
                missing,
                IPAddress.Parse("192.168.1.25"),
                8080));
        Assert.Throws<ArgumentException>(
            () => HfsConfig.Create(
                @"\\server\share",
                IPAddress.Parse("192.168.1.25"),
                8080));
    }
}
