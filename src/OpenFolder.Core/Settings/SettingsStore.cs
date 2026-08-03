using System.Globalization;
using System.Text.Json;

namespace OpenFolder.Core.Settings;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string settingsFile;
    private readonly string documentsFolder;
    private readonly TimeProvider timeProvider;

    public SettingsStore(
        string settingsFile,
        string documentsFolder,
        TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFile);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentsFolder);

        this.settingsFile = Path.GetFullPath(settingsFile);
        this.documentsFolder = Path.GetFullPath(documentsFolder);
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<SettingsLoadResult> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(settingsFile))
        {
            AppSettings defaultSettings = CreateUsableDefaults();
            return new SettingsLoadResult(SettingsLoadStatus.Defaulted, defaultSettings);
        }

        try
        {
            await using FileStream stream = new(
                settingsFile,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);
            AppSettings? settings = await JsonSerializer.DeserializeAsync<AppSettings>(
                stream,
                SerializerOptions,
                cancellationToken);

            if (!IsValid(settings))
            {
                throw new InvalidDataException("The settings document is invalid.");
            }

            Directory.CreateDirectory(settings!.SharedFolder);
            return new SettingsLoadResult(SettingsLoadStatus.Valid, settings);
        }
        catch (Exception exception) when (
            exception is JsonException or NotSupportedException or InvalidDataException or
            IOException or UnauthorizedAccessException or ArgumentException)
        {
            return RecoverInvalidSettings();
        }
    }

    public async Task<SettingsSaveResult> SaveAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string? validationError = GetValidationError(settings);
        if (validationError is not null)
        {
            return SettingsSaveResult.Failed(validationError);
        }

        string directory = Path.GetDirectoryName(settingsFile)!;
        string temporaryFile = Path.Combine(
            directory,
            $".settings-{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(directory);
            _ = Directory.EnumerateFileSystemEntries(settings.SharedFolder).Take(1).ToArray();

            await using (FileStream stream = new(
                temporaryFile,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                options: FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    settings,
                    SerializerOptions,
                    cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryFile, settingsFile, overwrite: true);
            return SettingsSaveResult.Saved;
        }
        catch (UnauthorizedAccessException)
        {
            return SettingsSaveResult.Failed("Settings.AccessDenied");
        }
        catch (IOException)
        {
            return SettingsSaveResult.Failed("Settings.StorageFailure");
        }
        catch (NotSupportedException)
        {
            return SettingsSaveResult.Failed("Settings.StorageFailure");
        }
        finally
        {
            TryDeleteTemporaryFile(temporaryFile);
        }
    }

    private AppSettings CreateUsableDefaults()
    {
        AppSettings settings = AppSettings.CreateDefault(documentsFolder);
        Directory.CreateDirectory(settings.SharedFolder);
        return settings;
    }

    private SettingsLoadResult RecoverInvalidSettings()
    {
        string diagnosticId = Guid.NewGuid().ToString("N")[..12];
        string directory = Path.GetDirectoryName(settingsFile)!;
        string timestamp = timeProvider.GetUtcNow().ToString(
            "yyyyMMdd'T'HHmmssfff'Z'",
            CultureInfo.InvariantCulture);
        string preservedFile = Path.Combine(
            directory,
            $"settings.invalid-{timestamp}-{diagnosticId}.json");

        if (File.Exists(settingsFile))
        {
            File.Move(settingsFile, preservedFile);
        }

        return new SettingsLoadResult(
            SettingsLoadStatus.Recovered,
            CreateUsableDefaults(),
            diagnosticId);
    }

    private static bool IsValid(AppSettings? settings)
    {
        return settings is not null &&
            settings.SchemaVersion == AppSettings.CurrentSchemaVersion &&
            SettingsValidation.IsValidAlias(settings.Alias) &&
            SettingsValidation.IsValidPort(settings.PreferredPort) &&
            SettingsValidation.IsValidSharedFolder(settings.SharedFolder);
    }

    private static string? GetValidationError(AppSettings settings)
    {
        if (!SettingsValidation.IsValidAlias(settings.Alias))
        {
            return "Settings.InvalidAlias";
        }

        if (!SettingsValidation.IsValidPort(settings.PreferredPort))
        {
            return "Settings.InvalidPort";
        }

        if (!SettingsValidation.IsValidSharedFolder(settings.SharedFolder) ||
            !Directory.Exists(settings.SharedFolder))
        {
            return "Settings.InvalidFolder";
        }

        return settings.SchemaVersion == AppSettings.CurrentSchemaVersion
            ? null
            : "Settings.StorageFailure";
    }

    private static void TryDeleteTemporaryFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            // Best effort: never replace a useful error with temporary-file cleanup.
        }
    }
}
