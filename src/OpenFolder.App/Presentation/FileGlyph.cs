using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using OpenFolder.Core.Files;

namespace OpenFolder.App.Presentation;

/// <summary>
/// Maps a shared item to the Segoe Fluent Icons glyph and colour used in the
/// file list, so a PDF, a photo and a folder are told apart at a glance.
/// </summary>
public static class FileGlyph
{
    private const string Folder = "\uE8B7";
    private const string Document = "\uE8A5";
    private const string Page = "\uE7C3";
    private const string Photo = "\uE91B";
    private const string Video = "\uE714";
    private const string Audio = "\uE8D6";

    public static string Glyph(FileItem? item)
    {
        if (item is null)
        {
            return Page;
        }

        if (item.Kind == FileItemKind.Directory)
        {
            return Folder;
        }

        return Category(item.Name) switch
        {
            FileCategory.Image => Photo,
            FileCategory.Video => Video,
            FileCategory.Audio => Audio,
            FileCategory.Document or
            FileCategory.Spreadsheet or
            FileCategory.Presentation or
            FileCategory.Pdf => Document,
            _ => Page,
        };
    }

    public static Color Colour(FileItem? item)
    {
        if (item is null)
        {
            return FromHex("#657086");
        }

        if (item.Kind == FileItemKind.Directory)
        {
            return FromHex("#1769E0");
        }

        return Category(item.Name) switch
        {
            FileCategory.Pdf => FromHex("#C0392B"),
            FileCategory.Document => FromHex("#2B5FB4"),
            FileCategory.Spreadsheet => FromHex("#1E7F4E"),
            FileCategory.Presentation => FromHex("#C4661F"),
            FileCategory.Image => FromHex("#7B4DBD"),
            FileCategory.Video => FromHex("#B54708"),
            FileCategory.Audio => FromHex("#0F6E56"),
            FileCategory.Archive => FromHex("#8A6D3B"),
            _ => FromHex("#657086"),
        };
    }

    private static FileCategory Category(string name)
    {
        return Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" => FileCategory.Pdf,
            ".doc" or ".docx" or ".odt" or ".rtf" or ".txt" or ".md" =>
                FileCategory.Document,
            ".xls" or ".xlsx" or ".ods" or ".csv" => FileCategory.Spreadsheet,
            ".ppt" or ".pptx" or ".odp" => FileCategory.Presentation,
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or
            ".svg" or ".heic" => FileCategory.Image,
            ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".webm" =>
                FileCategory.Video,
            ".mp3" or ".wav" or ".ogg" or ".m4a" or ".flac" or ".aac" =>
                FileCategory.Audio,
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => FileCategory.Archive,
            _ => FileCategory.Other,
        };
    }

    private static Color FromHex(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }

    private enum FileCategory
    {
        Other,
        Pdf,
        Document,
        Spreadsheet,
        Presentation,
        Image,
        Video,
        Audio,
        Archive,
    }
}

/// <summary>
/// Binds a <see cref="FileItem"/> to its glyph, or to its colour when the
/// converter parameter is "brush".
/// </summary>
public sealed class FileGlyphConverter : IValueConverter
{
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        var item = value as FileItem;
        return parameter as string == "brush"
            ? new SolidColorBrush(FileGlyph.Colour(item))
            : FileGlyph.Glyph(item);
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
