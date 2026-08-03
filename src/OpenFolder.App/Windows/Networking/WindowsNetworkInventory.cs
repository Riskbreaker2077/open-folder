using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using OpenFolder.Core.Networking;

namespace OpenFolder.App.Windows.Networking;

public sealed class WindowsNetworkInventory : IDisposable
{
    private static readonly string[] VirtualMarkers =
    [
        "virtual",
        "hyper-v",
        "vmware",
        "virtualbox",
        "wsl",
        "vpn",
        "tunnel",
        "tap",
    ];

    private bool disposed;

    public WindowsNetworkInventory()
    {
        NetworkChange.NetworkAddressChanged += OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
    }

    public event EventHandler? Changed;

    public IReadOnlyList<NetworkCandidate> GetSnapshot()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        IReadOnlyDictionary<Guid, NetworkProfile> profiles =
            NetworkProfileInterop.GetProfilesByAdapter();
        var candidates = new List<NetworkCandidate>();

        foreach (NetworkInterface networkInterface in
            NetworkInterface.GetAllNetworkInterfaces())
        {
            IPInterfaceProperties properties;
            IPv4InterfaceProperties? ipv4Properties;
            try
            {
                properties = networkInterface.GetIPProperties();
                ipv4Properties = properties.GetIPv4Properties();
            }
            catch (NetworkInformationException)
            {
                continue;
            }

            if (ipv4Properties is null)
            {
                continue;
            }

            Guid adapterId = Guid.TryParse(networkInterface.Id, out Guid parsed)
                ? parsed
                : Guid.Empty;
            NetworkProfile profile = adapterId != Guid.Empty &&
                profiles.TryGetValue(adapterId, out NetworkProfile found)
                    ? found
                    : NetworkProfile.Unknown;
            bool hasGateway = properties.GatewayAddresses.Any(gateway =>
                gateway.Address.AddressFamily == AddressFamily.InterNetwork &&
                !gateway.Address.Equals(IPAddress.Any));
            NetworkInterfaceKind kind = Classify(networkInterface);

            foreach (UnicastIPAddressInformation unicast in
                properties.UnicastAddresses)
            {
                if (unicast.Address.AddressFamily != AddressFamily.InterNetwork)
                {
                    continue;
                }

                candidates.Add(new NetworkCandidate
                {
                    InterfaceId = networkInterface.Id,
                    Address = unicast.Address,
                    IsUp = networkInterface.OperationalStatus == OperationalStatus.Up,
                    Profile = profile,
                    HasGateway = hasGateway,
                    Kind = kind,
                    Metric = ipv4Properties.Index,
                    InterfaceIndex = ipv4Properties.Index,
                });
            }
        }

        return candidates
            .OrderBy(candidate => candidate.InterfaceIndex)
            .ThenBy(candidate => candidate.Address.ToString(), StringComparer.Ordinal)
            .ToArray();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
        NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
    }

    private static NetworkInterfaceKind Classify(NetworkInterface networkInterface)
    {
        if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
        {
            return NetworkInterfaceKind.Loopback;
        }

        if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
        {
            return NetworkInterfaceKind.Tunnel;
        }

        string identity = $"{networkInterface.Name} {networkInterface.Description}";
        if (VirtualMarkers.Any(marker =>
            identity.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return NetworkInterfaceKind.Virtual;
        }

        return networkInterface.NetworkInterfaceType is
            NetworkInterfaceType.Ethernet or
            NetworkInterfaceType.Ethernet3Megabit or
            NetworkInterfaceType.FastEthernetFx or
            NetworkInterfaceType.FastEthernetT or
            NetworkInterfaceType.GigabitEthernet or
            NetworkInterfaceType.Wireless80211
                ? NetworkInterfaceKind.Physical
                : NetworkInterfaceKind.Virtual;
    }

    private void OnNetworkChanged(object? sender, EventArgs eventArgs)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnNetworkAvailabilityChanged(
        object? sender,
        NetworkAvailabilityEventArgs eventArgs)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
