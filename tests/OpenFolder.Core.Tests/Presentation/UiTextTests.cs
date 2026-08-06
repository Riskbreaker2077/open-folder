using OpenFolder.App.Presentation;

namespace OpenFolder.Core.Tests.Presentation;

[TestClass]
public sealed class UiTextTests
{
    [TestMethod]
    public void QrLabelExposesScanInstruction()
    {
        Assert.AreEqual("Escanea con la cámara", UiText.QrLabel);
    }

    [TestMethod]
    public void QrUnavailableExposesMarker()
    {
        Assert.AreEqual("QR no disponible", UiText.QrUnavailable);
    }
}
