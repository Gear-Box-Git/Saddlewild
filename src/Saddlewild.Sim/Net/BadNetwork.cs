using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Net;

/// <summary>A network inside one process, as good or as bad as asked, for tests and tuning. Seeded, so a bad run can be repeated.
/// Reliable messages arrive late rather than never, as they would after being sent again.</summary>
public sealed class BadNetwork(ulong seed = 1)
{
    /// <summary>Round trip, and how much later any one message may be.</summary>
    public float PingMs { get; set; }
    public float JitterMs { get; set; }
    /// <summary>Shares of messages from 0 to 1.</summary>
    public float Loss { get; set; }
    public float Duplicate { get; set; }
    /// <summary>Nothing gets through while true.</summary>
    public bool Cut { get; set; }
    public double Now { get; private set; }
    public long BytesToHost { get; private set; }
    public long BytesToClients { get; private set; }
    public int LargestUnreliable { get; private set; }

    sealed record Letter(double At, long Order, int From, Channel Channel, byte[] Data, uint Number);
    SimRandom _r = new(seed); long _order; int _peers;
    readonly Dictionary<int, End> _ends = [];

    public ITransport Host => _ends.TryGetValue(0, out var e) ? e : _ends[0] = new(this, 0);
    public ITransport Connect()
    {
        _ = Host; int id = ++_peers; var e = _ends[id] = new(this, id);
        e.Changes.Enqueue((Now + PingMs, 0, true)); _ends[0].Changes.Enqueue((Now + PingMs / 2, id, true)); return e;
    }
    public void Advance(double ms) => Now += ms;

    sealed class End(BadNetwork net, int me) : ITransport
    {
        public readonly Queue<(double At, int Peer, bool Joined)> Changes = new();
        readonly List<Letter> _box = []; readonly Dictionary<(int, Channel), double> _last = []; readonly Dictionary<(int, Channel), uint> _sent = [], _seen = [];
        public readonly HashSet<int> Gone = [];
        public event Action<int, bool>? PeerChanged;
        public int PingMs(int peer) => (int)net.PingMs;

        public void Send(int peer, Channel channel, ReadOnlySpan<byte> data)
        {
            // Clients call the host peer 0.
            if (Gone.Contains(peer) || !net._ends.TryGetValue(me == 0 ? peer : 0, out var to)) return;
            if (me == 0) net.BytesToClients += data.Length + 32; else net.BytesToHost += data.Length + 32;       // with address and transport headers
            bool reliable = channel is Channel.Events or Channel.Bulk; if (!reliable) net.LargestUnreliable = Math.Max(net.LargestUnreliable, data.Length);
            uint number = _sent[(peer, channel)] = _sent.GetValueOrDefault((peer, channel)) + 1;
            double delay = net.PingMs / 2 + net._r.NextFloat() * net.JitterMs;
            if (reliable)
            {
                while (net._r.NextFloat() < net.Loss) delay += net.PingMs * 1.5 + 25;
                double at = Math.Max(net.Now + delay, _last.GetValueOrDefault((peer, channel))); _last[(peer, channel)] = at;
                to._box.Add(new(at, net._order++, me, channel, data.ToArray(), number)); return;
            }
            if (net.Cut || net._r.NextFloat() < net.Loss) return;
            var letter = new Letter(net.Now + delay, net._order++, me, channel, data.ToArray(), number); to._box.Add(letter);
            if (net._r.NextFloat() < net.Duplicate) to._box.Add(letter with { At = letter.At + net._r.NextFloat() * 30, Order = net._order++ });
        }

        public bool TryReceive(out int peer, out Channel channel, out ReadOnlyMemory<byte> data)
        {
            (peer, channel, data) = (0, 0, default);
            while (true)
            {
                int best = -1;
                for (int i = 0; i < _box.Count; i++)
                    if (_box[i].At <= net.Now && !(net.Cut && _box[i].Channel >= Channel.Events) && (best < 0 || (_box[i].At, _box[i].Order).CompareTo((_box[best].At, _box[best].Order)) < 0)) best = i;
                if (Changes.Count > 0 && Changes.Peek() is var c && c.At <= net.Now && (best < 0 || c.At < _box[best].At || c.Joined && c.At == _box[best].At))
                {
                    Changes.Dequeue(); if (!c.Joined) Gone.Add(c.Peer); PeerChanged?.Invoke(c.Peer, c.Joined); continue;
                }
                if (best < 0) return false;
                var l = _box[best]; _box.RemoveAt(best); if (Gone.Contains(l.From)) continue;
                if (l.Channel == Channel.Snapshot) { if (l.Number <= _seen.GetValueOrDefault((l.From, l.Channel))) continue; _seen[(l.From, l.Channel)] = l.Number; }
                (peer, channel, data) = (l.From, l.Channel, l.Data); return true;
            }
        }
        public void Drop(int peer)
        {
            if (!Gone.Add(peer)) return;
            if (net._ends.TryGetValue(me == 0 ? peer : 0, out var other)) other.Changes.Enqueue((Math.Max(net.Now + net.PingMs / 2 + net.JitterMs, _last.GetValueOrDefault((peer, Channel.Events))), me, false));
        }
        public void Dispose() { if (me != 0) Drop(0); else foreach (int id in net._ends.Keys.ToArray()) if (id != 0) Drop(id); }
    }
}
