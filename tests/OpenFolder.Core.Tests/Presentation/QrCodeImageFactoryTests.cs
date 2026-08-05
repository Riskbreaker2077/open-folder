using System.Windows.Media;
using OpenFolder.App.Presentation;
using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Presentation;

[TestClass]
public sealed class QrCodeImageFactoryTests
{
    [STATestMethod]
    public void CreateReturnsFrozenSquareImage()
    {
        QrModuleMatrix matrix = QrModuleMatrix.FromAddress(
            new Uri("http://192.168.1.50:8080/"));

        ImageSource image = QrCodeImageFactory.Create(matrix);

        Assert.IsTrue(image.CanFreeze);
        Assert.IsTrue(image.IsFrozen);
        Assert.AreEqual(image.Width, image.Height);
        Assert.IsGreaterThan(0, image.Width);
    }

    [STATestMethod]
    public void CreateScalesWithMatrixSize()
    {
        QrModuleMatrix small = QrModuleMatrix.FromAddress(
            new Uri("http://a.b:80/"));
        QrModuleMatrix large = QrModuleMatrix.FromAddress(
            new Uri(
                "http://192.168.100.200:65000/muy/larga/direccion/para/forzar/mas/version"));

        ImageSource smallImage = QrCodeImageFactory.Create(small);
        ImageSource largeImage = QrCodeImageFactory.Create(large);

        Assert.IsGreaterThan(small.Size, large.Size);
        Assert.IsGreaterThan(smallImage.Width, largeImage.Width);
    }

    [STATestMethod]
    public void CreateRejectsNullMatrix()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => QrCodeImageFactory.Create(null!));
    }
}
