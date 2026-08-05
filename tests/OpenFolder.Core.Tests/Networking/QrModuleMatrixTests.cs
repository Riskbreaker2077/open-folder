using System.Diagnostics;
using OpenFolder.Core.Networking;

namespace OpenFolder.Core.Tests.Networking;

[TestClass]
public sealed class QrModuleMatrixTests
{
    [TestMethod]
    public void FromAddressProducesSquareMatrix()
    {
        QrModuleMatrix matrix = QrModuleMatrix.FromAddress(
            new Uri("http://192.168.1.50:8080/"));

        Assert.IsGreaterThan(matrix.Size, 0);
        for (int row = 0; row < matrix.Size; row++)
        {
            for (int column = 0; column < matrix.Size; column++)
            {
                _ = matrix[row, column];
            }
        }
    }

    [TestMethod]
    public void FromAddressIsDeterministic()
    {
        var address = new Uri("http://192.168.1.50:8080/");

        QrModuleMatrix first = QrModuleMatrix.FromAddress(address);
        QrModuleMatrix second = QrModuleMatrix.FromAddress(address);

        Assert.AreEqual(first.Size, second.Size);
        for (int row = 0; row < first.Size; row++)
        {
            for (int column = 0; column < first.Size; column++)
            {
                Assert.AreEqual(first[row, column], second[row, column]);
            }
        }
    }

    [TestMethod]
    public void FromAddressProducesDifferentMatrixForDifferentAddress()
    {
        QrModuleMatrix first = QrModuleMatrix.FromAddress(
            new Uri("http://192.168.1.50:8080/"));
        QrModuleMatrix second = QrModuleMatrix.FromAddress(
            new Uri("http://10.0.0.7:9090/"));

        bool anyDifference = false;
        int minSize = Math.Min(first.Size, second.Size);
        for (int row = 0; row < minSize && !anyDifference; row++)
        {
            for (int column = 0; column < minSize && !anyDifference; column++)
            {
                if (first[row, column] != second[row, column])
                {
                    anyDifference = true;
                }
            }
        }

        Assert.IsTrue(first.Size != second.Size || anyDifference);
    }

    [TestMethod]
    public void FromAddressRejectsNullAddress()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => QrModuleMatrix.FromAddress(null!));
    }

    [TestMethod]
    [DataRow("/relative/path")]
    [DataRow("https://192.168.1.50:8080/")]
    [DataRow("ftp://192.168.1.50/")]
    public void FromAddressRejectsNonAbsoluteHttpAddress(string value)
    {
        var address = new Uri(value, UriKind.RelativeOrAbsolute);

        Assert.ThrowsExactly<ArgumentException>(
            () => QrModuleMatrix.FromAddress(address));
    }

    [TestMethod]
    public void FromAddressCompletesQuickly()
    {
        var stopwatch = Stopwatch.StartNew();

        QrModuleMatrix.FromAddress(new Uri("http://192.168.1.50:8080/"));

        stopwatch.Stop();
        Assert.IsLessThan(
            stopwatch.ElapsedMilliseconds,
            500,
            $"QR generation took {stopwatch.ElapsedMilliseconds} ms.");
    }
}
