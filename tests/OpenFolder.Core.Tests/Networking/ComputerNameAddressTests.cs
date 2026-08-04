using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Networking;

[TestClass]
public sealed class ComputerNameAddressTests
{
    [TestMethod]
    public void BuildNormalizesValidWindowsName()
    {
        Uri? address = ComputerNameAddress.Build("Camilo", 8080);

        Assert.AreEqual(new Uri("http://camilo:8080/"), address);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("equipo con espacios")]
    [DataRow("equipo_local")]
    [DataRow("-equipo")]
    [DataRow("equipo-")]
    [DataRow("equipo.local")]
    [DataRow("salón")]
    public void BuildOmitsInvalidWindowsName(string? computerName)
    {
        Assert.IsNull(ComputerNameAddress.Build(computerName, 8080));
    }

    [TestMethod]
    public void BuildOmitsNameLongerThanDnsLabel()
    {
        Assert.IsNull(ComputerNameAddress.Build(new string('a', 64), 8080));
    }

    [TestMethod]
    [DataRow(1023)]
    [DataRow(65536)]
    public void BuildRejectsInvalidExternalPort(int port)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => ComputerNameAddress.Build("camilo", port));
    }
}
