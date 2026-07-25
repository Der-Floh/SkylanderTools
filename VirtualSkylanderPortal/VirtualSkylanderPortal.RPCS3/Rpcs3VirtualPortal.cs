using System.Net.Sockets;
using System.Text;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.RPCS3;

/// <summary>Feeds figures to RPCS3's built-in Skylander portal server over its line-based ASCII TCP
/// protocol (127.0.0.1:28013): one connection per command, request terminated by a newline, response
/// read until a line is exactly <c>ok</c>, starts with <c>ok </c> (load returns the assigned slot), or
/// starts with <c>error</c>. RPCS3 reads the passed <c>.sky</c> path and writes figure progress back
/// to it.</summary>
public sealed class Rpcs3VirtualPortal : IVirtualPortal
{
    private const string Host = "127.0.0.1";
    private const int Port = 28013;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);

    /// <inheritdoc />
    public string Name => "RPCS3";

    /// <inheritdoc />
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await SendCommandAsync("status", cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<int> PlaceAsync(string skyFilePath, int slot, CancellationToken cancellationToken = default)
    {
        var response = (await SendCommandAsync($"load {slot} {skyFilePath}", cancellationToken).ConfigureAwait(false)).Trim();
        if (response.StartsWith("ok ", StringComparison.Ordinal) && int.TryParse(response.Substring(3), out int assignedSlot))
            return assignedSlot;
        return -1;
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(int slot, CancellationToken cancellationToken = default)
        => (await SendCommandAsync($"remove {slot}", cancellationToken).ConfigureAwait(false)).Trim() == "ok";

    /// <inheritdoc />
    public async Task<bool> ClearAsync(CancellationToken cancellationToken = default)
        => (await SendCommandAsync("clear", cancellationToken).ConfigureAwait(false)).Trim() == "ok";

    private static async Task<string> SendCommandAsync(string command, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        await ConnectAsync(client, cancellationToken).ConfigureAwait(false);

        using var stream = client.GetStream();
        using var writer = new StreamWriter(stream, Encoding.ASCII) { AutoFlush = true };
        using var reader = new StreamReader(stream, Encoding.ASCII);

        await writer.WriteLineAsync(command).ConfigureAwait(false);

        var builder = new StringBuilder();
        string? line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
        {
            builder.AppendLine(line);
            if (line == "ok"
                || line.StartsWith("ok ", StringComparison.Ordinal)
                || line.StartsWith("error", StringComparison.Ordinal))
            {
                break;
            }
        }

        return builder.ToString();
    }

    // netstandard2.0's TcpClient.ConnectAsync has no timeout/cancellation overload, so race the connect
    // against a delay and tear the socket down if the delay wins.
    private static async Task ConnectAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var connectTask = client.ConnectAsync(Host, Port);
        var completed = await Task.WhenAny(connectTask, Task.Delay(ConnectTimeout, timeoutCts.Token)).ConfigureAwait(false);

        if (completed != connectTask)
        {
            client.Close();
            // Closing the socket faults the abandoned connect; observe it so it never surfaces as an
            // unobserved task exception (which the app would show as a stray error toast).
            _ = connectTask.ContinueWith(static t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            cancellationToken.ThrowIfCancellationRequested();
            throw new SocketException((int)SocketError.TimedOut);
        }

        timeoutCts.Cancel();
        await connectTask.ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose() { }
}
