using System.Text.RegularExpressions;

namespace OpenFolder.Core.Networking;

public static partial class ComputerNameAddress
{
    public static Uri? Build(string? computerName, int port)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1024);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);

        if (string.IsNullOrWhiteSpace(computerName))
        {
            return null;
        }

        string normalized = computerName.ToLowerInvariant();
        if (!ComputerNamePattern().IsMatch(normalized))
        {
            return null;
        }

        return new Uri($"http://{normalized}:{port}/");
    }

    [GeneratedRegex(
        "^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ComputerNamePattern();
}
