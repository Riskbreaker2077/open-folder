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
        private readonly IntPtr instance;
        private readonly IntPtr request;
        private TaskCompletionSource<uint>? completion;
        private bool registered;
        private bool disposed;

        internal bool IsRegistered => registered;

        internal Registration(
            string computerName,
            IPAddress address,
            int port,
            int interfaceIndex)
        {
            byte[] addressBytes = address.GetAddressBytes();
            IntPtr ipv4Address = Marshal.AllocHGlobal(sizeof(uint));
            try
            {
                Marshal.Copy(addressBytes, 0, ipv4Address, addressBytes.Length);
                instance = DnsServiceConstructInstance(
                    $"Open Folder-{computerName}._http._tcp.local",
                    $"{computerName}.local",
                    ipv4Address,
                    IntPtr.Zero,
                    checked((ushort)port),
                    0,
                    0,
                    0,
                    IntPtr.Zero,
                    IntPtr.Zero);
            }
            finally
            {
                Marshal.FreeHGlobal(ipv4Address);
            }

            if (instance == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "Windows could not construct the mDNS service instance.");
            }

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
                DnsServiceFreeInstance(instance);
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

    [LibraryImport(
        "dnsapi.dll",
        StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr DnsServiceConstructInstance(
        string serviceName,
        string hostName,
        IntPtr ipv4Address,
        IntPtr ipv6Address,
        ushort port,
        ushort priority,
        ushort weight,
        uint propertyCount,
        IntPtr keys,
        IntPtr values);

    [LibraryImport("dnsapi.dll")]
    private static partial uint DnsServiceDeRegister(IntPtr request, IntPtr cancel);

    [LibraryImport("dnsapi.dll")]
    private static partial void DnsServiceFreeInstance(IntPtr instance);
}
