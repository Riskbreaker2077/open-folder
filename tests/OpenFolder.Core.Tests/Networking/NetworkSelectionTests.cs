using System.Net;
using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Networking;

[TestClass]
public sealed class NetworkSelectionTests
{
    private static readonly string[] ExpectedAddressOrder =
    [
        "192.168.1.10",
        "192.168.1.20",
        "192.168.1.40",
        "192.168.1.30",
    ];

    [TestMethod]
    public void SelectApprovedRejectsEveryUnsafeInterfaceKind()
    {
        NetworkCandidate valid = Candidate("192.168.1.20");
        NetworkCandidate[] candidates =
        [
            valid,
            Candidate("8.8.8.8") with { InterfaceId = "public-ip" },
            Candidate("169.254.10.20") with { InterfaceId = "apipa" },
            Candidate("10.0.0.2") with { InterfaceId = "unknown-profile", Profile = NetworkProfile.Unknown },
            Candidate("172.16.0.2") with { InterfaceId = "down", IsUp = false },
            Candidate("172.31.255.254") with { InterfaceId = "no-gateway", HasGateway = false },
            Candidate("10.1.1.2") with { InterfaceId = "loopback", Kind = NetworkInterfaceKind.Loopback },
            Candidate("10.1.1.3") with { InterfaceId = "tunnel", Kind = NetworkInterfaceKind.Tunnel },
            Candidate("10.1.1.4") with { InterfaceId = "virtual", Kind = NetworkInterfaceKind.Virtual },
        ];

        IReadOnlyList<NetworkCandidate> selected =
            NetworkSelection.SelectApproved(candidates);

        Assert.HasCount(1, selected);
        Assert.AreEqual(valid, selected[0]);
    }

    [TestMethod]
    public void SelectApprovedAcceptsPrivateAndPublicProfiles()
    {
        NetworkCandidate privateProfile = Candidate("192.168.1.20");
        NetworkCandidate publicProfile = Candidate("10.186.222.44") with
        {
            Profile = NetworkProfile.Public,
        };

        IReadOnlyList<NetworkCandidate> selected =
            NetworkSelection.SelectApproved([privateProfile, publicProfile]);

        Assert.HasCount(2, selected);
        CollectionAssert.Contains(selected.ToArray(), privateProfile);
        CollectionAssert.Contains(selected.ToArray(), publicProfile);
    }

    [TestMethod]
    [DataRow("10.0.0.1")]
    [DataRow("10.255.255.254")]
    [DataRow("172.16.0.1")]
    [DataRow("172.31.255.254")]
    [DataRow("192.168.0.1")]
    [DataRow("192.168.255.254")]
    public void IsRfc1918AcceptsPrivateRanges(string address)
    {
        Assert.IsTrue(NetworkSelection.IsRfc1918(IPAddress.Parse(address)));
    }

    [TestMethod]
    [DataRow("9.255.255.255")]
    [DataRow("11.0.0.0")]
    [DataRow("172.15.255.255")]
    [DataRow("172.32.0.0")]
    [DataRow("192.167.255.255")]
    [DataRow("192.169.0.0")]
    [DataRow("127.0.0.1")]
    public void IsRfc1918RejectsOtherRanges(string address)
    {
        Assert.IsFalse(NetworkSelection.IsRfc1918(IPAddress.Parse(address)));
    }

    [TestMethod]
    public void SelectApprovedUsesMetricIndexThenIpv4Ordering()
    {
        NetworkCandidate[] candidates =
        [
            Candidate("192.168.1.30") with { Metric = 20, InterfaceIndex = 5 },
            Candidate("192.168.1.40") with { Metric = 10, InterfaceIndex = 9 },
            Candidate("192.168.1.20") with { Metric = 10, InterfaceIndex = 5 },
            Candidate("192.168.1.10") with { Metric = 10, InterfaceIndex = 5 },
        ];

        IReadOnlyList<NetworkCandidate> selected =
            NetworkSelection.SelectApproved(candidates);

        CollectionAssert.AreEqual(
            ExpectedAddressOrder,
            selected.Select(candidate => candidate.Address.ToString()).ToArray());
    }

    private static NetworkCandidate Candidate(string address)
    {
        return new NetworkCandidate
        {
            InterfaceId = Guid.NewGuid().ToString("N"),
            Address = IPAddress.Parse(address),
            IsUp = true,
            Profile = NetworkProfile.Private,
            HasGateway = true,
            Kind = NetworkInterfaceKind.Physical,
            Metric = 10,
            InterfaceIndex = 5,
        };
    }
}
