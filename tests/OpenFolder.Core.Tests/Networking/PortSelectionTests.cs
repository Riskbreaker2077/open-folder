using System.Net;
using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Networking;

[TestClass]
public sealed class PortSelectionTests
{
    private static readonly IPAddress[] Addresses =
    [
        IPAddress.Parse("192.168.1.20"),
        IPAddress.Parse("10.0.0.20"),
    ];

    [TestMethod]
    public async Task SelectAsyncKeepsPreferredWhenEveryAddressCanReserveIt()
    {
        var probe = new StubPortProbe((_, _) => true);

        PortSelectionResult result = await PortSelection.SelectAsync(
            8080,
            Addresses,
            probe,
            TimeSpan.FromSeconds(1));

        Assert.IsTrue(result.IsSelected);
        Assert.AreEqual(8080, result.Port);
    }

    [TestMethod]
    public async Task SelectAsyncChoosesFirstFallbackCommonToEveryAddress()
    {
        var probe = new StubPortProbe((address, port) =>
            port == 8082 ||
            (port == 8081 && address.Equals(Addresses[0])));

        PortSelectionResult result = await PortSelection.SelectAsync(
            8080,
            Addresses,
            probe,
            TimeSpan.FromSeconds(1));

        Assert.IsTrue(result.IsSelected);
        Assert.AreEqual(8082, result.Port);
    }

    [TestMethod]
    public async Task SelectAsyncReturnsUnavailableWhenNoAddressIsApproved()
    {
        var probe = new StubPortProbe((_, _) => true);

        PortSelectionResult result = await PortSelection.SelectAsync(
            8080,
            Array.Empty<IPAddress>(),
            probe,
            TimeSpan.FromSeconds(1));

        Assert.IsFalse(result.IsSelected);
        Assert.AreEqual("Network.NoPrivateInterface", result.ErrorCode);
    }

    private sealed class StubPortProbe(Func<IPAddress, int, bool> canReserve)
        : IPortAvailabilityProbe
    {
        public ValueTask<bool> CanReserveAsync(
            IPAddress address,
            int port,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(canReserve(address, port));
        }
    }
}
