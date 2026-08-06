using System.Globalization;
using OpenFolder.App.Presentation;
using OpenFolder.Core.Files;

namespace OpenFolder.Core.Tests.Presentation;

[TestClass]
public sealed class FileItemFormatTests
{
    [TestMethod]
    public void KindNamesFoldersInSpanish()
    {
        Assert.AreEqual("Carpeta", FileItemFormat.Kind(Item("Módulo 2", directory: true)));
    }

    [TestMethod]
    public void KindUsesTheExtensionForFiles()
    {
        Assert.AreEqual("PDF", FileItemFormat.Kind(Item("Guía de lectura.pdf")));
        Assert.AreEqual("MP4", FileItemFormat.Kind(Item("clase.MP4")));
    }

    [TestMethod]
    public void KindFallsBackWhenThereIsNoExtension()
    {
        Assert.AreEqual("Archivo", FileItemFormat.Kind(Item("LEEME")));
    }

    [TestMethod]
    public void SizeKeepsSmallValuesInBytes()
    {
        Assert.AreEqual("512 bytes", FileItemFormat.Size(512));
    }

    [TestMethod]
    public void SizeShowsOneDecimalBelowTenUnits()
    {
        string formatted = FileItemFormat.Size(6_032_069);

        StringAssert.EndsWith(formatted, " MB");
        StringAssert.StartsWith(
            formatted,
            5.8.ToString("0.0", CultureInfo.CurrentCulture));
    }

    [TestMethod]
    public void SizeDropsTheDecimalOnceTheNumberIsLarge()
    {
        Assert.AreEqual("128 MB", FileItemFormat.Size(128L * 1024 * 1024));
    }

    [TestMethod]
    public void SizeIsBlankForFoldersWithoutAMeasuredSize()
    {
        Assert.AreEqual("", FileItemFormat.Size(null));
    }

    [TestMethod]
    public void ModifiedIsRenderedInLocalTimeWithoutTheOffset()
    {
        var moment = new DateTimeOffset(2026, 8, 6, 15, 19, 0, TimeSpan.Zero);

        string formatted = FileItemFormat.Modified(moment);

        Assert.DoesNotContain("+00:00", formatted);
        StringAssert.Contains(formatted, "2026");
        StringAssert.Contains(
            formatted,
            moment.ToLocalTime().ToString("HH:mm", CultureInfo.CurrentCulture));
    }

    private static FileItem Item(string name, bool directory = false)
    {
        return new FileItem(
            name,
            name,
            directory ? FileItemKind.Directory : FileItemKind.File,
            directory ? null : 1024,
            DateTimeOffset.UtcNow);
    }
}
