using System.Net;
using System.Net.Sockets;
using System.Text.Json.Serialization;

namespace OpenFolder.Core.Engine;

public sealed record HfsConfig
{
    private HfsConfig(
        int port,
        string listenInterface,
        HfsVfsConfig vfs)
    {
        Port = port;
        ListenInterface = listenInterface;
        Vfs = vfs;
    }

    [JsonPropertyName("port")]
    public int Port { get; }

    [JsonPropertyName("listen_interface")]
    public string ListenInterface { get; }

    [JsonPropertyName("open_browser_at_start")]
    public bool OpenBrowserAtStart { get; } = false;

    [JsonPropertyName("localhost_admin")]
    public bool LocalhostAdmin { get; } = false;

    [JsonPropertyName("enable_plugins")]
    public IReadOnlyList<string> EnablePlugins { get; } = Array.Empty<string>();

    [JsonPropertyName("track_ips")]
    public bool TrackIps { get; } = false;

    [JsonPropertyName("vfs")]
    public HfsVfsConfig Vfs { get; }

    public static HfsConfig Create(
        string sharedFolder,
        IPAddress listenAddress,
        int port,
        bool diagnosticMode = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sharedFolder);
        ArgumentNullException.ThrowIfNull(listenAddress);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1024);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);

        string canonicalRoot = Path.GetFullPath(sharedFolder);
        if (!Directory.Exists(canonicalRoot) ||
            canonicalRoot.StartsWith(@"\\", StringComparison.Ordinal) ||
            (File.GetAttributes(canonicalRoot) & FileAttributes.ReparsePoint) != 0)
        {
            throw new ArgumentException(
                "The shared folder must be an existing local directory.",
                nameof(sharedFolder));
        }

        if (listenAddress.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new ArgumentException(
                "HFS requires an IPv4 listen address.",
                nameof(listenAddress));
        }

        bool isLoopback = IPAddress.IsLoopback(listenAddress);
        if (isLoopback != diagnosticMode)
        {
            throw new ArgumentException(
                "Loopback is allowed only in diagnostic mode.",
                nameof(listenAddress));
        }

        return new HfsConfig(
            port,
            listenAddress.ToString(),
            new HfsVfsConfig(canonicalRoot));
    }
}

public sealed record HfsVfsConfig
{
    internal HfsVfsConfig(string source)
    {
        Source = source;
    }

    [JsonPropertyName("source")]
    public string Source { get; }

    [JsonPropertyName("can_read")]
    public bool CanRead { get; } = true;

    [JsonPropertyName("can_list")]
    public bool CanList { get; } = true;

    [JsonPropertyName("can_upload")]
    public bool CanUpload { get; } = false;

    [JsonPropertyName("can_delete")]
    public bool CanDelete { get; } = false;

    [JsonPropertyName("can_archive")]
    public bool CanArchive { get; } = false;
}
