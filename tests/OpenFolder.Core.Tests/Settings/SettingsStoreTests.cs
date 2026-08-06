using System.Text.Json;
using OpenFolder.Core.Settings;

namespace OpenFolder.Core.Tests.Settings;

[TestClass]
public sealed class SettingsStoreTests
{
    private string testRoot = null!;
    private string settingsFile = null!;
    private string documentsFolder = null!;

    [TestInitialize]
    public void Initialize()
    {
        testRoot = Path.Combine(Path.GetTempPath(), "OpenFolder.Tests", Guid.NewGuid().ToString("N"));
        settingsFile = Path.Combine(testRoot, "config", "settings.json");
        documentsFolder = Path.Combine(testRoot, "Documents");
        Directory.CreateDirectory(documentsFolder);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(testRoot))
        {
            Directory.Delete(testRoot, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsyncDefaultsWhenFileIsAbsent()
    {
        var store = new SettingsStore(settingsFile, documentsFolder);

        SettingsLoadResult result = await store.LoadAsync();

        Assert.AreEqual(SettingsLoadStatus.Defaulted, result.Status);
        Assert.AreEqual(AppSettings.CreateDefault(documentsFolder), result.Settings);
        Assert.IsTrue(Directory.Exists(result.Settings.SharedFolder));
        Assert.IsNull(result.DiagnosticId);
    }

    [TestMethod]
    public async Task LoadAsyncAcceptsValidJsonAndIgnoresUnknownFields()
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        await File.WriteAllTextAsync(
            settingsFile,
            $$"""
              {
                "schemaVersion": 1,
                "alias": "sexto-a",
                "preferredPort": 9090,
                "sharedFolder": {{JsonSerializer.Serialize(sharedFolder)}},
                "httpNoticeAccepted": true,
                "futureSetting": "ignored"
              }
              """);
        var store = new SettingsStore(settingsFile, documentsFolder);

        SettingsLoadResult result = await store.LoadAsync();

        Assert.AreEqual(SettingsLoadStatus.Valid, result.Status);
        Assert.AreEqual("sexto-a", result.Settings.Alias);
        Assert.AreEqual(9090, result.Settings.PreferredPort);
        Assert.AreEqual(sharedFolder, result.Settings.SharedFolder);
        Assert.IsTrue(result.Settings.HttpNoticeAccepted);
        Assert.AreEqual(0, result.Settings.GuideViewCount);
    }

    [TestMethod]
    public async Task GuideViewCountSurvivesASaveAndLoadRoundTrip()
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);
        var store = new SettingsStore(settingsFile, documentsFolder);
        AppSettings settings = AppSettings.CreateDefault(documentsFolder) with
        {
            SharedFolder = sharedFolder,
            GuideViewCount = 3,
        };

        SettingsSaveResult saved = await store.SaveAsync(settings);
        SettingsLoadResult reloaded = await store.LoadAsync();

        Assert.IsTrue(saved.IsSaved);
        Assert.AreEqual(SettingsLoadStatus.Valid, reloaded.Status);
        Assert.AreEqual(3, reloaded.Settings.GuideViewCount);
    }

    [TestMethod]
    public async Task LoadAsyncPreservesCorruptJsonAndRecoversDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        await File.WriteAllTextAsync(settingsFile, "{not-json");
        var store = new SettingsStore(settingsFile, documentsFolder);

        SettingsLoadResult result = await store.LoadAsync();

        Assert.AreEqual(SettingsLoadStatus.Recovered, result.Status);
        Assert.AreEqual(AppSettings.CreateDefault(documentsFolder), result.Settings);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.DiagnosticId));
        Assert.IsFalse(File.Exists(settingsFile));
        Assert.HasCount(
            1,
            Directory.GetFiles(
                Path.GetDirectoryName(settingsFile)!,
                "settings.invalid-*.json"));
    }

    [TestMethod]
    public async Task SaveAsyncPersistsCanonicalJsonThatCanBeLoaded()
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);
        var settings = new AppSettings
        {
            SchemaVersion = AppSettings.CurrentSchemaVersion,
            Alias = "octavo-2",
            PreferredPort = 8123,
            SharedFolder = sharedFolder,
            HttpNoticeAccepted = true,
        };
        var store = new SettingsStore(settingsFile, documentsFolder);

        SettingsSaveResult save = await store.SaveAsync(settings);
        SettingsLoadResult load = await store.LoadAsync();

        Assert.IsTrue(save.IsSaved);
        Assert.IsNull(save.ErrorCode);
        Assert.AreEqual(SettingsLoadStatus.Valid, load.Status);
        Assert.AreEqual(settings, load.Settings);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(settingsFile));
        JsonElement root = document.RootElement;
        Assert.AreEqual(6, root.EnumerateObject().Count());
        Assert.AreEqual(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.AreEqual("octavo-2", root.GetProperty("alias").GetString());
        Assert.AreEqual(8123, root.GetProperty("preferredPort").GetInt32());
        Assert.AreEqual(sharedFolder, root.GetProperty("sharedFolder").GetString());
        Assert.IsTrue(root.GetProperty("httpNoticeAccepted").GetBoolean());
        Assert.AreEqual(0, root.GetProperty("guideViewCount").GetInt32());
    }

    [TestMethod]
    [DataRow("Alias", 8080, "Settings.InvalidAlias")]
    [DataRow("clase", 1023, "Settings.InvalidPort")]
    public async Task SaveAsyncRejectsInvalidValuesAndPreservesLastValidFile(
        string alias,
        int port,
        string expectedError)
    {
        string sharedFolder = Path.Combine(testRoot, "Shared");
        Directory.CreateDirectory(sharedFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        const string previous = """{"schemaVersion":1,"alias":"clase","preferredPort":8080,"sharedFolder":"C:\\Shared","httpNoticeAccepted":false}""";
        await File.WriteAllTextAsync(settingsFile, previous);
        var settings = new AppSettings
        {
            SchemaVersion = AppSettings.CurrentSchemaVersion,
            Alias = alias,
            PreferredPort = port,
            SharedFolder = sharedFolder,
            HttpNoticeAccepted = false,
        };
        var store = new SettingsStore(settingsFile, documentsFolder);

        SettingsSaveResult result = await store.SaveAsync(settings);

        Assert.IsFalse(result.IsSaved);
        Assert.AreEqual(expectedError, result.ErrorCode);
        Assert.AreEqual(previous, await File.ReadAllTextAsync(settingsFile));
    }

    [TestMethod]
    public async Task SaveAsyncRejectsMissingSharedFolderAndPreservesLastValidFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        const string previous = "{}";
        await File.WriteAllTextAsync(settingsFile, previous);
        var settings = AppSettings.CreateDefault(documentsFolder) with
        {
            SharedFolder = Path.Combine(testRoot, "Missing"),
        };
        var store = new SettingsStore(settingsFile, documentsFolder);

        SettingsSaveResult result = await store.SaveAsync(settings);

        Assert.IsFalse(result.IsSaved);
        Assert.AreEqual("Settings.InvalidFolder", result.ErrorCode);
        Assert.AreEqual(previous, await File.ReadAllTextAsync(settingsFile));
    }
}
