using System.Security.Cryptography;
using OpenFolder.Core.Engine;

namespace OpenFolder.Core.Tests.Engine;

[TestClass]
public sealed class EngineManifestTests
{
    [TestMethod]
    public async Task RepositoryManifestPinsOfficialHfsVersionAndChecksum()
    {
        string repositoryRoot = FindRepositoryRoot();
        string engineDirectory = Path.Combine(repositoryRoot, "engines", "hfs");
        EngineManifest manifest = await EngineManifest.LoadAsync(
            Path.Combine(engineDirectory, "manifest.json"));
        EngineIntegrityResult result = await EngineIntegrityVerifier.VerifyAsync(
            engineDirectory,
            manifest);

        Assert.IsTrue(result.IsValid);
        Assert.IsNull(result.ErrorCode);
        Assert.AreEqual("3.2.2", manifest.EngineVersion);
        Assert.AreEqual("hfs.exe", manifest.Executable);
        Assert.AreEqual(
            "0eff0eb6719dd35095296b81e8743ff0c016ebc8f86888fd8c0aa03aa9f692b5",
            manifest.ExecutableSha256);
    }

    [TestMethod]
    public async Task VerifyAsyncReturnsMissingWithoutSearchingOtherLocations()
    {
        string directory = CreateTemporaryDirectory();
        var manifest = CreateManifest(new string('0', 64));
        EngineIntegrityResult result =
            await EngineIntegrityVerifier.VerifyAsync(directory, manifest);

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual("Engine.Missing", result.ErrorCode);
    }

    [TestMethod]
    public async Task VerifyAsyncRejectsChecksumMismatch()
    {
        string directory = CreateTemporaryDirectory();
        await File.WriteAllTextAsync(Path.Combine(directory, "hfs.exe"), "altered");
        var manifest = CreateManifest(new string('0', 64));
        EngineIntegrityResult result =
            await EngineIntegrityVerifier.VerifyAsync(directory, manifest);

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual("Engine.ChecksumMismatch", result.ErrorCode);
    }

    [TestMethod]
    public async Task VerifyAsyncAcceptsExactSha256()
    {
        string directory = CreateTemporaryDirectory();
        string executable = Path.Combine(directory, "hfs.exe");
        await File.WriteAllTextAsync(executable, "fixture");
        string sha256 = Convert.ToHexStringLower(
            await SHA256.HashDataAsync(File.OpenRead(executable)));
        var manifest = CreateManifest(sha256);
        EngineIntegrityResult result =
            await EngineIntegrityVerifier.VerifyAsync(directory, manifest);

        Assert.IsTrue(result.IsValid);
        Assert.IsNull(result.ErrorCode);
    }

    private static EngineManifest CreateManifest(string executableSha256)
    {
        return new EngineManifest
        {
            SchemaVersion = 1,
            EngineVersion = "3.2.2",
            Executable = "hfs.exe",
            ExecutableSha256 = executableSha256,
            ArchiveSha256 = new string('1', 64),
            ReleaseUrl = "https://github.com/rejetto/hfs/releases/tag/v3.2.2",
        };
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "OpenFolder.Tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OpenFolder.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        Assert.Fail("No se encontró la raíz del repositorio.");
        return "";
    }
}
