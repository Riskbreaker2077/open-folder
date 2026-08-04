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
                INetwork? network = null;
                try
                {
                    var connection = (INetworkConnection)connectionObject;
                    Guid adapterId = connection.GetAdapterId();
                    network = connection.GetNetwork();
                    int category = network.GetCategory();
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

    [ComImport]
    [Guid("DCB00005-570F-4A9B-8D69-199FDBA5723B")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface INetworkConnection
    {
        [DispId(1)]
        [return: MarshalAs(UnmanagedType.Interface)]
        INetwork GetNetwork();

        [DispId(2)]
        [return: MarshalAs(UnmanagedType.VariantBool)]
        bool IsConnectedToInternet();

        [DispId(3)]
        [return: MarshalAs(UnmanagedType.VariantBool)]
        bool IsConnected();

        [DispId(4)]
        int GetConnectivity();

        [DispId(5)]
        Guid GetConnectionId();

        [DispId(6)]
        Guid GetAdapterId();

        [DispId(7)]
        int GetDomainType();
    }

    [ComImport]
    [Guid("DCB00002-570F-4A9B-8D69-199FDBA5723B")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface INetwork
    {
        [DispId(1)]
        [return: MarshalAs(UnmanagedType.BStr)]
        string GetName();

        [DispId(2)]
        void SetName([MarshalAs(UnmanagedType.BStr)] string name);

        [DispId(3)]
        [return: MarshalAs(UnmanagedType.BStr)]
        string GetDescription();

        [DispId(4)]
        void SetDescription([MarshalAs(UnmanagedType.BStr)] string description);

        [DispId(5)]
        Guid GetNetworkId();

        [DispId(6)]
        int GetDomainType();

        [DispId(7)]
        [return: MarshalAs(UnmanagedType.Interface)]
        object GetNetworkConnections();

        [DispId(8)]
        void GetTimeCreatedAndConnected(
            out uint lowDateTimeCreated,
            out uint highDateTimeCreated,
            out uint lowDateTimeConnected,
            out uint highDateTimeConnected);

        [DispId(9)]
        [return: MarshalAs(UnmanagedType.VariantBool)]
        bool IsConnectedToInternet();

        [DispId(10)]
        [return: MarshalAs(UnmanagedType.VariantBool)]
        bool IsConnected();

        [DispId(11)]
        int GetConnectivity();

        [DispId(12)]
        int GetCategory();

        [DispId(13)]
        void SetCategory(int category);
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            _ = Marshal.FinalReleaseComObject(value);
        }
    }
}
