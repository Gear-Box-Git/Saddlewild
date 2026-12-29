using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Save;
namespace Saddlewild.Sim.Net;

/// <summary>Owns the world and lets others in. Solo play is this class with no transport; the console server is this class with no local hero.</summary>
public sealed class NetHost : ISession
{
    const int Ring = 128, FarSeen = 120, FarForgotten = 150, PatienceTicks = 60 * 15, MostWaiting = 256;
    const float CommandsAtOnce = 20, CommandsPerTick = 0.5f;
    enum Stage : byte { New, Checking, Playing }

    sealed class Peer
    {
        public int Id; public Stage Stage; public JoinRequest? Asked; public Hero? Hero; public Mount? Mount; public uint Since;
        public readonly SentInput[] Inputs = new SentInput[Ring]; public readonly bool[] Has = new bool[Ring];
        public uint Newest; public SentInput Last; public Buttons Rescue; public int Missed, Margin = NoMargin; public float Behind;
        public readonly Dictionary<EntityId, float> Known = []; public readonly Queue<(uint Number, IHeroCommand Command)> Commands = new(); public float Allowance; public int BagSent = -1, ChestSent = -1; public uint HomeAt, Gap = Protocol.KeepGapSeconds * SimConst.TicksPerSecond; public bool Owed;
    }
    const int NoMargin = 127;

    ITransport? _net; readonly SimWorld _world; readonly Hero? _me; readonly LagPolicy _lag = new(); readonly ActorCodec _codec; readonly WireWriter _w = new(), _one = new();
    readonly SortedDictionary<int, Peer> _peers = []; readonly List<int> _leaving = []; readonly List<(float Want, Actor Actor)> _order = []; readonly List<EntityId> _gone = [];
    readonly Func<SimWorld, JoinRequest, (Hero, Mount?)> _spawn; readonly int _seats; ulong _terrain; uint _lastShot;

    public SessionState State { get; private set; } = SessionState.Playing;
    public string? Ended { get; private set; }
    public SimWorld World => _world;
    SimWorld? ISession.World => _world;
    public Hero? Me => _me;
    public float Rate => 1;
    public int PingMs => 0;
    public Guid WorldId { get; init; } = Guid.NewGuid();
    public LagPolicy Lag => _lag;
    /// <summary>One line for each thing the owner of a server would want to know.</summary>
    public event Action<string>? Log;
    /// <summary>Ticks for which a player's input had not arrived in time.</summary>
    public int LateInputs { get; private set; }
    public IEnumerable<(string Name, int PingMs)> Players => _peers.Values.Where(p => p.Hero is not null).Select(p => (p.Hero!.Name, _net!.PingMs(p.Id)));

    /// <summary>What an invite must carry to be let in, or 0 to let in anyone who finds the address.</summary>
    public uint Key { get; set; }
    /// <summary>Everyone who joined.</summary>
    public IEnumerable<Hero> Guests => _peers.Values.Where(p => p.Hero is not null).Select(p => p.Hero!);
    readonly HashSet<Guid> _unwelcome = [];
    /// <summary>Sends a guest home with everything they earned. The same character cannot come back while this world stays open.</summary>
    public bool Dismiss(EntityId guest, string why = "The host removed you from this world.")
    {
        foreach (var p in _peers.Values)
            if (p.Hero is { } h && h.Id == guest && !_leaving.Contains(p.Id)) { if (h.Character != default) _unwelcome.Add(h.Character); Log?.Invoke($"{h.Name} was removed"); Goodbye(p, why); return true; }
        return false;
    }
    /// <summary>The character first, then the reason, on the same channel, so that neither is lost.</summary>
    readonly Dictionary<Guid, SavedPlace> _stood = [];
    void Goodbye(Peer p, string why) { Return(p, Channel.Events); _w.Clear(); _w.U8((byte)Msg.Closing); _w.Text(why); _net!.Send(p.Id, Channel.Events, _w.Written); _leaving.Add(p.Id); }

    /// <param name="me">The player at this machine, or null for a server without one.</param>
    /// <param name="spawn">Makes the hero and mount for someone who joins.</param>
    public NetHost(SimWorld world, Hero? me = null, ITransport? net = null, Func<SimWorld, JoinRequest, (Hero, Mount?)>? spawn = null)
    {
        _world = world; _me = me; _spawn = spawn ?? DefaultSpawn; _codec = new(world.Context.Content); _seats = SimConst.MaxPlayers - (me is null ? 0 : 1);
        if (net is not null) Open(net);
    }

    /// <summary>True once others may join, whether or not anyone has.</summary>
    public bool IsOpen => _net is not null;
    /// <summary>Lets others into a world that is already being played.</summary>
    public void Open(ITransport net)
    {
        if (_net is not null) throw new InvalidOperationException("This world is already open.");
        _net = net; _world.Context.Lag = _lag; _terrain = WorldCheck.TerrainHash(_world.Terrain.Generator, _world.Terrain.Seed); net.PeerChanged += Changed;
    }

    static (Hero, Mount?) DefaultSpawn(SimWorld w, JoinRequest r)
    {
        int n = 0; foreach (var a in w.Context.Actors) if (a is Hero) n++;
        var h = w.AddHero(r.Class, FirstField.HeroLevel, w.OnGround(n * 1.6f - 2.4f, 5.5f)); FirstField.Gift(h); return (h, w.AddMount("mount.emberjack", h, w.OnGround(n * 1.6f - 2.4f, 8.5f)));
    }

    public uint Do(IHeroCommand command)
    {
        if (_me is null) return 0;
        _mine.Add(command); return _me.LastCommand + (uint)_mine.Count;
    }
    readonly List<IHeroCommand> _mine = [];

    public void Step(in InputFrame input)
    {
        if (State == SessionState.Ended) return;
        var ctx = _world.Context;
        if (_net is not null) Receive();
        if (_me is not null) { _me.Input = input with { Tick = ctx.Tick + 1 }; foreach (var c in _mine) { ctx.Commands.Add((_me, c)); _me.LastCommand++; } _mine.Clear(); }
        foreach (var p in _peers.Values) if (p.Hero is { } h)
            {
                Feed(p, ctx.Tick + 1); p.Allowance = MathF.Min(CommandsAtOnce, p.Allowance + CommandsPerTick);
                while (p.Allowance >= 1 && p.Commands.TryDequeue(out var c)) { p.Allowance--; ctx.Commands.Add((h, c.Command)); h.LastCommand = c.Number; }
            }
        _lag.BeginTick(); _world.Step(); _lag.EndTick(ctx);
        if (_net is null) return;
        foreach (var p in _peers.Values)
        {
            if (p.Stage != Stage.Playing) { if (ctx.Tick - p.Since > PatienceTicks) { Refuse(p, "The host waited too long for an answer."); } continue; }
            Tell(p); Pack(p); if ((ctx.Tick + (uint)p.Id) % Protocol.TicksPerSnapshot == 0) Show(p);
            bool traded = false; foreach (var e in ctx.Events) { traded |= e is Items.TradeEnded { Made: true } t && t.Hero == p.Hero!.Id; p.Owed |= Autosave.Matters(e, p.Hero!); }
            uint since = ctx.Tick - Math.Max(p.HomeAt, p.Since);
            if (traded) Return(p, Channel.Events);          // so that a lost connection cannot leave a thing with both
            else if (since >= Math.Max(p.Gap, Protocol.KeepEverySeconds * SimConst.TicksPerSecond) || p.Owed && since >= p.Gap) Return(p, Channel.Bulk);          // soon after anything that would hurt to lose
        }
        foreach (var s in ctx.Projectiles) _lastShot = Math.Max(_lastShot, s.Id.Value);
        Clear();
    }

    // ---- who is here ----

    void Changed(int id, bool joined)
    {
        if (joined) _peers[id] = new() { Id = id, Since = _world.Context.Tick };
        else if (_peers.TryGetValue(id, out var p)) { if (p.Hero is not null) Log?.Invoke($"{p.Hero.Name} left"); Remove(p); }
    }

    void Remove(Peer p)
    {
        _peers.Remove(p.Id); if (p.Hero is not { } h) return;
        if (h.Character != default) _stood[h.Character] = HeroSave.PlaceOf(h, WorldId);
        var ctx = _world.Context; _lag.SetDelay(h.Id, 0); h.Health = 0; Mounts.SecondSeat.GetOff(h); foreach (var a in ctx.Actors) if (a is Mount { Passenger: { } friend } mine && mine.Owner == h) Mounts.SecondSeat.SetDown(ctx, friend);
        foreach (var a in ctx.Actors) if (a is Enemy e && e.Target == h) { e.Target = null; e.Attack = null; if (e.Alive) e.Mood = EnemyMood.Return; }
        ctx.Actors.Remove(h); ctx.Actors.RemoveAll(a => a is Mount m && m.Owner == h); p.Hero = null;
    }

    void Refuse(Peer p, string why)
    {
        _w.Clear(); _w.U8((byte)Msg.Refused); _w.Text(why); _net!.Send(p.Id, Channel.Events, _w.Written); _leaving.Add(p.Id); Log?.Invoke($"Refused a player: {why}");
    }
    void Clear() { foreach (int id in _leaving) { _net!.Drop(id); if (_peers.TryGetValue(id, out var p)) Remove(p); } _leaving.Clear(); }

    void Receive()
    {
        while (_net!.TryReceive(out int id, out _, out var data))
        {
            if (!_peers.TryGetValue(id, out var p) || _leaving.Contains(id)) continue;
            try { Handle(p, data.Span); }
            catch (Exception e) when (e is WireException or ArgumentException or OverflowException) { Refuse(p, "The host could not understand your game."); }
        }
        Clear();
    }

    void Handle(Peer p, ReadOnlySpan<byte> data)
    {
        var r = new WireReader(data); var ctx = _world.Context;
        switch ((Msg)r.U8())
        {
            case Msg.Hello when p.Stage == Stage.New:
                {
                    ushort version = r.U16(); ulong stamp = version == Protocol.Version ? r.U64() : 0;
                    if (stamp != WorldCheck.BuildStamp) { Refuse(p, "You and the host have different versions of the game."); return; }
                    if (_peers.Values.Count(o => o.Stage != Stage.New) >= _seats) { Refuse(p, "This world is full."); return; }
                    string name = Clean(r.Text(Protocol.MaxNameLength * 2)); var kind = (HeroClass)r.U8(); uint key = r.U32(); if (Key != 0 && key != Key) { Refuse(p, key == 0 ? "This world needs an invite. Ask the host for one." : "That invite is for another time. Ask the host for a new one."); return; }
                    p.Asked = new(name, Enum.IsDefined(kind) ? kind : HeroClass.Warden); p.Stage = Stage.Checking;
                    _w.Clear(); _w.U8((byte)Msg.Welcome); _w.U16(Protocol.Version); _w.U32(_world.Terrain.Seed); _w.U64(_terrain); _w.U32(ctx.Tick); _w.F64(_world.Sky.Start); _w.Signed(p.Id); Span<byte> g = stackalloc byte[16]; WorldId.TryWriteBytes(g); _w.Raw(g);
                    _net!.Send(p.Id, Channel.Events, _w.Written); break;
                }
            case Msg.Ready when p.Stage == Stage.Checking:
                {
                if (r.U64() != _terrain) { Refuse(p, "Your world came out differently from the host's."); return; }
                if (r.Count(Protocol.MaxCharacterBytes) is > 0 and int size)
                {
                    if (SaveFormats.Character.Read(r.Raw(size), out var brought) != SaveTrouble.None) { Refuse(p, "The host could not read your character."); return; }
                    if (_unwelcome.Contains(brought!.Id)) { Refuse(p, "The host has asked you not to come back to this world."); return; }
                    if (_me?.Character == brought.Id || _peers.Values.Any(o => o.Hero?.Character == brought.Id)) { Refuse(p, "Your character is already here. If your connection just dropped, try again in a few seconds."); return; }
                    p.Asked = p.Asked! with { Character = brought, Class = brought.Class };
                }
                (p.Hero, p.Mount) = _spawn(_world, p.Asked!); if (p.Asked!.Character is { } c) 
                {   // whoever has not tamed a mount yet does not find one waiting here
                    HeroSave.Apply(p.Hero, _stood.TryGetValue(c.Id, out var spot) ? c with { Place = spot } : c, _world, WorldId); if (c.Stable.Count == 0 && p.Mount is { } lent) { ctx.Actors.Remove(lent); p.Hero.Companion = null; }
                    p.Mount = p.Hero.Companion;
                }
                
                p.Hero.Name = p.Asked.Name; p.Since = ctx.Tick; p.Stage = Stage.Playing; p.Newest = ctx.Tick;
                foreach (var a in ctx.Actors) if (a is Hero or Mount) Introduce(p, a);
                _w.Clear(); _w.U8((byte)Msg.Spawned); _w.U32(ctx.Tick); _w.Id(p.Hero.Id); _w.Id(p.Mount?.Id ?? EntityId.None); _net!.Send(p.Id, Channel.Events, _w.Written);
                Log?.Invoke($"{p.Hero.Name} joined"); break;
                }
            case Msg.Leaving when p.Stage == Stage.Playing:
                Log?.Invoke($"{p.Hero!.Name} left"); Goodbye(p, "You left."); break;
            case Msg.Inputs when p.Stage == Stage.Playing: Take(p, ref r, ctx.Tick + 1); break;
            case Msg.Command when p.Stage == Stage.Playing:
                {
                    uint number = r.U32(); var c = EventCodec.ReadCommand(ref r); if (p.Commands.Count >= MostWaiting) { Refuse(p, "Your game sent too much at once."); return; }
                    p.Commands.Enqueue((number, c)); break;
                }
        }
    }

    /// <summary>Gives a player their character as it is now. The last one goes on the Events channel, so that it arrives before the goodbye.</summary>
    void Return(Peer p, Channel channel)
    {
        p.HomeAt = _world.Context.Tick; p.Owed = false; if (p.Hero is not { } h || p.Asked?.Character is not { } brought) return;
        var bytes = SaveFormats.Character.Write(HeroSave.Capture(h, brought, WorldId, brought.PlayedSeconds + (_world.Context.Tick - p.Since) / (double)SimConst.TicksPerSecond));
        p.Gap = (uint)(Math.Max(Protocol.KeepGapSeconds, bytes.Length / Protocol.KeepBytesPerSecond) * SimConst.TicksPerSecond);          // a big one must arrive before the next one leaves
        if (bytes.Length > Protocol.MaxCharacterBytes) { Log?.Invoke($"{h.Name}'s character is too large to send"); return; }
        _one.Clear(); _one.U8((byte)Msg.Character); _one.Var((ulong)bytes.Length); _one.Raw(bytes); _net!.Send(p.Id, channel, _one.Written);
    }

    static string Clean(string name)
    {
        var s = new string(name.Where(c => !char.IsControl(c) && !char.IsSurrogate(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format).ToArray()).Trim(); if (s.Length > Protocol.MaxNameLength) s = s[..Protocol.MaxNameLength];
        return s.Length == 0 ? "Rider" : s;
    }

    // ---- input ----

    void Take(Peer p, ref WireReader r, uint next)
    {
        uint newest = r.U32(); int n = r.U8(); if (n is 0 or > Protocol.InputRedundancy) throw new WireException("bad input count");
        p.Margin = Math.Min(p.Margin, (int)Math.Clamp((long)newest - next, -126, 126));
        for (int i = 0; i < n; i++)
        {
            uint tick = newest - (uint)i; var got = SentInput.Read(ref r, tick);
            if (tick >= next + Ring / 2 || tick + Ring / 2 < next || newest < i) continue;
            if (tick >= next) { p.Inputs[tick % Ring] = got; p.Has[tick % Ring] = true; }
            else if (tick > p.Newest) p.Rescue |= got.Frame.Held & ~p.Last.Frame.Held;      // too late for its own tick, but a press is never lost
        }
        p.Newest = Math.Max(p.Newest, Math.Min(newest, next + Ring / 2));
    }

    void Feed(Peer p, uint tick)
    {
        uint slot = tick % Ring; var input = p.Last;
        if (p.Has[slot] && p.Inputs[slot].Frame.Tick == tick) { input = p.Inputs[slot]; p.Missed = 0; }
        else { LateInputs++; if (++p.Missed > 30) input = input with { Frame = input.Frame with { Held = 0, Move = default } }; }
        p.Has[slot] = false; p.Last = input; var held = input.Frame.Held | p.Rescue; p.Rescue = 0;
        p.Hero!.Input = input.Frame with { Tick = tick, Held = held }; p.Behind = MathF.Max(0.5f, input.ViewLag / 2f); _lag.SetDelay(p.Hero.Id, p.Behind);
    }

    // ---- what each player is told ----

    void Introduce(Peer p, Actor a) { p.Known[a.Id] = 0; _one.Clear(); ActorCodec.WriteAppear(_one, a, _world.Context.Tick); _net!.Send(p.Id, Channel.Events, _one.Written); }

    void Tell(Peer p)
    {
        var ctx = _world.Context; var at = p.Hero!.Feet;
        foreach (var a in ctx.Actors) if (!p.Known.ContainsKey(a.Id) && (a is not (Enemy or Forage) || Vector3.DistanceSquared(a.Feet, at) < FarSeen * FarSeen)) Introduce(p, a);
        _w.Clear(); _w.U8((byte)Msg.Events); _w.U32(ctx.Tick); int start = _w.Length;
        for (int i = 0; i < ctx.Events.Count; i++)
        {
            var e = ctx.Events[i]; var about = EventCodec.Subject(e); bool mine = _lag.MadeBy(i) == p.Hero.Id;
            if (e is IPersonalEvent && about != p.Hero.Id || e is FireLaid && mine || about != EntityId.None && !p.Known.ContainsKey(about) && ctx.Find(about) is not null) continue;      // they laid it themselves, or it is out of sight
            _w.U8(mine ? (byte)2 : (byte)1); EventCodec.Write(_w, e);
        }
        foreach (var s in ctx.Projectiles) if (s.Id.Value > _lastShot && s.From != p.Hero.Id) { _w.U8(3); _w.Id(s.Id); _w.Exact(s.At); _w.Exact(s.Velocity); _w.F32(s.Radius); _w.F32(s.Life); _w.F32(s.Fall); _w.Text(s.Kind); }
        if (_w.Length > start) { _w.U8(0); _net!.Send(p.Id, Channel.Events, _w.Written); }
        _gone.Clear(); foreach (var id in p.Known.Keys) if (ctx.Find(id) is not { } a || a is Enemy && Vector3.DistanceSquared(a.Feet, at) > FarForgotten * FarForgotten) _gone.Add(id);
        if (_gone.Count == 0) return;
        _w.Clear(); _w.U8((byte)Msg.Gone); _w.U32(ctx.Tick); _w.Var((ulong)_gone.Count); foreach (var id in _gone) { _w.Id(id); p.Known.Remove(id); }
        _net!.Send(p.Id, Channel.Events, _w.Written);
    }

    /// <summary>Their things, whenever those change. Not part of Show, which has to stay small.</summary>
    void Pack(Peer p)
    {
        if (p.Hero!.Items is not { } mine || mine.Version == p.BagSent) return;
        _w.Clear(); _w.U8((byte)Msg.Bag); _w.U32(p.Hero.LastCommand); BagCodec.Write(_w, mine, mine.ChestVersion != p.ChestSent); p.BagSent = mine.Version; p.ChestSent = mine.ChestVersion;
        _net!.Send(p.Id, Channel.Bulk, _w.Written);
    }

    void Show(Peer p)
    {
        var ctx = _world.Context; var h = p.Hero!;
        _w.Clear(); _w.U8((byte)Msg.Snapshot); _w.U32(ctx.Tick); _w.U32(p.Newest); _w.I8((sbyte)p.Margin); p.Margin = NoMargin; _codec.WriteOwner(_w, h, h.Companion);
        // Whoever has waited longest for their distance goes first, so a crowd costs smoothness far away, not near by.
        _order.Clear();
        foreach (var a in ctx.Actors)
        {
            if (a == h || a == h.Companion || a is Forage || !p.Known.TryGetValue(a.Id, out float want)) continue;
            want += a is not Enemy ? 3 : Math.Clamp(40 / (1 + Vector3.Distance(a.Feet, h.Feet)), 0.4f, 2); p.Known[a.Id] = want; _order.Add((want, a));
        }
        _order.Sort(static (x, y) => y.Want != x.Want ? y.Want.CompareTo(x.Want) : x.Actor.Id.Value.CompareTo(y.Actor.Id.Value));
        foreach (var (_, a) in _order)
        {
            int before = _w.Length; ActorCodec.Write(_w, _codec.Read(a, ctx.Tick), ctx.Tick);
            if (_w.Length > Protocol.MaxDatagram) { _w.Rewind(before); break; }
            p.Known[a.Id] = 0;
        }
        _net!.Send(p.Id, Channel.Snapshot, _w.Written);
    }

    /// <summary>Tells everyone the world is closing, in words they can read.</summary>
    public void Close(string why = "The host closed the world.")
    {
        if (State == SessionState.Ended) return;
        State = SessionState.Ended; Ended = why; if (_net is null) return;
        foreach (var p in _peers.Values) Return(p, Channel.Events);
        _w.Clear(); _w.U8((byte)Msg.Closing); _w.Text(why); foreach (int id in _peers.Keys) _net.Send(id, Channel.Events, _w.Written);
        foreach (int id in _peers.Keys.ToArray()) _net.Drop(id);
    }
    public void Dispose() { Close(); _net?.Dispose(); }
}
