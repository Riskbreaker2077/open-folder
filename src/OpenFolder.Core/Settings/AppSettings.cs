namespace OpenFolder.Core.Settings;

public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public required int SchemaVersion { get; init; }

    public required string Alias { get; init; }

    public required int PreferredPort { get; init; }

    public required string SharedFolder { get; init; }

    public required bool HttpNoticeAccepted { get; init; }

    /// <summary>
    /// How many times the usage guide has opened by itself. Deliberately not
    /// <c>required</c>: a settings file written before this field existed
    /// still loads, and simply starts the count at zero.
    /// </summary>
    public int GuideViewCount { get; init; }

    public static AppSettings CreateDefault(string documentsFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentsFolder);

        return new AppSettings
        {
            SchemaVersion = CurrentSchemaVersion,
            Alias = "clase",
            PreferredPort = 8080,
            SharedFolder = Path.Combine(documentsFolder, "Open Folder", "Compartidos"),
            HttpNoticeAccepted = false,
        };
    }
}
