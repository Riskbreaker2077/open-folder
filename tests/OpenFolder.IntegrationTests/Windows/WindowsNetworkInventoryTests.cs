using System.Net.Sockets;
using OpenFolder.App.Windows.Networking;
using OpenFolder.Core.Networking;

namespace OpenFolder.IntegrationTests.Windows;

[TestClass]
public sealed class WindowsNetworkInventoryTests
{
    [TestMethod]
    public void GetSnapshotReturnsDeterministicIpv4CandidatesWithoutChangingProfiles()
    {
        using var inventory = new WindowsNetworkInventory();

        IReadOnlyList<NetworkCandidate> first = inventory.GetSnapshot();
        IReadOnlyList<NetworkCandidate> second = inventory.GetSnapshot();

        CollectionAssert.AreEqual(first.ToArray(), second.ToArray());
        Assert.AreEqual(
            first.Count,
            first.Select(candidate => (candidate.InterfaceId, candidate.Address)).Distinct().Count());
        foreach (NetworkCandidate candidate in first)
        {
            Assert.AreEqual(AddressFamily.InterNetwork, candidate.Address.AddressFamily);
            Assert.IsFalse(string.IsNullOrWhiteSpace(candidate.InterfaceId));
            Assert.IsGreaterThan(0, candidate.InterfaceIndex);
            Assert.IsGreaterThanOrEqualTo(0, candidate.Metric);
        }

        IReadOnlyList<NetworkCandidate> approved =
            NetworkSelection.SelectApproved(first);
        Assert.IsTrue(approved.All(candidate =>
            candidate.Profile == NetworkProfile.Private &&
            candidate.Kind == NetworkInterfaceKind.Physical &&
            candidate.HasGateway));
    }
}
