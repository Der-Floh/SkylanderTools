using System.Net;
using System.Net.Sockets;
using System.Text;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.RPCS3;

/// <summary>Sends single commands to RPCS3's portal server. Every command uses its own connection: one line
/// is sent, and the answer consists of data lines followed by <c>ok</c> or <c>error</c>.</summary>
/// <param name="endPoint">The address of the server.</param>
/// <param name="timeout">How long a command may take altogether.</param>
internal sealed class Rpcs3Client(EndPoint endPoint, TimeSpan timeout)
{
    private const string Success = "ok";
    private const string Failure = "error";

    private static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Sends <paramref name="command"/> and returns the data lines of the answer.</summary>
    /// <exception cref="VirtualPortalException">RPCS3 can't be reached or refused the command.</exception>
    public async Task<IReadOnlyList<string>> SendAsync(string command, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        using var socket = Rpcs3EndPoint.CreateSocket(endPoint);

        try
        {
            // Closing the socket ends whatever it is waiting for, on every framework.
            using (deadline.Token.Register(socket.Dispose))
                return await ExchangeAsync(socket, command).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SocketException or IOException or ObjectDisposedException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new VirtualPortalException("RPCS3 is offline or its Skylanders portal server is not enabled.", ex);
        }
    }

    private async Task<IReadOnlyList<string>> ExchangeAsync(Socket socket, string command)
    {
        await socket.ConnectAsync(endPoint).ConfigureAwait(false);
        using var stream = new NetworkStream(socket);

        // The server stops reading at the first line break. A second one would be left unread, which makes
        // Windows reset the connection before the answer arrives.
        var request = Utf8.GetBytes(command + '\n');
        await stream.WriteAsync(request, 0, request.Length).ConfigureAwait(false);

        using var reader = new StreamReader(stream, Utf8);
        var lines = new List<string>();
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            if (line.StartsWith(Failure, StringComparison.Ordinal))
                throw new VirtualPortalException($"RPCS3 refused the request: {line[Failure.Length..].Trim()}.");
            if (line == Success || line.StartsWith($"{Success} ", StringComparison.Ordinal))
                return lines;
            lines.Add(line);
        }
        throw new IOException("The server closed the connection without an answer.");
    }
}
