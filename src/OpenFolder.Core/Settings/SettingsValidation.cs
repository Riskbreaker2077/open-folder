using System.Text.RegularExpressions;

namespace OpenFolder.Core.Settings;

public static partial class SettingsValidation
{
    public static bool IsValidAlias(string? alias)
    {
        return alias is { Length: >= 1 and <= 63 } && AliasPattern().IsMatch(alias);
    }

    public static bool IsValidPort(int port)
    {
        return port is >= 1024 and <= 65535;
    }

    public static bool IsValidSharedFolder(string? sharedFolder)
    {
        if (string.IsNullOrWhiteSpace(sharedFolder) ||
            !Path.IsPathFullyQualified(sharedFolder) ||
            sharedFolder.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            string fullPath = Path.GetFullPath(sharedFolder);
            return string.Equals(fullPath, sharedFolder, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (
            exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    [GeneratedRegex(
        "^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex AliasPattern();
}
