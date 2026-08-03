using System.Net;
using OpenFolder.Core.Engine;

namespace OpenFolder.Core.Tests.Engine;

[TestClass]
public sealed class EngineLeaseTests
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
    public async Task StoreRoundTripsCanonicalLeaseAndDeletesIt()
    {
        string leasePath = Path.Combine(testRoot, "runtime", "engine-lease.json");
        var store = new EngineLeaseStore(leasePath);
        EngineLease expected = CreateLease(Environment.ProcessId);

        await store.SaveAsync(expected);
        EngineLease? loaded = await store.LoadAsync();

        Assert.IsNotNull(loaded);
        Assert.AreEqual(expected.SchemaVersion, loaded.SchemaVersion);
        Assert.AreEqual(expected.AppInstanceId, loaded.AppInstanceId);
        Assert.AreEqual(expected.EngineSha256, loaded.EngineSha256);
        CollectionAssert.AreEqual(expected.Members.ToArray(), loaded.Members.ToArray());
        Assert.IsTrue(File.Exists(leasePath));

        await store.DeleteAsync();

        Assert.IsFalse(File.Exists(leasePath));
        Assert.IsNull(await store.LoadAsync());
    }

    [TestMethod]
    public async Task RecoverAsyncFailsClosedWhenOwnershipDoesNotMatch()
    {
        using System.Diagnostics.Process current =
            System.Diagnostics.Process.GetCurrentProcess();
        EngineLease lease = CreateLease(current.Id) with
        {
            Members =
            [
                CreateLease(current.Id).Members[0] with
                {
                    ProcessStartedAtUtc = DateTimeOffset.UnixEpoch,
                    ExecutablePath = Path.Combine(testRoot, "not-the-process.exe"),
                },
            ],
        };

        OrphanRecoveryResult result = await OrphanRecovery.RecoverAsync(
            lease,
            testRoot);

        Assert.AreEqual(OrphanRecoveryStatus.OwnershipUnverified, result.Status);
        Assert.AreEqual("Engine.OwnershipUnverified", result.ErrorCode);
        Assert.IsFalse(current.HasExited);
    }

    private EngineLease CreateLease(int processId)
    {
        return new EngineLease
        {
            SchemaVersion = 1,
            AppInstanceId = Guid.NewGuid(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            EngineVersion = "3.2.2",
            EngineSha256 = new string('a', 64),
            ExternalPort = 8080,
            Members =
            [
                new EngineMember
                {
                    ProcessId = processId,
                    ProcessStartedAtUtc = DateTimeOffset.UtcNow,
                    ExecutablePath = Path.Combine(testRoot, "hfs.exe"),
                    InterfaceId = "fixture",
                    ListenAddress = IPAddress.Loopback.ToString(),
                    WorkingDirectory = Path.Combine(testRoot, "instances", "fixture"),
                },
            ],
        };
    }
}
