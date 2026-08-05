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
            Environment.MachineName,
            8080,
            Array.Empty<NetworkCandidate>());

        Assert.AreEqual(MdnsPublishStatus.Unavailable, result.Status);
        Assert.IsNull(result.HostAddress);
    }

    [TestMethod]
    public async Task PublishAsyncRejectsInvalidComputerName()
    {
        await using var publisher = new WindowsMdnsPublisher();

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => publisher.PublishAsync(
                "-starts-with-hyphen",
                8080,
                Array.Empty<NetworkCandidate>()));

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => publisher.PublishAsync(
                "with spaces",
                8080,
                Array.Empty<NetworkCandidate>()));
    }

    [TestMethod]
    public async Task PublishAsyncRegistersAndRemovesHostOnApprovedWindowsInterfaces()
    {
        using var inventory = new WindowsNetworkInventory();
        IReadOnlyList<NetworkCandidate> approved =
            NetworkSelection.SelectApproved(inventory.GetSnapshot());
        if (approved.Count == 0)
        {
            Assert.Inconclusive("No hay una interfaz privada aprobada para probar mDNS.");
            return;
        }

        string computerName = $"test-{Guid.NewGuid():N}"[..18];
        await using var publisher = new WindowsMdnsPublisher();

        MdnsPublishResult result = await publisher.PublishAsync(
            computerName,
            8080,
            approved);

        Assert.AreEqual(MdnsPublishStatus.Published, result.Status);
        Assert.AreEqual(
            new Uri($"http://{computerName}.local:8080/"),
            result.HostAddress);
        Assert.IsTrue(publisher.IsPublished);

        await publisher.UnpublishAsync();
        Assert.IsFalse(publisher.IsPublished);
    }
}
