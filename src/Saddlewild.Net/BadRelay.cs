using System.Net;
using System.Net.Sockets;
using Saddlewild.Sim.Core;
namespace Saddlewild.Net;

/// <summary>Stands between real players and a real host and makes the line worse, for trying the finished game on a bad network.</summary>
public sealed class BadRelay : IDisposable
{
    readonly Socket _front = Open(); readonly IPEndPoint _host; readonly Dictionary<EndPoint, Socket> _lines = []; readonly PriorityQueue<(Socket By, EndPoint To, byte[] Data), long> _mail = new(); readonly byte[] _b = new byte[65536]; SimRandom _r = new(1);
    public float PingMs { get; init; } = 150;
    public float JitterMs { get; init; } = 20;
    public float Loss { get; init; } = 0.02f;
    public int Port => ((IPEndPoint)_front.LocalEndPoint!).Port;

    static Socket Open() => new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
    /// <param name="listen">Where players connect; 0 picks a free port. Only this machine can reach it.</param>
    public BadRelay(int listen, int hostPort) { _front.Bind(new IPEndPoint(IPAddress.Loopback, listen)); _host = new(IPAddress.Loopback, hostPort); }

    /// <summary>Passes on whatever is due. Call it every few milliseconds.</summary>
    public void Pump()
    {
        while (Read(_front, out var from, out var data))
        {
            if (!_lines.TryGetValue(from, out var line)) { line = _lines[from] = Open(); line.Bind(new IPEndPoint(IPAddress.Loopback, 0)); }
            Post(line, _host, data);
        }
        foreach (var (player, line) in _lines) while (Read(line, out _, out var data)) Post(_front, player, data);
        long now = Environment.TickCount64; while (_mail.TryPeek(out var m, out long at) && at <= now) { _mail.Dequeue(); try { m.By.SendTo(m.Data, m.To); } catch (SocketException) { } }
    }
    void Post(Socket by, EndPoint to, byte[] data) { if (_r.NextFloat() >= Loss) _mail.Enqueue((by, to, data), Environment.TickCount64 + (long)(PingMs / 2 + _r.NextFloat() * JitterMs)); }
    bool Read(Socket s, out EndPoint from, out byte[] data)
    {
        from = new IPEndPoint(IPAddress.Any, 0); data = [];
        try { if (s.Available == 0) return false; int n = s.ReceiveFrom(_b, ref from); data = _b.AsSpan(0, n).ToArray(); return true; }
        catch (SocketException) { return false; }
    }
    public void Dispose() { _front.Dispose(); foreach (var l in _lines.Values) l.Dispose(); }
}
