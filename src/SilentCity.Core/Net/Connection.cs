using System.Collections.Concurrent;
using System.Net.Sockets;

namespace SilentCity.Core.Net;

/// <summary>
/// One TCP connection carrying length-prefixed messages ([ushort length][type][payload]).
/// A background task reads into a queue; the game thread polls it. Sending is thread-safe.
/// TCP keeps this simple and dependency-free; the class is the only place to change for UDP later.
/// </summary>
public sealed class Connection : IDisposable
{
    private readonly TcpClient _tcp;
    private readonly NetworkStream _stream;
    private readonly ConcurrentQueue<byte[]> _incoming = new();
    private readonly object _sendLock = new();
    private readonly CancellationTokenSource _cts = new();
    private volatile bool _closed;

    public string Remote { get; }
    public bool Connected => !_closed;
    public long BytesSent { get; private set; }
    public long BytesReceived { get; private set; }

    public Connection(TcpClient tcp)
    {
        _tcp = tcp;
        _tcp.NoDelay = true; // small game messages must not wait for each other
        _tcp.SendTimeout = 3000; // a stuck peer is dropped instead of holding up the server
        _stream = tcp.GetStream();
        Remote = tcp.Client.RemoteEndPoint?.ToString() ?? "?";
        _ = Task.Run(ReadLoop);
    }

    public static async Task<Connection> ConnectAsync(string host, int port, int timeoutMs = 5000)
    {
        var tcp = new TcpClient();
        using var cts = new CancellationTokenSource(timeoutMs);
        await tcp.ConnectAsync(host, port, cts.Token);
        return new Connection(tcp);
    }

    /// <summary>"host" or "host:port".</summary>
    public static (string Host, int Port) ParseAddress(string address)
    {
        address = address.Trim();
        var colon = address.LastIndexOf(':');
        if (colon > 0 && int.TryParse(address[(colon + 1)..], out var port) && port is > 0 and < 65536)
            return (address[..colon], port);
        return (address.Length == 0 ? "127.0.0.1" : address, Protocol.DefaultPort);
    }

    private async Task ReadLoop()
    {
        var header = new byte[2];
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                await _stream.ReadExactlyAsync(header, _cts.Token);
                var length = header[0] | (header[1] << 8);
                if (length == 0 || length > Protocol.MaxMessage) break; // garbage: drop the connection
                var body = new byte[length];
                await _stream.ReadExactlyAsync(body, _cts.Token);
                BytesReceived += length + 2;
                _incoming.Enqueue(body);
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or EndOfStreamException)
        {
            // closed
        }
        Close();
    }

    public bool TryReceive(out byte[] message) => _incoming.TryDequeue(out message!);

    public void Send(MsgWriter message) => Send(message.ToArray());

    public void Send(byte[] payload)
    {
        if (_closed || payload.Length == 0 || payload.Length > Protocol.MaxMessage) return;
        var frame = new byte[payload.Length + 2];
        frame[0] = (byte)(payload.Length & 0xFF);
        frame[1] = (byte)(payload.Length >> 8);
        payload.CopyTo(frame, 2);
        try
        {
            lock (_sendLock)
            {
                _stream.Write(frame);
                BytesSent += frame.Length;
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            Close();
        }
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _cts.Cancel();
        try { _tcp.Close(); } catch (SocketException) { }
    }

    public void Dispose() => Close();
}
