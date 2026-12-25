using System.Net;
using System.Net.Sockets;

namespace VirtualSkylanderPortal.RPCS3;

/// <summary>Finds the address of RPCS3's portal server, which depends on the operating system.</summary>
internal static class Rpcs3EndPoint
{
    private const int Port = 28013;
#if NET
    private const string SocketName = "rpcs3.skylanders.sock";
#endif

    /// <summary>The address RPCS3 listens on with its default settings: a TCP port on Windows, and a Unix
    /// socket in the user's runtime folder everywhere else.</summary>
    public static EndPoint Default
    {
        get
        {
#if NET
            if (!OperatingSystem.IsWindows())
                return new UnixDomainSocketEndPoint(GetSocketPath());
#endif
            return new IPEndPoint(IPAddress.Loopback, Port);
        }
    }

    /// <summary>Creates a socket that can connect to <paramref name="endPoint"/>.</summary>
    public static Socket CreateSocket(EndPoint endPoint)
    {
        var protocol = endPoint is IPEndPoint ? ProtocolType.Tcp : ProtocolType.Unspecified;
        return new Socket(endPoint.AddressFamily, SocketType.Stream, protocol);
    }

#if NET
    private static string GetSocketPath()
    {
        var variable = OperatingSystem.IsMacOS() ? "TMPDIR" : "XDG_RUNTIME_DIR";
        var folder = Environment.GetEnvironmentVariable(variable);
        return Path.Combine(string.IsNullOrEmpty(folder) ? "/tmp" : folder, SocketName);
    }
#endif
}
