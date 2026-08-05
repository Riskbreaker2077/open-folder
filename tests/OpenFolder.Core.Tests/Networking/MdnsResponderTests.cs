using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Networking;

[TestClass]
public sealed class MdnsResponderTests
{
    [TestMethod]
    public async Task StartWithoutInterfacesReportsUnavailable()
    {
        await using var responder = new MdnsResponder(FreeUdpPort());

        MdnsResponderStatus status = await responder.StartAsync(
            ["aula.local"],
            []);

        Assert.AreEqual(MdnsResponderStatus.Unavailable, status);
    }

    [TestMethod]
    public async Task StartWithAddressAbsentFromTheMachineReportsUnavailable()
    {
        await using var responder = new MdnsResponder(FreeUdpPort());

        MdnsResponderStatus status = await responder.StartAsync(
            ["aula.local"],
            [Candidate(IPAddress.Parse("10.255.255.254"))]);

        Assert.AreEqual(MdnsResponderStatus.Unavailable, status);
    }

    [TestMethod]
    public async Task StartRejectsEmptyNames()
    {
        await using var responder = new MdnsResponder(FreeUdpPort());

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => responder.StartAsync([" "], [Candidate(LocalAddress())]));
    }

    [TestMethod]
    public async Task AnswersConfiguredNameWithTheApprovedAddress()
    {
        IPAddress local = LocalAddress();
        int port = FreeUdpPort();
        await using var responder = new MdnsResponder(port);
        MdnsResponderStatus status = await responder.StartAsync(
            ["aula.local", "camilo.local"],
            [Candidate(local)]);
        Assert.AreEqual(MdnsResponderStatus.Active, status);

        byte[]? answer = await AskAsync(port, "aula.local", MdnsMessage.TypeA);

        Assert.IsNotNull(answer, "el responder debe contestar por unicast");
        MdnsQuestion? echoed = MdnsMessage.ParseQuestion(answer);
        Assert.IsNull(echoed, "la respuesta no debe parsearse como consulta");
        Assert.AreEqual(local, ExtractAnswerAddress(answer));
    }

    [TestMethod]
    public async Task IgnoresNamesItDoesNotOwn()
    {
        int port = FreeUdpPort();
        await using var responder = new MdnsResponder(port);
        await responder.StartAsync(["aula.local"], [Candidate(LocalAddress())]);

        Assert.IsNull(await AskAsync(port, "otra-cosa.local", MdnsMessage.TypeA));
    }

    [TestMethod]
    public async Task IgnoresQueryTypesOtherThanAddress()
    {
        int port = FreeUdpPort();
        await using var responder = new MdnsResponder(port);
        await responder.StartAsync(["aula.local"], [Candidate(LocalAddress())]);

        Assert.IsNull(await AskAsync(port, "aula.local", 12));
    }

    [TestMethod]
    public async Task RestartingReplacesTheAnsweredNames()
    {
        int port = FreeUdpPort();
        await using var responder = new MdnsResponder(port);
        await responder.StartAsync(["viejo.local"], [Candidate(LocalAddress())]);

        await responder.StartAsync(["nuevo.local"], [Candidate(LocalAddress())]);

        Assert.IsNotNull(await AskAsync(port, "nuevo.local", MdnsMessage.TypeA));
        Assert.IsNull(await AskAsync(port, "viejo.local", MdnsMessage.TypeA));
    }

    [TestMethod]
    public async Task StopReleasesTheSocketAndStopsAnswering()
    {
        int port = FreeUdpPort();
        var responder = new MdnsResponder(port);
        await responder.StartAsync(["aula.local"], [Candidate(LocalAddress())]);

        await responder.StopAsync();

        Assert.AreEqual(MdnsResponderStatus.Unavailable, responder.Status);
        Assert.IsNull(await AskAsync(port, "aula.local", MdnsMessage.TypeA));
        await responder.DisposeAsync();
    }

    [TestMethod]
    public void SelectAnswerAddressPrefersTheClosestSubnet()
    {
        IPAddress[] candidates =
        [
            IPAddress.Parse("192.168.5.10"),
            IPAddress.Parse("10.28.102.44"),
        ];

        IPAddress chosen = MdnsResponder.SelectAnswerAddress(
            IPAddress.Parse("10.28.102.115"),
            candidates);

        Assert.AreEqual(IPAddress.Parse("10.28.102.44"), chosen);
    }

    private static NetworkCandidate Candidate(IPAddress address) => new()
    {
        InterfaceId = $"test-{address}",
        Address = address,
        IsUp = true,
        Profile = NetworkProfile.Private,
        HasGateway = true,
        Kind = NetworkInterfaceKind.Physical,
        Metric = 10,
        InterfaceIndex = 1,
    };

    private static IPAddress LocalAddress()
    {
        foreach (NetworkInterface adapter in
            NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            foreach (UnicastIPAddressInformation info in
                adapter.GetIPProperties().UnicastAddresses)
            {
                if (info.Address.AddressFamily == AddressFamily.InterNetwork &&
                    IsPrivate(info.Address))
                {
                    return info.Address;
                }
            }
        }

        Assert.Inconclusive("La máquina no tiene una IPv4 privada activa.");
        return IPAddress.None;
    }

    private static bool IsPrivate(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        return bytes[0] switch
        {
            10 => true,
            172 => bytes[1] >= 16 && bytes[1] <= 31,
            192 => bytes[1] == 168,
            _ => false,
        };
    }

    private static int FreeUdpPort()
    {
        using var probe = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Dgram,
            ProtocolType.Udp);
        probe.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)probe.LocalEndPoint!).Port;
    }

    private static async Task<byte[]?> AskAsync(int port, string name, ushort type)
    {
        using var client = new UdpClient(
            new IPEndPoint(IPAddress.Loopback, 0));
        byte[] query = BuildQuery(name, type);
        await client.SendAsync(
            query,
            query.Length,
            new IPEndPoint(IPAddress.Loopback, port));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(700));
        try
        {
            UdpReceiveResult result = await client.ReceiveAsync(timeout.Token);
            return result.Buffer;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (SocketException)
        {
            // Windows reports ICMP port-unreachable on the next receive when
            // nothing is listening; that is also "no answer".
            return null;
        }
    }

    private static byte[] BuildQuery(string name, ushort type)
    {
        List<byte> packet =
        [
            0x11, 0x22, 0x00, 0x00, 0x00, 0x01,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        ];

        foreach (string label in name.Split('.'))
        {
            packet.Add((byte)label.Length);
            packet.AddRange(System.Text.Encoding.ASCII.GetBytes(label));
        }

        packet.Add(0);
        packet.Add((byte)(type >> 8));
        packet.Add((byte)(type & 0xFF));
        packet.Add(0x00);
        packet.Add(0x01);
        return [.. packet];
    }

    private static IPAddress ExtractAnswerAddress(byte[] answer)
    {
        // header + echoed question, then the answer record.
        int index = 12;
        index = SkipName(answer, index) + 4;
        index = SkipName(answer, index);
        index += 2 + 2 + 4;
        int dataLength = (answer[index] << 8) | answer[index + 1];
        return new IPAddress(answer[(index + 2)..(index + 2 + dataLength)]);
    }

    private static int SkipName(byte[] buffer, int offset)
    {
        int index = offset;
        while (buffer[index] != 0)
        {
            index += 1 + buffer[index];
        }

        return index + 1;
    }
}
