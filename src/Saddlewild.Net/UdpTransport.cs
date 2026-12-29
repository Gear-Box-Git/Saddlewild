using System.Net;
using System.Net.Sockets;
using LiteNetLib;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Net;
using Channel = Saddlewild.Sim.Net.Channel;
namespace Saddlewild.Net;

/// <summary>Real UDP by LiteNetLib. Everything happens inside TryReceive, on the thread that runs the game.</summary>
public sealed class UdpTransport : ITransport
{
    const string Key = "saddlewild";
    readonly EventBasedNetListener _ears = new(); readonly NetManager _net; readonly Queue<(int Peer, Channel Channel, NetPacketReader Data)> _box = new(); readonly Queue<(int, bool)> _changes = new(); NetPacketReader? _open;
    readonly Dictionary<int, NetPeer> _peers = []; readonly List<(int Peer, long At)> _leaving = [];
    public event Action<int, bool>? PeerChanged;
    public int Port => _net.LocalPort;

    UdpTransport(int most)
    {
        // Two extra places let a full host answer in words instead of silence.
        _net = new(_ears) { ChannelsCount = 4, AutoRecycle = false, UpdateTime = 5, DisconnectTimeout = 8000, MaxConnectAttempts = 12, IPv6Enabled = true };
        _ears.ConnectionRequestEvent += r => { if (_net.ConnectedPeersCount < most) r.AcceptIfKey(Key); else r.Reject(); };
        _ears.PeerConnectedEvent += p => { _peers[p.Id] = p; _changes.Enqueue((p.Id, true)); };
        _ears.PeerDisconnectedEvent += (p, _) => { if (p is not null) _peers.Remove(p.Id); _changes.Enqueue((p?.Id ?? 0, false)); };      // null when the name was never found
        _ears.NetworkReceiveEvent += (p, data, channel, _) => { if (channel < 4 && data.AvailableBytes > 0) _box.Enqueue((p.Id, (Channel)channel, data)); else data.Recycle(); };
    }

    public static UdpTransport Listen(int port = Protocol.DefaultPort)
    {
        var t = new UdpTransport(SimConst.MaxPlayers + 2);
        if (!t._net.Start(port)) throw new IOException($"Port {port} is already in use.");
        return t;
    }
    public static UdpTransport Join(string address)
    {
        var (host, port) = Split(address); var t = new UdpTransport(0); if (!t._net.Start()) throw new IOException("Could not open a network port.");
        try { t._net.Connect(host, port, Key); } catch (Exception e) when (e is SocketException or ArgumentException) { t._net.Stop(); throw new IOException($"Could not find {host}.", e); }
        return t;
    }
    /// <summary>Accepts name, name:port, 1.2.3.4:port, an IPv6 address, and [IPv6]:port.</summary>
    public static (string Host, int Port) Split(string address)
    {
        address = address.Trim(); int colon = address.LastIndexOf(':');
        if (IPAddress.TryParse(address, out var whole) && (whole.AddressFamily == AddressFamily.InterNetwork || !address.StartsWith('['))) return (address, Protocol.DefaultPort);
        if (colon < 0 || address.EndsWith(']')) return (address.Trim('[', ']'), Protocol.DefaultPort);
        if (!int.TryParse(address[(colon + 1)..], out int port) || port is < 1 or > 65535 || colon == 0) throw new IOException($"\"{address}\" is not an address.");
        return (address[..colon].Trim('[', ']'), port);
    }

    public void Send(int peer, Channel channel, ReadOnlySpan<byte> data)
    {
        if (!_peers.TryGetValue(peer, out var to)) return;
        to.Send(data, (byte)channel, channel switch { Channel.Input => DeliveryMethod.Unreliable, Channel.Snapshot => DeliveryMethod.Sequenced, _ => DeliveryMethod.ReliableOrdered });
    }
    public bool TryReceive(out int peer, out Channel channel, out ReadOnlyMemory<byte> data)
    {
        _open?.Recycle(); _open = null; if (_box.Count == 0) _net.PollEvents();
        for (int i = _leaving.Count - 1; i >= 0; i--) if (Environment.TickCount64 >= _leaving[i].At) { if (_peers.TryGetValue(_leaving[i].Peer, out var gone)) _net.DisconnectPeer(gone); _leaving.RemoveAt(i); }
        while (_changes.Count > 0 && (_box.Count == 0 || _changes.Peek().Item2)) { var (id, joined) = _changes.Dequeue(); PeerChanged?.Invoke(id, joined); }
        if (_box.Count == 0) { (peer, channel, data) = (0, 0, default); return false; }
        (peer, channel, _open) = _box.Dequeue(); data = _open.GetRemainingBytesMemory(); return true;
    }
    /// <summary>Waits a second first, so the last words arrive.</summary>
    public void Drop(int peer) { if (_peers.ContainsKey(peer)) _leaving.Add((peer, Environment.TickCount64 + 1000)); }
    public int PingMs(int peer) => _peers.TryGetValue(peer, out var p) ? p.RoundTripTime : 0;
    /// <summary>Waits up to a second for those being dropped to hang up themselves, which they do on hearing the last words. A lost packet is sent again meanwhile.</summary>
    public void Dispose()
    {
        _open?.Recycle(); _open = null; long until = Environment.TickCount64 + 1000;
        while (Environment.TickCount64 < until && _leaving.Any(l => _peers.ContainsKey(l.Peer))) { _net.PollEvents(); while (_box.TryDequeue(out var late)) late.Data.Recycle(); Thread.Sleep(5); }
        _net.Stop(true);
    }
}
