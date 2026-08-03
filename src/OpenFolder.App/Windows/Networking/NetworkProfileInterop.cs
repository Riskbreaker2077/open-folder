using System.Collections;
using System.Runtime.InteropServices;
using OpenFolder.Core.Networking;

namespace OpenFolder.App.Windows.Networking;

internal static class NetworkProfileInterop
{
    private static readonly Guid NetworkListManagerClassId =
        new("DCB00C01-570F-4A9B-8D69-199FDBA5723B");

    public static IReadOnlyDictionary<Guid, NetworkProfile> GetProfilesByAdapter()
    {
        var profiles = new Dictionary<Guid, NetworkProfile>();
        object? manager = null;
        object? connections = null;
        try
        {
            Type managerType = Type.GetTypeFromCLSID(
                NetworkListManagerClassId,
                throwOnError: true)!;
            manager = Activator.CreateInstance(managerType);
            dynamic dynamicManager = manager!;
            connections = dynamicManager.GetNetworkConnections();
            foreach (object connectionObject in (IEnumerable)connections)
            {
                object? network = null;
                try
                {
                    dynamic connection = connectionObject;
                    Guid adapterId = connection.GetAdapterId();
                    network = connection.GetNetwork();
                    dynamic dynamicNetwork = network;
                    int category = dynamicNetwork.GetCategory();
                    profiles[adapterId] = category switch
                    {
                        0 => NetworkProfile.Public,
                        1 => NetworkProfile.Private,
                        2 => NetworkProfile.DomainAuthenticated,
                        _ => NetworkProfile.Unknown,
                    };
                }
                catch (Exception exception) when (
                    exception is COMException or ArgumentException or InvalidCastException)
                {
                    // A connection can disappear while NLM is being enumerated.
                }
                finally
                {
                    ReleaseComObject(network);
                    ReleaseComObject(connectionObject);
                }
            }
        }
        catch (Exception exception) when (
            exception is COMException or InvalidCastException or
            TypeLoadException or MissingMethodException or ArgumentException)
        {
            // Fail closed: unknown profiles are never approved.
        }
        finally
        {
            ReleaseComObject(connections);
            ReleaseComObject(manager);
        }

        return profiles;
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            _ = Marshal.FinalReleaseComObject(value);
        }
    }
}
