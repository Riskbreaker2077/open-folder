using System.Net;
using System.Net.Sockets;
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
        using UdpClient listener = CreateMdnsListener(approved[0]);
        await using var publisher = new WindowsMdnsPublisher();

        MdnsPublishResult result = await publisher.PublishAsync(
            alias,
            8080,
            approved);

        Assert.AreEqual(MdnsPublishStatus.Published, result.Status);
        Assert.AreEqual(new Uri($"http://{alias}.local:8080/"), result.AliasAddress);
        Assert.IsTrue(
            await QueryAliasAsync(listener, alias, approved[0]),
            "La publicación informó éxito, pero no respondió la consulta mDNS.");

        await publisher.UnpublishAsync();
        Assert.IsFalse(publisher.IsPublished);
    }

    private static UdpClient CreateMdnsListener(NetworkCandidate candidate)
    {
        var listener = new UdpClient(AddressFamily.InterNetwork);
        listener.ExclusiveAddressUse = false;
        listener.Client.SetSocketOption(
            SocketOptionLevel.Socket,
            SocketOptionName.ReuseAddress,
            true);
        listener.Client.Bind(new IPEndPoint(IPAddress.Any, 5353));
        listener.JoinMulticastGroup(
            IPAddress.Parse("224.0.0.251"),
            candidate.Address);
        listener.Client.SetSocketOption(
            SocketOptionLevel.IP,
            SocketOptionName.MulticastInterface,
            candidate.Address.GetAddressBytes());
        return listener;
    }

    private static async Task<bool> QueryAliasAsync(
        UdpClient listener,
        string alias,
        NetworkCandidate candidate)
    {
        byte[] question = CreateAddressQuestion($"{alias}.local");
        await listener.SendAsync(
            question,
            new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353));

        byte[] encodedName = EncodeName($"{alias}.local");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!timeout.IsCancellationRequested)
        {
            try
            {
                UdpReceiveResult received =
                    await listener.ReceiveAsync(timeout.Token);
                if (received.RemoteEndPoint.Address.Equals(candidate.Address) &&
                    received.Buffer.Length >= 12 &&
                    (received.Buffer[2] & 0x80) != 0 &&
                    Contains(received.Buffer, encodedName) &&
                    Contains(
                        received.Buffer,
                        candidate.Address.GetAddressBytes()))
                {
                    return true;
                }
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        return false;
    }

    private static byte[] CreateAddressQuestion(string name)
    {
        byte[] encodedName = EncodeName(name);
        byte[] question = new byte[12 + encodedName.Length + 4];
        question[5] = 1;
        encodedName.CopyTo(question, 12);
        int suffix = 12 + encodedName.Length;
        question[suffix + 1] = 1;
        question[suffix + 3] = 1;
        return question;
    }

    private static byte[] EncodeName(string name)
    {
        var encoded = new List<byte>();
        foreach (string label in name.Split('.'))
        {
            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(label);
            encoded.Add(checked((byte)bytes.Length));
            encoded.AddRange(bytes);
        }

        encoded.Add(0);
        return encoded.ToArray();
    }

    private static bool Contains(byte[] packet, byte[] value)
    {
        return packet.AsSpan().IndexOf(value) >= 0;
    }
}
