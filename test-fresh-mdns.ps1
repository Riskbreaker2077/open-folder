$code = @"
using System;
using System.Runtime.InteropServices;
using System.Threading;

public static class MdnsTest
{
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    public delegate void RegisterComplete(uint status, IntPtr queryContext, IntPtr instance);

    [StructLayout(LayoutKind.Sequential)]
    public struct DnsServiceRegisterRequest
    {
        public uint Version;
        public uint InterfaceIndex;
        public IntPtr ServiceInstance;
        public IntPtr CompletionCallback;
        public IntPtr QueryContext;
        public IntPtr Credentials;
        public int UnicastEnabled;
    }

    [DllImport("dnsapi.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr DnsServiceConstructInstance(
        string serviceName, string hostName, IntPtr ip4, IntPtr ip6,
        ushort port, ushort priority, ushort weight,
        uint propertyCount, IntPtr keys, IntPtr values);

    [DllImport("dnsapi.dll")]
    public static extern uint DnsServiceRegister(IntPtr request, IntPtr cancel);

    public static RegisterComplete KeepAlive;
    public static ManualResetEvent Done = new ManualResetEvent(false);
    public static uint LastStatus = 9999;

    public static void Callback(uint status, IntPtr ctx, IntPtr inst)
    {
        LastStatus = status;
        Done.Set();
    }

    public static string Register(string service, string host, string ip, ushort port, uint ifIndex)
    {
        byte[] addr = System.Net.IPAddress.Parse(ip).GetAddressBytes();
        IntPtr pAddr = Marshal.AllocHGlobal(4);
        Marshal.Copy(addr, 0, pAddr, 4);
        IntPtr inst = DnsServiceConstructInstance(service, host, pAddr, IntPtr.Zero, port, 0, 0, 0, IntPtr.Zero, IntPtr.Zero);
        Marshal.FreeHGlobal(pAddr);
        if (inst == IntPtr.Zero) { return "ConstructInstance devolvio NULL"; }
        KeepAlive = Callback;
        DnsServiceRegisterRequest req = new DnsServiceRegisterRequest();
        req.Version = 1;
        req.InterfaceIndex = ifIndex;
        req.ServiceInstance = inst;
        req.CompletionCallback = Marshal.GetFunctionPointerForDelegate(KeepAlive);
        req.UnicastEnabled = 0;
        IntPtr pReq = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(DnsServiceRegisterRequest)));
        Marshal.StructureToPtr(req, pReq, false);
        uint r = DnsServiceRegister(pReq, IntPtr.Zero);
        if (r != 9506) { return "DnsServiceRegister fallo inmediato: " + r; }
        bool signaled = Done.WaitOne(8000);
        if (!signaled) { return "TIMEOUT esperando callback (8s)"; }
        return "Callback status: " + LastStatus + (LastStatus == 0 ? " (EXITO)" : " (ERROR)");
    }
}
"@
Add-Type -TypeDefinition $code

$wifi = Get-NetIPAddress -AddressFamily IPv4 -InterfaceAlias "Wi-Fi"
$wifiIp = $wifi.IPAddress
$ifIndex = [uint32]$wifi.InterfaceIndex
$suffix = Get-Random -Maximum 9999
$host2 = "prueba$suffix"
Write-Host "Registrando PruebaClaude$suffix._http._tcp.local -> $host2.local ($wifiIp puerto 9999, ifIndex $ifIndex)"
$result = [MdnsTest]::Register("PruebaClaude$suffix._http._tcp.local", "$host2.local", $wifiIp, 9999, $ifIndex)
Write-Host "Resultado registro: $result"

Start-Sleep -Seconds 4

function Invoke-MdnsQuery {
    param([string[]]$Labels, [uint16]$Type, [string]$Tag)
    $local = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Parse($wifiIp), 0)
    $udp = New-Object System.Net.Sockets.UdpClient($local)
    $udp.Client.ReceiveTimeout = 3000
    $packet = New-Object System.Collections.Generic.List[byte]
    $packet.AddRange([byte[]](0,0, 0,0, 0,1, 0,0, 0,0, 0,0))
    foreach ($label in $Labels) {
        $packet.Add([byte]$label.Length)
        $packet.AddRange([System.Text.Encoding]::ASCII.GetBytes($label))
    }
    $packet.Add(0)
    $packet.Add([byte]($Type -shr 8)); $packet.Add([byte]($Type -band 0xFF))
    $packet.AddRange([byte[]](0,1))
    $dest = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Parse("224.0.0.251"), 5353)
    [void]$udp.Send($packet.ToArray(), $packet.Count, $dest)
    $remote = New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Any, 0)
    try {
        $r = $udp.Receive([ref]$remote)
        Write-Host ("{0}: RESPUESTA de {1} ({2} bytes)" -f $Tag, $remote.Address, $r.Length)
    } catch {
        Write-Host ("{0}: SIN RESPUESTA" -f $Tag)
    }
    $udp.Close()
}

Invoke-MdnsQuery -Labels @($host2,"local") -Type 1 -Tag "A $host2.local"
Invoke-MdnsQuery -Labels @("PruebaClaude$suffix","_http","_tcp","local") -Type 33 -Tag "SRV PruebaClaude$suffix"
ping -4 -n 1 "$host2.local" | Select-String "Haciendo ping|Respuesta|no pudo"
