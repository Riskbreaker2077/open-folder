using OpenFolder.Core.Settings;

namespace OpenFolder.Core.Tests.Settings;

[TestClass]
public sealed class AppSettingsTests
{
    [TestMethod]
    public void CreateDefaultUsesContractValues()
    {
        const string documentsFolder = @"C:\Users\Teacher\Documents";

        AppSettings settings = AppSettings.CreateDefault(documentsFolder);

        Assert.AreEqual(1, settings.SchemaVersion);
        Assert.AreEqual("clase", settings.Alias);
        Assert.AreEqual(8080, settings.PreferredPort);
        Assert.AreEqual(
            Path.Combine(documentsFolder, "Open Folder", "Compartidos"),
            settings.SharedFolder);
        Assert.IsFalse(settings.HttpNoticeAccepted);
    }

    [TestMethod]
    [DataRow("a")]
    [DataRow("0")]
    [DataRow("clase")]
    [DataRow("clase-8")]
    public void IsValidAliasAcceptsContractFormat(string alias)
    {
        Assert.IsTrue(SettingsValidation.IsValidAlias(alias));
    }

    [TestMethod]
    public void IsValidAliasAcceptsSixtyThreeCharacters()
    {
        string alias = $"a{new string('b', 61)}c";

        Assert.IsTrue(SettingsValidation.IsValidAlias(alias));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("-clase")]
    [DataRow("clase-")]
    [DataRow("Clase")]
    [DataRow("clase_local")]
    [DataRow("clase.local")]
    [DataRow("clase\u00e1")]
    public void IsValidAliasRejectsValuesOutsideContract(string? alias)
    {
        Assert.IsFalse(SettingsValidation.IsValidAlias(alias));
    }

    [TestMethod]
    public void IsValidAliasRejectsMoreThanSixtyThreeCharacters()
    {
        string alias = new('a', 64);

        Assert.IsFalse(SettingsValidation.IsValidAlias(alias));
    }

    [TestMethod]
    [DataRow(1024)]
    [DataRow(8080)]
    [DataRow(65535)]
    public void IsValidPortAcceptsContractRange(int port)
    {
        Assert.IsTrue(SettingsValidation.IsValidPort(port));
    }

    [TestMethod]
    [DataRow(int.MinValue)]
    [DataRow(0)]
    [DataRow(1023)]
    [DataRow(65536)]
    [DataRow(int.MaxValue)]
    public void IsValidPortRejectsValuesOutsideContract(int port)
    {
        Assert.IsFalse(SettingsValidation.IsValidPort(port));
    }
}
