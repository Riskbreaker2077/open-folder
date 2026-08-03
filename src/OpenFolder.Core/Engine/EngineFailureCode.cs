namespace OpenFolder.Core.Engine;

public static class EngineFailureCode
{
    public const string Missing = "Engine.Missing";
    public const string ChecksumMismatch = "Engine.ChecksumMismatch";
    public const string Incompatible = "Engine.Incompatible";
    public const string ConfigRejected = "Engine.ConfigRejected";
    public const string PortUnavailable = "Engine.PortUnavailable";
    public const string StartTimeout = "Engine.StartTimeout";
    public const string Exited = "Engine.Exited";
    public const string FolderUnavailable = "Engine.FolderUnavailable";
    public const string OwnershipUnverified = "Engine.OwnershipUnverified";
}
