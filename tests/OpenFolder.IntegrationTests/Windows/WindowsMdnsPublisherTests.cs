using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Networking;

namespace OpenFolder.IntegrationTests.Windows;

[TestClass]
public sealed class WindowsMdnsPublisherTests
{
    [TestMethod]
    public async Task PublishAsyncReturnsUnavailableWithoutApprovedInterfaces()
    {
        await using var publisher = new WindowsMdnsPublisher();

        MdnsPublishResult result = await publisher.PublishAsync(
            "clase",
            8080,
            Array.Empty<NetworkCandidate>());

        Assert.AreEqual(MdnsPublishStatus.Unavailable, result.Status);
        Assert.IsNull(result.AliasAddress);
    }

    [TestMethod]
    public async Task PublishAsyncRegistersAndRemovesAliasOnApprovedWindowsInterfaces()
    {
        using var inventory = new WindowsNetworkInventory();
        IReadOnlyList<NetworkCandidate> approved =
            NetworkSelection.SelectApproved(inventory.GetSnapshot());
        if (approved.Count == 0)
        {
            Assert.Inconclusive("No hay una interfaz privada aprobada para probar mDNS.");
            return;
        }

        string alias = $"clase-{Guid.NewGuid():N}"[..24];
        await using var publisher = new WindowsMdnsPublisher();

        MdnsPublishResult result = await publisher.PublishAsync(
            alias,
            8080,
            approved);

        Assert.AreEqual(MdnsPublishStatus.Published, result.Status);
        Assert.AreEqual(new Uri($"http://{alias}.local:8080/"), result.AliasAddress);
        Assert.IsTrue(publisher.IsPublished);

        await publisher.UnpublishAsync();
        Assert.IsFalse(publisher.IsPublished);
    }
}
