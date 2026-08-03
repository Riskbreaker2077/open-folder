using OpenFolder.Core.Files;

namespace OpenFolder.Core.Tests.Files;

[TestClass]
public sealed class PathConfinementTests
{
    private string testRoot = null!;

    [TestInitialize]
    public void Initialize()
    {
        testRoot = Path.Combine(Path.GetTempPath(), "OpenFolder.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testRoot);
        Directory.CreateDirectory(Path.Combine(testRoot, "Material"));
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
    [DataRow(@"..\secret.txt")]
    [DataRow(@"Material\..\..\secret.txt")]
    [DataRow(@"C:\Windows\win.ini")]
    [DataRow(@"\\server\share\file.txt")]
    [DataRow(@"\\?\C:\Windows\win.ini")]
    [DataRow(@"\\.\C:\Windows\win.ini")]
    [DataRow(@"\??\C:\Windows\win.ini")]
    public void ResolveRejectsRootedDeviceAndTraversalPaths(string relativePath)
    {
        PathValidationResult result = PathConfinement.Resolve(testRoot, relativePath);

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual("Files.OutsideRoot", result.ErrorCode);
        Assert.IsNull(result.FullPath);
    }

    [TestMethod]
    [DataRow("CON")]
    [DataRow("con.txt")]
    [DataRow("PRN")]
    [DataRow("AUX.")]
    [DataRow("NUL ")]
    [DataRow("COM1")]
    [DataRow("LPT9.pdf")]
    [DataRow("bad<name>.txt")]
    public void ResolveRejectsReservedAndInvalidNames(string name)
    {
        PathValidationResult result = PathConfinement.Resolve(testRoot, name);

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual("Files.InvalidName", result.ErrorCode);
    }

    [TestMethod]
    public void ResolveAcceptsCanonicalChildInsideRoot()
    {
        string expected = Path.Combine(testRoot, "Material", "guia.pdf");

        PathValidationResult result = PathConfinement.Resolve(
            testRoot,
            @"Material\guia.pdf");

        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(expected, result.FullPath);
        Assert.IsNull(result.ErrorCode);
    }

    [TestMethod]
    public void IsWithinRootDoesNotTrustMisleadingPrefix()
    {
        string sibling = $"{testRoot}-backup";

        Assert.IsFalse(PathConfinement.IsWithinRoot(testRoot, sibling));
    }

    [TestMethod]
    public void ResolveRejectsSymbolicLinkAncestor()
    {
        string external = Path.Combine(Path.GetDirectoryName(testRoot)!, Guid.NewGuid().ToString("N"));
        string link = Path.Combine(testRoot, "ExternalLink");
        Directory.CreateDirectory(external);

        try
        {
            try
            {
                Directory.CreateSymbolicLink(link, external);
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
            {
                Assert.Inconclusive("El entorno no permite crear enlaces simbólicos.");
                return;
            }

            PathValidationResult result = PathConfinement.Resolve(
                testRoot,
                @"ExternalLink\secret.txt");

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("Files.ReparsePoint", result.ErrorCode);
        }
        finally
        {
            if (Directory.Exists(link))
            {
                Directory.Delete(link);
            }

            if (Directory.Exists(external))
            {
                Directory.Delete(external);
            }
        }
    }

    [TestMethod]
    public void RecursiveCopyDetectsSameFolderAndDescendant()
    {
        string source = Path.Combine(testRoot, "Material");

        Assert.IsTrue(PathConfinement.IsRecursiveCopy(source, source));
        Assert.IsTrue(
            PathConfinement.IsRecursiveCopy(source, Path.Combine(source, "Copias")));
        Assert.IsFalse(
            PathConfinement.IsRecursiveCopy(source, Path.Combine(testRoot, "Otro")));
    }
}
