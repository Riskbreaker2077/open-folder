using System.Buffers.Binary;
using System.Net;
using System.Runtime.InteropServices;

namespace OpenFolder.App.Windows.Networking;

internal static partial class DnsServiceInterop
{
    private const uint DnsRequestPending = 9506;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void RegisterComplete(
        uint status,
        IntPtr queryContext,
        IntPtr instance);

    internal sealed class Registration : IAsyncDisposable
    {
        private readonly RegisterComplete callback;
        private readonly IntPtr instanceName;
        private readonly IntPtr hostName;
        private readonly IntPtr ipv4Address;
        private readonly IntPtr instance;
        private readonly IntPtr request;
        private TaskCompletionSource<uint>? completion;
        private bool registered;
        private bool disposed;

        internal bool IsRegistered => registered;

        internal Registration(
            string alias,
            IPAddress address,
            int port,
            int interfaceIndex)
        {
            byte[] addressBytes = address.GetAddressBytes();
            uint hostOrderAddress = BinaryPrimitives.ReadUInt32BigEndian(addressBytes);
            instanceName = Marshal.StringToHGlobalUni(
                "Open Folder._http._tcp.local");
            hostName = Marshal.StringToHGlobalUni($"{alias}.local");
            ipv4Address = Marshal.AllocHGlobal(sizeof(uint));
            Marshal.WriteInt32(ipv4Address, unchecked((int)hostOrderAddress));

            var service = new DnsServiceInstance
            {
                InstanceName = instanceName,
                HostName = hostName,
                Ipv4Address = ipv4Address,
                Ipv6Address = IntPtr.Zero,
                Port = checked((ushort)port),
                Priority = 0,
                Weight = 0,
                PropertyCount = 0,
                Keys = IntPtr.Zero,
                Values = IntPtr.Zero,
                InterfaceIndex = checked((uint)interfaceIndex),
            };
            instance = Marshal.AllocHGlobal(Marshal.SizeOf<DnsServiceInstance>());
            Marshal.StructureToPtr(service, instance, fDeleteOld: false);

            callback = OnComplete;
            var registrationRequest = new DnsServiceRegisterRequest
            {
                Version = 1,
                InterfaceIndex = checked((uint)interfaceIndex),
                ServiceInstance = instance,
                CompletionCallback = Marshal.GetFunctionPointerForDelegate(callback),
                QueryContext = IntPtr.Zero,
                Credentials = IntPtr.Zero,
                UnicastEnabled = 0,
            };
            request = Marshal.AllocHGlobal(
                Marshal.SizeOf<DnsServiceRegisterRequest>());
            Marshal.StructureToPtr(registrationRequest, request, fDeleteOld: false);
        }

        internal async Task<bool> RegisterAsync(
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            completion = NewCompletion();
            uint result = DnsServiceRegister(request, IntPtr.Zero);
            if (result != DnsRequestPending)
            {
                return false;
            }

            uint status = await completion.Task.WaitAsync(timeout, cancellationToken);
            registered = status == 0;
            return registered;
        }

        internal async Task UnregisterAsync(
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            if (!registered)
            {
                return;
            }

            completion = NewCompletion();
            uint result = DnsServiceDeRegister(request, IntPtr.Zero);
            if (result == DnsRequestPending)
            {
                _ = await completion.Task.WaitAsync(timeout, cancellationToken);
            }

            registered = false;
        }

        public async ValueTask DisposeAsync()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            try
            {
                await UnregisterAsync(
                    TimeSpan.FromSeconds(3),
                    CancellationToken.None);
            }
            catch (Exception exception) when (
                exception is TimeoutException or OperationCanceledException)
            {
                // Registration is tied to process lifetime; best effort on timeout.
            }
            finally
            {
                Marshal.FreeHGlobal(request);
                Marshal.FreeHGlobal(instance);
                Marshal.FreeHGlobal(ipv4Address);
                Marshal.FreeHGlobal(hostName);
                Marshal.FreeHGlobal(instanceName);
                GC.KeepAlive(callback);
            }
        }

        private static TaskCompletionSource<uint> NewCompletion()
        {
            return new TaskCompletionSource<uint>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private void OnComplete(uint status, IntPtr queryContext, IntPtr copiedInstance)
        {
            if (copiedInstance != IntPtr.Zero)
            {
                DnsServiceFreeInstance(copiedInstance);
            }

            completion?.TrySetResult(status);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DnsServiceInstance
    {
        public IntPtr InstanceName;
        public IntPtr HostName;
        public IntPtr Ipv4Address;
        public IntPtr Ipv6Address;
        public ushort Port;
        public ushort Priority;
        public ushort Weight;
        public uint PropertyCount;
        public IntPtr Keys;
        public IntPtr Values;
        public uint InterfaceIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DnsServiceRegisterRequest
    {
        public uint Version;
        public uint InterfaceIndex;
        public IntPtr ServiceInstance;
        public IntPtr CompletionCallback;
        public IntPtr QueryContext;
        public IntPtr Credentials;
        public int UnicastEnabled;
    }

    [LibraryImport("dnsapi.dll")]
    private static partial uint DnsServiceRegister(IntPtr request, IntPtr cancel);

    [LibraryImport("dnsapi.dll")]
    private static partial uint DnsServiceDeRegister(IntPtr request, IntPtr cancel);

    [LibraryImport("dnsapi.dll")]
    private static partial void DnsServiceFreeInstance(IntPtr instance);
}
