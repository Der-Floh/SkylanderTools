using System.Net;
using System.Net.Sockets;

namespace VirtualSkylanderPortal.RPCS3;

/// <summary>Finds the address of RPCS3's portal server, which depends on the operating system.</summary>
internal static class Rpcs3EndPoint
{
    private const int Port = 28013;
    private const string SocketName = "rpcs3.skylanders.sock";

    /// <summary>The address RPCS3 listens on with its default settings: a TCP port on Windows, and a Unix
    /// socket in the user's runtime folder everywhere else.</summary>
    public static EndPoint Default => OperatingSystem.IsWindows()
        ? new IPEndPoint(IPAddress.Loopback, Port)
        : new UnixDomainSocketEndPoint(GetSocketPath());

    /// <summary>Creates a socket that can connect to <paramref name="endPoint"/>.</summary>
    public static Socket CreateSocket(EndPoint endPoint)
    {
        var protocol = endPoint is IPEndPoint ? ProtocolType.Tcp : ProtocolType.Unspecified;
        return new Socket(endPoint.AddressFamily, SocketType.Stream, protocol);
    }

    private static string GetSocketPath()
    {
        var folder = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        return Path.Combine(string.IsNullOrEmpty(folder) ? "/tmp" : folder, SocketName);
    }
}
