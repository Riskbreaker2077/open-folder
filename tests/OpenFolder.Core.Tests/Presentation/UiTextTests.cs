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
    public void OwnershipUnverifiedTellsTheTeacherWhatToDo()
    {
        string message = UiText.Error("Engine.OwnershipUnverified");

        // The contract makes this failure block startup without killing the
        // stray process, so the only way out is the teacher closing it.
        StringAssert.Contains(message, "Ciérralas todas o reinicia");
        StringAssert.Contains(message, "portable");
    }

    [TestMethod]
    public void QrUnavailableExposesMarker()
    {
        Assert.AreEqual("QR no disponible", UiText.QrUnavailable);
    }
}
