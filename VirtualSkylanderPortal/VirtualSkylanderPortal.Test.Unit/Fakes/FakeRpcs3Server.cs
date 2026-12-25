using System.Net;
using System.Net.Sockets;
using System.Text;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Talks like RPCS3's portal server: it reads one line per connection, leaves everything after the
/// line break unread, answers and closes the connection.</summary>
internal sealed class FakeRpcs3Server : IDisposable
{
    private readonly Socket _listener;
    private readonly string? _answer;
    private readonly string? _socketPath;

    public EndPoint EndPoint { get; }

    public List<string> Commands { get; } = [];

    public int UnreadBytes { get; private set; }

    /// <param name="useUnixSocket">Whether to listen on a Unix socket instead of a TCP port.</param>
    /// <param name="answer">The answer to every command, or <see langword="null"/> to never answer.</param>
    public FakeRpcs3Server(bool useUnixSocket, string? answer)
    {
        _answer = answer;
        _socketPath = useUnixSocket ? Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sock") : null;
        _listener = useUnixSocket
            ? new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified)
            : new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        _listener.Bind(useUnixSocket ? new UnixDomainSocketEndPoint(_socketPath!) : new IPEndPoint(IPAddress.Loopback, 0));
        _listener.Listen();
        EndPoint = _listener.LocalEndPoint!;
        _ = ServeAsync();
    }

    public void Dispose()
    {
        _listener.Dispose();
        if (_socketPath is not null)
            File.Delete(_socketPath);
    }

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptAsync();
                Commands.Add(await ReadCommandAsync(client));
                UnreadBytes += client.Available;
                if (_answer is null)
                    continue;

                await client.SendAsync(Encoding.UTF8.GetBytes(_answer));
                client.Dispose();
            }
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            // The test is over.
        }
    }

    private static async Task<string> ReadCommandAsync(Socket client)
    {
        var command = new List<byte>();
        var next = new byte[1];
        while (await client.ReceiveAsync(next) > 0 && next[0] is not (byte)'\n' and not (byte)'\r')
            command.Add(next[0]);
        return Encoding.UTF8.GetString([.. command]);
    }
}
