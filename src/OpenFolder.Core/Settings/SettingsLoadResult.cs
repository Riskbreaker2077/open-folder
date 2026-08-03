namespace OpenFolder.Core.Settings;

public enum SettingsLoadStatus
{
    Valid,
    Defaulted,
    Recovered,
}

public sealed record SettingsLoadResult(
    SettingsLoadStatus Status,
    AppSettings Settings,
    string? DiagnosticId = null);

public sealed record SettingsSaveResult(bool IsSaved, string? ErrorCode)
{
    public static SettingsSaveResult Saved { get; } = new(true, null);

    public static SettingsSaveResult Failed(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new SettingsSaveResult(false, errorCode);
    }
}
