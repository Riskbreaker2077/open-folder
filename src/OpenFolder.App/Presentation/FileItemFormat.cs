using System.Globalization;
using System.IO;
using System.Windows.Data;
using OpenFolder.Core.Files;

namespace OpenFolder.App.Presentation;

/// <summary>
/// Turns the raw values of a <see cref="FileItem"/> into the text a teacher
/// reads: a kind in Spanish, a size in KB/MB/GB and a local date. The record
/// itself stays free of presentation concerns.
/// </summary>
public static class FileItemFormat
{
    private static readonly string[] Units = ["bytes", "KB", "MB", "GB", "TB"];

    public static string Kind(FileItem? item)
    {
        if (item is null)
        {
            return "";
        }

        if (item.Kind == FileItemKind.Directory)
        {
            return "Carpeta";
        }

        string extension = Path.GetExtension(item.Name).TrimStart('.');
        return extension.Length == 0
            ? "Archivo"
            : extension.ToUpperInvariant();
    }

    public static string Size(long? bytes)
    {
        if (bytes is not { } value)
        {
            return "";
        }

        if (value < 1024)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                "{0} bytes",
                value);
        }

        double size = value;
        int unit = 0;
        while (size >= 1024 && unit < Units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        // One decimal below 10 (9,7 MB) and none above (128 MB): the extra
        // digit stops mattering once the number is large.
        string number = size.ToString(
            size < 10 ? "0.0" : "0",
            CultureInfo.CurrentCulture);
        return $"{number} {Units[unit]}";
    }

    public static string Modified(DateTimeOffset moment)
    {
        return moment.ToLocalTime().ToString(
            "d MMM yyyy, HH:mm",
            CultureInfo.CurrentCulture);
    }
}

/// <summary>
/// Formats a file list column. The converter parameter selects which one:
/// "kind", "size" or "modified".
/// </summary>
public sealed class FileItemFormatConverter : IValueConverter
{
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        return (parameter as string) switch
        {
            "kind" => FileItemFormat.Kind(value as FileItem),
            "size" => FileItemFormat.Size((value as FileItem)?.Size),
            "modified" => value is FileItem item
                ? FileItemFormat.Modified(item.ModifiedAt)
                : "",
            _ => "",
        };
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
