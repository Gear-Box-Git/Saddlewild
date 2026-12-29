using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Save;
namespace Saddlewild.Sim.Net;

/// <summary>Someone else's world. Your own hero and mount answer at once and are corrected if the host disagrees;
/// everyone else is shown a tenth of a second in the past, where their path is already known.</summary>
public sealed class NetClient : ISession
{
    const int Ring = 128; const uint MyIds = 0x80000000; const float Dt = SimConst.Dt, Interpolation = Protocol.InterpolationMs * SimConst.TicksPerSecond / 1000f;

    sealed class Track { public readonly ActorState[] States = new ActorState[16]; public readonly uint[] Ticks = new uint[16]; public int Count; public EntityId Owner; public Vector3 Blend; public uint DeadAt; }
    /// <summary>A creature you have just struck, thrown here and now rather than when the host's word arrives.</summary>
    sealed class Ghost { public required Enemy Body; public float Age, Patience; public uint Confirmed;
        /// <summary>Struck hard enough to fall. Only the host may say it has, but there is no sense in striking it again.</summary>
        public bool Doomed; public uint At; public int Health; }
    sealed class Guess { public required string Kind; public EntityId About; public object? Detail; public uint Tick; }
    sealed class Wound { public EntityId On; public int Amount; public uint Confirmed, Tick; public DamageSource Source; }

    readonly ITransport _net; readonly JoinRequest _ask; readonly Func<uint, SimWorld> _build; readonly WireWriter _w = new();
    SimWorld? _world; ActorCodec _codec = null!; SimContext _mind = null!; HeroSystem _heroes = null!; MountSystem _mounts = null!; Mount? _mount; EntityId? _left; Guid _worldId; ulong _hash;
    readonly SentInput[] _inputs = new SentInput[Ring]; readonly float[] _leads = new float[Ring]; readonly PoseHistory _seen = new();
    readonly Dictionary<EntityId, Track> _tracks = []; readonly Dictionary<EntityId, Ghost> _ghosts = []; readonly List<Guess> _guesses = []; readonly List<Wound> _wounds = [];
    readonly Queue<(uint Tick, object What)> _later = new(); readonly List<(ISimEvent Event, bool Mine)> _now = []; readonly List<EntityId> _done = [];
    readonly record struct Shot(Projectile Body);
    byte[] _owner = []; uint _ownerTick, _usedTick, _tick, _newest; bool _running;
    double _clock, _view, _asked, _roundTrip; float _hostEarly, _lead; readonly Queue<(double At, float Base)> _margins = new(), _arrivals = new();
    Vector3 _shift, _mountShift;

    public SessionState State { get; private set; } = SessionState.Connecting;
    public string? Ended { get; private set; }
    public SimWorld? World => State == SessionState.Playing && _running ? _world : null;
    public Hero? Me { get; private set; }
    public float Rate { get; private set; } = 1;
    public int PingMs => _net.PingMs(0);
    public Guid WorldId => _worldId;

    /// <summary>How well guessing ahead is going.</summary>
    public sealed class Report
    {
        public int Snapshots, Corrections, Jumps, HitsShown, HitsConfirmed, HitsWithdrawn, HitsLate; public float LargestCorrection; public readonly List<float> CorrectionSizes = [];
        public float BehindTicks, LeadTicks;
    }
    public Report Stats { get; } = new();

    /// <param name="build">Builds the empty world for a seed; it must match the host's.</param>
    public NetClient(ITransport net, JoinRequest ask, Func<uint, SimWorld>? build = null) { _net = net; _ask = ask; Character = ask.Character; _build = build ?? (seed => new SimWorld(seed)); net.PeerChanged += Changed; }

    void Changed(int peer, bool joined)
    {
        if (!joined) { End(State == SessionState.Connecting ? "Could not reach the host." : "The connection to the host was lost."); return; }
        _w.Clear(); _w.U8((byte)Msg.Hello); _w.U16(Protocol.Version); _w.U64(WorldCheck.BuildStamp); _w.Text(_ask.Name, Protocol.MaxNameLength); _w.U8((byte)_ask.Class); _w.U32(_ask.Key); _net.Send(0, Channel.Events, _w.Written); State = SessionState.Joining;
    }
    void End(string why) { if (State == SessionState.Ended) return; State = SessionState.Ended; Ended = why; }
    public uint Do(IHeroCommand command)
    {
        if (World is null) return 0;
        _w.Clear(); _w.U8((byte)Msg.Command); _w.U32(++_commands); EventCodec.Write(_w, command); _net.Send(0, Channel.Events, _w.Written);
        if (command is Items.ItemOrder order && Me?.Items is { } mine) { _orders.Add((_commands, order)); mine.Do(order); Hold(); }
        if (command is Quests.TrackQuest pinned) Me!.Tracked = pinned.Quest.Value;
        return _commands;
    }
    uint _commands;
    /// <summary>The character that was brought, with what has happened to them here as far as the host has said. Null if none was brought.</summary>
    public CharacterSave? Character { get; private set; }
    /// <summary>The host has sent the character back: every few seconds, on leaving, and when the world closes. Save it then.</summary>
    public event Action<CharacterSave>? Kept;
    /// <summary>Asks to go. Keep stepping: the host sends the character back and then the session ends.</summary>
    public void Leave()
    {
        if (State != SessionState.Playing) { End("You left."); return; }
        _w.Clear(); _w.U8((byte)Msg.Leaving); _net.Send(0, Channel.Events, _w.Written);
    }

    // ---- your own things: changed here at once, then put right by the host ----

    readonly List<(uint Number, Items.ItemOrder Order)> _orders = []; readonly Queue<byte[]> _bags = new();
    void Unpack()
    {
        while (_bags.TryDequeue(out var data))
        {
            var r = new WireReader(data); r.U8(); uint done = r.U32(); Me!.Items ??= new(_world!.Context.Content, Me); BagCodec.Read(ref r, Me.Items);
            _orders.RemoveAll(o => o.Number <= done); foreach (var (_, order) in _orders) Me.Items.Do(order); Hold();
        }
    }
    void Hold() => Me!.Look = Items.HeroStats.LookOf(Me.Items!, Me.Look);
    public void Dispose() { End("You left."); _net.Dispose(); }

    public void Step(in InputFrame input)
    {
        if (State == SessionState.Ended) return;
        _clock += 1 / Rate; _now.Clear();
        try { while (State != SessionState.Ended && _net.TryReceive(out _, out _, out var data)) Handle(data.Span); }
        catch (Exception e) when (e is WireException or ArgumentException or KeyNotFoundException or OverflowException) { End("The host sent something this game could not understand."); }
        if (State != SessionState.Playing || Me is null || _world is null) return;
        var ctx = _world.Context; ctx.Events.Clear();
        if (!_running) { if (_ownerTick == 0) return; Begin(); }

        foreach (var a in ctx.Actors) { a.PrevFeet = a.Feet; a.PrevYaw = a.Yaw; }
        Unshift(); Reconcile(); KeepPace(); AdvanceOthers(ctx); Predict(input); Shift();
        Raise(ctx);
    }

    // ---- messages ----

    void Handle(ReadOnlySpan<byte> data)
    {
        var r = new WireReader(data);
        switch ((Msg)r.U8())
        {
            case Msg.Welcome:
                {
                    ushort version = r.U16(); uint seed = r.U32(); ulong hash = r.U64(); r.U32(); double start = r.F64(); r.Signed(); Span<byte> g = stackalloc byte[16]; for (int i = 0; i < 16; i++) g[i] = r.U8(); _worldId = new(g);
                    if (version != Protocol.Version) { End("You and the host have different versions of the game."); return; }
                    _world = _build(seed); _world.Sky.Start = start; _world.Context.Actors.Clear(); var c = _world.Context.Content; _codec = new(c); var combat = new CombatResolver();
                    _mind = new() { World = _world.Terrain, Content = c, Sky = _world.Sky, FirstId = MyIds, Guessing = true }; var kits = new Mounts.MountKits(c, combat); _heroes = new(c, combat, kits); _mounts = new(kits, combat);
                    _hash = WorldCheck.TerrainHash(_world.Terrain.Generator, _world.Terrain.Seed); if (_hash != hash) End("Your world came out differently from the host's.");
                    _w.Clear(); _w.U8((byte)Msg.Ready); _w.U64(_hash); var who = Character is { } mine ? SaveFormats.Character.Write(mine) : []; _w.Var((ulong)who.Length); _w.Raw(who); _net.Send(0, Channel.Events, _w.Written); _asked = _clock; break;
                }
            case Msg.Character when Character is { } had:
                {
                    // Only what was played for comes back. Which character it is, and where they stand at home, are not the host's to change.
                    int size = r.Count(Protocol.MaxCharacterBytes); if (SaveFormats.Character.Read(r.Raw(size), out var now) != SaveTrouble.None || now!.Id != had.Id || now.PlayedSeconds < had.PlayedSeconds) break;
                    Character = now with { Name = had.Name, Class = had.Class, Place = had.Place, SavedAt = DateTime.UtcNow }; Kept?.Invoke(Character); break;
                }
            case Msg.Refused or Msg.Closing: End(r.Text()); break;
            case Msg.Appear when _world is not null: Appear(ref r); break;
            case Msg.Spawned when _world is not null:
                {
                    r.U32(); Me = _world.Context.Find(r.Id()) as Hero ?? throw new WireException("no hero"); _mount = _world.Context.Find(r.Id()) as Mount; _tracks.Remove(Me.Id); if (_mount is not null) { _tracks.Remove(_mount.Id); Me.Companion = _mount; }
                    if (Character is { } c) { Me.Character = c.Id; Me.Tracked = c.TrackedQuest; Me.Facts.Restore(c.Facts); Me.Stable.Clear(); Me.Stable.AddRange(c.Stable); }
                    _mind.Actors.Add(Me); if (_mount is not null) _mind.Actors.Add(_mount); _roundTrip = _clock - _asked; State = SessionState.Playing; Unpack(); break;
                }
            case Msg.Gone: { uint tick = r.U32(); int n = r.Count(4096); for (int i = 0; i < n; i++) _later.Enqueue((tick, r.Id())); break; }
            case Msg.Events: Hear(ref r); break;
            case Msg.Bag: _bags.Enqueue(data.ToArray()); if (Me is not null) Unpack(); break;      // it can overtake Spawned
            case Msg.Snapshot when Me is not null: See(ref r, data); break;
        }
    }

    void Appear(ref WireReader r)
    {
        r.U32(); var ctx = _world!.Context; var a = _codec.ReadAppear(ref r, ctx, out var owner); if (ctx.Find(a.Id) is not null) Forget(a.Id);
        ctx.Actors.Add(a); _tracks[a.Id] = new() { Owner = owner }; if (a is Enemy) _mind.Actors.Add(a); if (a is Mount { Owner: { } o } m) { if (o == Me) Adopt(m); else o.Companion = m; }
    }
    /// <summary>Your hero has a new mount, just tamed or just changed to. From here on it is yours to move.</summary>
    void Adopt(Mount m)
    {
        if (_mount is { } old && old != m) { _left = old.Id; _mind.Actors.Remove(old); if (old.Rider == Me) { old.Rider = null; Me!.Riding = null; if (m.State == Mounts.MountState.Ridden) Change(old, m); } }
        _mount = m; Me!.Companion = m; _tracks.Remove(m.Id); _mind.Actors.Add(m); _scratchMount = null; _mountShift = default; _usedTick = _ownerTick;      // what is waiting to be read is about the old one
        if (_left is { } gone) { _left = null; Forget(gone); }
        foreach (var a in _world!.Context.Actors) if (a is Mount { Wild: { } w } wild && w.Suitor == Me && Vector3.Distance(a.Feet, m.Feet) < 4) { Forget(wild.Id); break; }
    }
    /// <summary>Changed in the saddle: ride on from where you are on this screen, not from where the host saw you a moment ago.</summary>
    void Change(Mount old, Mount m) { m.Place(old.Feet, old.Yaw); m.PrevFeet = old.PrevFeet; m.PrevYaw = old.PrevYaw; m.Velocity = old.Velocity; m.Speed = old.Speed; m.YawRate = old.YawRate; m.Grounded = old.Grounded; m.InWater = old.InWater; m.Rider = Me; Me!.Riding = m; }
    void Forget(EntityId id)
    {
        var ctx = _world!.Context; if (id == Me?.Id || id == _mount?.Id) return;
        if (ctx.Find(id) is { } a) { ctx.Actors.Remove(a); _mind.Actors.Remove(a); foreach (var o in ctx.Actors) { if (o is Enemy e && e.Target == a) e.Target = null; if (o is Mount m && m.Rider == a) m.Rider = null; if (o is Mount { Passenger: var p } on && p == a) on.Passenger = null; if (o is Hero h && h.Riding == a) { h.Riding = null; h.Seat = 0; } } }
        _tracks.Remove(id); _ghosts.Remove(id); _wounds.RemoveAll(w => w.On == id);
    }

    void Hear(ref WireReader r)
    {
        uint tick = r.U32();
        while (r.Left > 0)
        {
            byte kind = r.U8(); if (kind == 0) return;
            if (kind == 3) { var id = r.Id(); var at = r.Exact(); _later.Enqueue((tick, new Shot(new() { Id = id, At = at, Previous = at, Velocity = r.Exact(), Radius = r.F32(), Life = r.F32(), Fall = r.F32(), Kind = r.Text() }))); continue; }
            var e = EventCodec.Read(ref r); bool mine = kind == 2 || AboutMe(e);
            if (e is DamageDealt { Hit: var hit } d && hit.Attacker == Me?.Id) Wounded(d, tick);
            if (e is ActorDefeated f && f.By == Me?.Id) Killed(f, tick);
            if (e is Mounts.StableTold { Hero: var keeper } told && keeper == Me?.Id) { Me.Stable.Clear(); Me.Stable.AddRange(told.Mounts); }
            if (e is Quests.FactRaised { Hero: var who } fact && who == Me?.Id) Me.Facts.Hear(fact.Fact, fact.Value);
            if (e is Quests.TalkTurned turn && turn.Hero == Me?.Id) { var talk = Quests.TalkSystem.Find(_world!.Context.Content, turn.Npc, turn.Node); Me.Talk = talk is null ? default : new(_world.Context.Content.Get<Quests.NpcDef>(turn.Npc), talk); }
            if (mine) { if (!Expected(e)) _now.Add((e, true)); } else _later.Enqueue((tick, e));
        }
    }
    bool AboutMe(ISimEvent e) => Me is { } me && (EventCodec.Subject(e) is var s && (s == me.Id || s == _mount?.Id) || e is DamageDealt d && d.Hit.Attacker == me.Id || e is ActorDefeated k && k.By == me.Id);

    void See(ref WireReader r, ReadOnlySpan<byte> data)
    {
        uint tick = r.U32(); if (tick <= _ownerTick) return;
        var ahead = r; ahead.U32(); ahead.I8(); _scratchMount ??= new() { Kind = _codec.AnyMount, Tuning = _codec.AnyRide };
        if (_codec.ReadOwner(ref ahead, _scratchHero, _scratchMount, out _) is var about && about != EntityId.None && about != _mount?.Id) return;       // about a mount not met yet; word of it is on the way
        uint heard = r.U32(); int margin = r.I8(); Stats.Snapshots++;
        if (margin != 127 && _running && heard + Ring > _tick && heard <= _tick) Sample(_margins, margin - _leads[heard % Ring], 120);
        Sample(_arrivals, (float)(tick - _clock), 90);
        // The start is this player's own state, kept until the next step replays from it.
        _ownerTick = _newest = tick; _owner = data[1..].ToArray(); _codec.ReadOwner(ref r, _scratchHero, _scratchMount, out _);
        while (r.Left > 0)
        {
            var s = ActorCodec.Read(ref r, tick); if (!_tracks.TryGetValue(s.Id, out var t)) continue;
            int i = t.Count++ % t.States.Length; t.States[i] = s; t.Ticks[i] = tick;
        }
    }
    readonly Hero _scratchHero = new(); Mount? _scratchMount;
    void Sample(Queue<(double At, float Base)> q, float v, double keep) { q.Enqueue((_clock, v)); while (q.Peek().At < _clock - keep) q.Dequeue(); }
    static float Least(Queue<(double At, float Base)> q) { float m = float.MaxValue; foreach (var s in q) m = MathF.Min(m, s.Base); return m; }
    static float Mean(Queue<(double At, float Base)> q) { float m = 0; foreach (var s in q) m += s.Base; return m / Math.Max(1, q.Count); }

    // ---- keeping time ----

    void Begin()
    {
        _running = true; _tick = _ownerTick + (uint)Math.Clamp(Math.Max(PingMs * SimConst.TicksPerSecond / 1000.0, _roundTrip) + 3, 3, 40); _lead = (float)(_tick - _clock); _view = _clock + Mean(_arrivals) - Interpolation;
        Load(); foreach (var a in _world!.Context.Actors) { a.PrevFeet = a.Feet; a.PrevYaw = a.Yaw; }
        for (int i = 0; i < Ring; i++) _inputs[i] = new(new(0, 0, default, Me!.Yaw, 0), 0);
        _usedTick = _ownerTick; for (uint t = _ownerTick + 1; t <= _tick; t++) { _inputs[t % Ring] = new(_inputs[t % Ring].Frame with { Tick = t }, 0); Think(t, false); }
    }

    /// <summary>Runs just far enough ahead that input reaches the host in time, by playing very slightly fast or slow.</summary>
    void KeepPace()
    {
        float behind = 0; if (_margins.Count >= 3) behind = 1.5f - Least(_margins) - _lead;       // how much further ahead to be
        if (behind > 5 || _ownerTick + 1 > _tick)
        {   // far behind after a stall: jump rather than crawl
            uint to = Math.Max(_tick + (uint)Math.Clamp(behind, 0, 60), _ownerTick + 6); var last = _inputs[_tick % Ring];
            while (_tick < to) { _tick++; _inputs[_tick % Ring] = last with { Frame = last.Frame with { Tick = _tick, Held = last.Frame.Held & Buttons.Walk } }; _leads[_tick % Ring] = _lead; if (_tick > _ownerTick) Think(_tick, false); }
            Stats.Jumps++; _margins.Clear(); behind = 0;
        }
        Rate = 1 + Math.Clamp(behind * 0.012f, -0.05f, 0.05f); if (MathF.Abs(behind) < 0.75f) Rate = 1;
        double want = _clock + Mean(_arrivals) - Interpolation, off = want - _view; if (_arrivals.Count == 0) off = 1;
        if (Math.Abs(off) > 20) _view = want; else _view += Math.Max(0, 1 / Rate + (off - 1 / Rate) * 0.04);
        _hostEarly = (float)Math.Max(0, _tick + 1 - _view); Stats.BehindTicks = _hostEarly; Stats.LeadTicks = _lead;
    }

    // ---- your own hero ----

    void Load()
    {
        var r = new WireReader(_owner); r.U32(); r.U32(); r.I8(); if (Me!.Riding is { } was && was.Passenger == Me) was.Passenger = null;
        _codec.ReadOwner(ref r, Me!, _mount, out var behind); _usedTick = _ownerTick;
        // A friend's mount is not yours to guess at. You sit on it where it is drawn.
        if (Me!.Seat == 1) { if (_world!.Context.Find(behind) is Mount on) { Me.Riding = on; on.Passenger = Me; Me.Feet = on.Feet; } else Me.Seat = 0; }
    }

    void Unshift() { Me!.Feet -= _shift; if (_mount is not null) _mount.Feet -= _mountShift; }
    void Shift()
    {
        float keep = MathF.Exp(-9 * Dt); _shift *= keep; _mountShift *= keep; if (Me!.Riding is not null) _shift = Me.Seat == 1 ? default : _mountShift;
        Me.Feet += _shift; if (_mount is not null) _mount.Feet += _mountShift;
    }

    /// <summary>Goes back to the host's latest word and plays every newer input again on top of it.</summary>
    void Reconcile()
    {
        if (_ownerTick <= _usedTick) return;
        if (_tick <= _ownerTick) { Load(); _shift = _mountShift = default; return; }         // KeepPace catches up from here
        if (_tick - _ownerTick > Ring - 8) { Load(); _tick = _ownerTick; _shift = _mountShift = default; return; }
        var was = Me!.Feet; var mountWas = _mount?.Feet ?? default;
        Load(); for (uint t = _ownerTick + 1; t <= _tick; t++) Think(t, false);
        _shift = Ease(_shift + was - Me.Feet); if (_mount is not null) _mountShift = Ease(_mountShift + mountWas - _mount.Feet);
        float size = Vector3.Distance(was, Me.Feet); Stats.CorrectionSizes.Add(size); if (size > 0.01f) Stats.Corrections++; Stats.LargestCorrection = MathF.Max(Stats.LargestCorrection, size);
        if (Stats.CorrectionSizes.Count > 20000) Stats.CorrectionSizes.RemoveRange(0, 10000);
    }
    static Vector3 Ease(Vector3 shift) => shift.LengthSquared() > 16 ? default : shift;          // far enough to be a rescue, not a slip

    /// <summary>One tick of your hero and mount by the same rules the host runs. In a replay creatures stand where they stood and cannot be hurt.</summary>
    void Think(uint tick, bool live)
    {
        _mind.Tick = tick; _mind.Events.Clear(); Me!.Input = _inputs[tick % Ring].Frame;
        foreach (var a in _mind.Actors) if (a is Enemy e) e.SafeLeft = live ? 0 : 9;
        if (!live) { _seen.Rewind(_mind.Actors, tick); if (Me is { Seat: 1, Riding: { } under }) _seen.Rewind(under, tick); }
        if (!live) { _flying.AddRange(_mind.Projectiles); _mind.Projectiles.Clear(); }          // shots already loosed are not flown, or loosed, a second time
        foreach (var g in _ghosts.Values) if (g.Doomed && tick > g.At) { g.Health = g.Body.Health; g.Body.Health = 0; }
        _heroes.Step(_mind); _mounts.Step(_mind);
        foreach (var g in _ghosts.Values) if (g.Doomed && tick > g.At) g.Body.Health = g.Health;
        if (!live) { _seen.Restore(); _mind.Hazards.Clear(); _mind.Projectiles.Clear(); _mind.Projectiles.AddRange(_flying); _flying.Clear(); }
    }
    readonly List<Projectile> _flying = [];

    InputFrame Aimed(in InputFrame input) { var f = SentInput.Round(input); return _heroes.Facing(_mind, Me!, f) is { } to ? f with { Facing = SentInput.RoundFacing(to) } : f; }
    void Predict(in InputFrame input)
    {
        _tick++; _lead = (float)(_tick - _clock); _leads[_tick % Ring] = _lead;
        _inputs[_tick % Ring] = new(Aimed(input) with { Tick = _tick }, (byte)Math.Clamp(MathF.Round(_hostEarly * 2), 0, 255));
        _w.Clear(); _w.U8((byte)Msg.Inputs); _w.U32(_tick); int n = (int)Math.Min(Protocol.InputRedundancy, _tick); _w.U8((byte)n); for (uint i = 0; i < n; i++) _inputs[(_tick - i) % Ring].Write(_w);
        _net.Send(0, Channel.Input, _w.Written);

        _seen.Record(_tick, _mind.Actors); if (Me is { Seat: 1, Riding: { } on }) _seen.Record(_tick, on); Think(_tick, true); var ctx = _world!.Context; ctx.Tick = _tick;
        ctx.Hazards.AddRange(_mind.Hazards); _mind.Hazards.Clear(); ctx.Projectiles.RemoveAll(static p => p.Id.Value >= MyIds); ctx.Projectiles.AddRange(_mind.Projectiles);
        foreach (var e in _mind.Events)
        {
            if (e is ActorDefeated) continue;                                   // only the host may say so
            if (e is DamageDealt d)
            {
                if (_mind.Find(d.Hit.Target) is not Enemy foe) continue;
                Stats.HitsShown++; _wounds.Add(new() { On = foe.Id, Amount = d.Hit.Damage, Tick = _tick, Source = d.Source });
                if (d.Hit.Staggered || d.Hit.Killed || !foe.Grounded) _ghosts[foe.Id] = new() { Body = foe, Patience = (_hostEarly + 12) * Dt, Doomed = d.Hit.Killed, At = _tick };
                foe.Health = Math.Max(1, foe.Health); var shown = d with { Hit = d.Hit with { Killed = false } }; Guessed(shown); ctx.Events.Add(shown); continue;
            }
            Guessed(e); ctx.Events.Add(e);
        }
        _mind.Events.Clear();
    }

    static object? Detail(ISimEvent e) => e switch { DamageDealt d => d.Source, ActionStarted a => a.Action, Shockwave s => s.Kind, ShotLoosed s => s.Kind, ShotEnded s => s.Kind, ChargeBegan c => c.Launched, Healed h => h.Why, HeroReturned r => r.Why, _ => null };
    void Guessed(ISimEvent e) { if (e is not FireLaid) _guesses.Add(new() { Kind = e.GetType().Name, About = EventCodec.Subject(e), Detail = Detail(e), Tick = _tick }); }
    /// <summary>True if this was already shown when it was guessed.</summary>
    bool Expected(ISimEvent e)
    {
        string kind = e.GetType().Name; var about = EventCodec.Subject(e); var detail = Detail(e); int best = -1;
        for (int i = 0; i < _guesses.Count; i++) if (_guesses[i] is var g && g.Kind == kind && g.About == about && Equals(g.Detail, detail) && Math.Abs((long)g.Tick - e.Tick) <= 25 && (best < 0 || Math.Abs((long)g.Tick - e.Tick) < Math.Abs((long)_guesses[best].Tick - e.Tick))) best = i;
        bool hit = e is DamageDealt { Hit.Attacker: var by } && by == Me?.Id;
        if (best < 0) { if (hit && e is not DamageDealt { Source: DamageSource.Mount }) Stats.HitsLate++; return false; }
        _guesses.RemoveAt(best); if (hit) Stats.HitsConfirmed++; return true;
    }

    // ---- creatures you have struck ----

    void Wounded(DamageDealt d, uint tick)
    {
        Wound? w = null; foreach (var x in _wounds) if (x.On == d.Hit.Target && x.Source == d.Source && x.Confirmed == 0 && Math.Abs((long)x.Tick - tick) <= 25 && (w is null || Math.Abs((long)x.Tick - tick) < Math.Abs((long)w.Tick - tick))) w = x;
        if (w is null) _wounds.Add(w = new() { On = d.Hit.Target, Source = d.Source, Tick = tick }); w.Amount = d.Hit.Damage; w.Confirmed = tick;
        if (_ghosts.TryGetValue(d.Hit.Target, out var g)) { g.Confirmed = Math.Max(g.Confirmed, tick); g.Doomed &= d.Hit.Killed || w.Tick < g.At; }
    }
    void Killed(ActorDefeated f, uint tick)
    {
        if (!_tracks.TryGetValue(f.Actor, out var t) || _world?.Context.Find(f.Actor) is not Enemy e) return;
        t.DeadAt = tick; e.Health = 0; if (_ghosts.TryGetValue(e.Id, out var g)) { g.Confirmed = tick; return; }
        e.Velocity = Angles.FlatUnit(e.Feet - Me!.Feet, Me.Forward) * 6 + new Vector3(0, 5, 0); e.Grounded = false; e.Tumbling = true; e.StaggerLeft = 0.3f; _ghosts[e.Id] = new() { Body = e, Confirmed = tick };
    }

    /// <summary>True while the creature should be drawn from the local throw rather than the host's.</summary>
    bool Thrown(Ghost g, Track t, in ActorState now, float view)
    {
        var e = g.Body; g.Age += Dt; e.StaggerLeft = MathF.Max(0, e.StaggerLeft - Dt); var flat = Angles.Flat(e.Velocity);
        if (e.Grounded) { if (e.Alive) e.Tumbling = false; flat = Angles.Approach(flat, Vector3.Zero, (e.Alive ? 18 : 14) * Dt); }
        HeroSystem.MoveBody(_mind, e, flat, e.Velocity.Y, 22, 1, !e.Grounded, 0.55f); _mind.Events.Clear();
        if (!e.Alive) return true;
        if (g.Confirmed == 0) return g.Age < g.Patience;                       // the host never agreed
        return view < g.Confirmed + 2 || (now.Flags & ActorFlags.Staggered) != 0 || (now.Flags & ActorFlags.Grounded) == 0;
    }

    // ---- everyone else ----

    void AdvanceOthers(SimContext ctx)
    {
        float view = (float)_view;
        foreach (var a in ctx.Actors) if (_tracks.TryGetValue(a.Id, out var t)) Draw(ctx, a, t, view);
        foreach (var a in ctx.Actors) if (a is Hero { Riding: { } m } h && h != Me) { h.Feet = m.Feet; h.PrevFeet = m.PrevFeet; h.Velocity = m.Velocity; }
        for (int i = _wounds.Count - 1; i >= 0; i--)
        {
            var w = _wounds[i]; bool lost = w.Confirmed == 0 && _tick > w.Tick + 60; if (lost) Stats.HitsWithdrawn++;
            if (lost || w.Confirmed != 0 && view >= w.Confirmed + Protocol.TicksPerSnapshot) _wounds.RemoveAt(i);
        }
        _guesses.RemoveAll(g => _tick > g.Tick + 90);
        for (int i = ctx.Projectiles.Count - 1; i >= 0; i--)
        {
            var p = ctx.Projectiles[i]; if (p.Id.Value >= MyIds) continue;             // your own are flown in Predict
            p.Previous = p.At; p.Life -= Dt; p.Velocity.Y -= p.Fall * Dt; var step = p.Velocity * Dt;
            if (p.Life <= 0 || ctx.World.Raycast(p.At, step, step.Length(), out _)) ctx.Projectiles.RemoveAt(i); else p.At += step;
        }
        for (int i = ctx.Hazards.Count - 1; i >= 0; i--) if ((ctx.Hazards[i].Life -= Dt) <= 0) ctx.Hazards.RemoveAt(i);
    }

    void Draw(SimContext ctx, Actor a, Track t, float view)
    {
        if (t.Count == 0) return;
        // The newest state at or before the view, and the next one after it.
        int size = t.States.Length, from = Math.Max(0, t.Count - size), older = -1, newer = -1;
        for (int k = t.Count - 1; k >= from; k--) { if (t.Ticks[k % size] <= view) { older = k; break; } newer = k; }
        if (older < 0) older = from;
        ref readonly var s = ref t.States[older % size]; uint st = t.Ticks[older % size]; Vector3 feet; float yaw; var speed = s.Velocity; ActorState now = s;
        if (newer >= 0 && newer != older)
        {
            ref readonly var n = ref t.States[newer % size]; uint nt = t.Ticks[newer % size]; float share = Math.Clamp((view - st) / (nt - st), 0, 1); float gap = Vector3.Distance(n.Feet, s.Feet), could = (MathF.Max(s.Velocity.Length(), n.Velocity.Length()) + 4) * (nt - st) * Dt;
            if (gap > could + 1.5f) { feet = s.Feet; yaw = s.Yaw; }              // moved in one bound, so do not slide
            else { feet = Curve(s, n, share, (nt - st) * Dt); yaw = Angles.Wrap(s.Yaw + Angles.Wrap(n.Yaw - s.Yaw) * share); speed = Vector3.Lerp(s.Velocity, n.Velocity, share); }
            if (n.ActionIndex != 0 && n.ActionTick <= view) now = now with { ActionIndex = n.ActionIndex, ActionTick = n.ActionTick, RidingOn = a is Enemy ? n.RidingOn : now.RidingOn };
        }
        else
        {   // nothing newer has come: carry on for a moment, then wait
            float ahead = Math.Clamp(view - st, 0, 6) * Dt; feet = s.Feet + Angles.Flat(s.Velocity) * ahead; yaw = s.Yaw; if (view - st > 12) speed = default;
        }

        if (a is Enemy foe && _ghosts.TryGetValue(a.Id, out var g))
        {
            int hp = s.Health; Vital(foe, t, hp, s.MaxHealth, view); foe.Attack = null;
            if (Thrown(g, t, now, view)) { if (!foe.Alive) foe.GoneFor += Dt; return; }
            _ghosts.Remove(a.Id); t.Blend = Angles.Flat(foe.Feet - feet); foe.SafeLeft = 0;
        }
        if (Vector3.DistanceSquared(feet, a.PrevFeet) > 36) a.PrevFeet = feet; t.Blend *= MathF.Exp(-9 * Dt);
        a.Feet = feet + t.Blend; a.Yaw = yaw; a.Velocity = speed; a.Grounded = (now.Flags & ActorFlags.Grounded) != 0; a.InWater = (now.Flags & ActorFlags.InWater) != 0;
        a.StaggerLeft = (now.Flags & ActorFlags.Reeling) != 0 ? 0.5f : (now.Flags & ActorFlags.Staggered) != 0 ? 0.2f : 0;
        float acting = MathF.Max(0, (view - now.ActionTick) * Dt);
        switch (a)
        {
            case Enemy e:
                Vital(e, t, s.Health, s.MaxHealth, view); if (e.Health == 0) { e.GoneFor += Dt; e.Attack = null; return; }
                e.Guarding = (now.Flags & ActorFlags.Guarding) != 0; e.Roused = (now.Flags & ActorFlags.Roused) != 0 ? 1 : 0; e.Calm = (now.Flags & ActorFlags.Wild) != 0 ? now.Trust / 200f : 0; e.Hummed = e.Calm > 0 && now.WildMood == 1;
                e.Mood = (EnemyMood)now.Mood; e.Target = ctx.Find(now.RidingOn) as Hero; e.Tumbling = (now.Flags & ActorFlags.Tumbling) != 0;
                e.Attack = now.ActionIndex > 0 && now.ActionIndex <= e.Kind.Attacks.Count ? e.Kind.Attacks[now.ActionIndex - 1] : null; if (e.Attack is { } k && acting > k.Windup + k.Active + k.Recovery) e.Attack = null; e.AttackTime = e.Attack is null ? 0 : acting; break;
            case Hero h:
                h.Climbing = now.Mood == ActorCodec.ClimbingMood; h.Gliding = now.Mood == ActorCodec.GlidingMood; (h.DownLeft, h.Help) = now.Mood is 0 or >= ActorCodec.ClimbingMood ? (0, 0) : (1, (now.Mood - 1) / 200f);          // the time left is only told to the one waiting
                h.Health = s.Health; h.MaxHealth = s.MaxHealth; h.Level = s.Level; Act(ref h.Action, now, acting); h.Leaping = (now.Flags & ActorFlags.Leaping) != 0; h.DodgeLeft = (now.Flags & ActorFlags.Dodging) != 0 ? 0.1f : 0; h.RallyLeft = (now.Flags & ActorFlags.Rallied) != 0 ? 0.1f : 0; h.HiddenLeft = (now.Flags & ActorFlags.Hidden) != 0 ? 0.1f : 0; h.HawkLeft = (now.Flags & ActorFlags.Hawk) != 0 ? 0.1f : 0; h.RainLeft = (now.Flags & ActorFlags.Raining) != 0 ? 0.1f : 0;
                var on = ctx.Find(now.RidingOn) as Mount; if (h.Riding is { } old) { if (old.Rider == h) old.Rider = null; if (old.Passenger == h) old.Passenger = null; }
                h.Riding = on; h.Seat = (byte)(on is not null && (now.Flags & ActorFlags.SecondSeat) != 0 ? 1 : 0); if (on is null) break; if (h.Seat == 1) on.Passenger = h; else on.Rider = h; break;
            case Mount m:
                m.Owner ??= ctx.Find(t.Owner) as Hero; if (m.Owner is { } o) o.Companion ??= m; Act(ref m.Action, now, acting); m.State = (Mounts.MountState)(now.Mood & 15); m.Doing = (Mounts.MountDoing)(now.Mood >> 4); m.Speed = Angles.Flat(speed).Length(); m.YawRate = Angles.Wrap(m.Yaw - m.PrevYaw) / Dt;
                m.ChargeLeft = (now.Flags & ActorFlags.Charging) != 0 ? 0.1f : 0; m.ChargeWindup = (now.Flags & ActorFlags.ChargeWindup) != 0 ? 0.1f : 0; m.Skidding = (now.Flags & ActorFlags.Skidding) != 0;
                if ((now.Flags & ActorFlags.Wild) != 0) { var w = m.Wild ??= new(); w.Trust = now.Trust / 50f; w.Mood = (Mounts.WildMood)now.WildMood; w.Suitor = ctx.Find(now.RidingOn) as Hero; }
                break;
        }
    }

    void Vital(Enemy e, Track t, int health, int most, float view)
    {
        e.MaxHealth = most; if (t.DeadAt != 0 || health == 0) { e.Health = 0; return; }
        foreach (var w in _wounds) if (w.On == e.Id && (w.Confirmed == 0 || view < w.Confirmed)) health -= w.Amount; e.Health = Math.Max(1, health);
    }
    void Act(ref ActionRun a, in ActorState s, float time)
    {
        var d = _codec.Action(s.ActionIndex); if (d is not null && time > d.Windup + d.Active + d.Recovery) d = null;
        a = d is null ? default : new() { Def = d, Time = time, StartTick = s.ActionTick };
    }
    /// <summary>A path that leaves and arrives at the right speeds, so turns stay round between snapshots.</summary>
    static Vector3 Curve(in ActorState a, in ActorState b, float t, float seconds)
    {
        if (seconds > 0.3f) return Vector3.Lerp(a.Feet, b.Feet, t);
        float t2 = t * t, t3 = t2 * t; var p = a.Feet * (2 * t3 - 3 * t2 + 1) + a.Velocity * (seconds * (t3 - 2 * t2 + t)) + b.Feet * (3 * t2 - 2 * t3) + b.Velocity * (seconds * (t3 - t2));
        return p with { Y = a.Feet.Y + (b.Feet.Y - a.Feet.Y) * t };
    }

    // ---- telling the screen ----

    void Raise(SimContext ctx)
    {
        foreach (var (e, _) in _now) Say(ctx, e);
        while (_later.Count > 0 && _later.Peek().Tick <= _view)
        {
            var what = _later.Dequeue().What;
            switch (what)
            {
                case EntityId id: _done.Add(id); break;
                case Shot s: ctx.Projectiles.Add(s.Body); break;
                case ISimEvent e:
                    if (e is FireLaid f) ctx.Hazards.Add(new() { At = f.At });
                    if (e is Splashed sp) Burst(ctx, sp.At); if (e is ShotEnded end) ctx.Projectiles.RemoveAll(p => p.Id == end.Shot);
                    Say(ctx, e); break;
            }
        }
        // Forgotten after the events, so whoever draws them can still find who they were about.
        foreach (var id in _done) Forget(id); _done.Clear();
    }
    void Say(SimContext ctx, ISimEvent e)
    {
        if (e is PartBroken b && ctx.Find(b.Enemy) is Enemy limb) limb.Broken = b.Part < 0 ? (byte)0 : (byte)(limb.Broken | 1 << b.Part);
        if (e is Items.WeaponChanged k && ctx.Find(k.Hero) is Hero other && other != Me) other.Look = new(k.Weapon, k.Cubes);
        if (e is Mounts.TackChanged t && ctx.Find(t.Mount) is Mount worn) worn.Look = t.Look;
        Pass(ctx, e);
    }
    static void Pass(SimContext ctx, ISimEvent e) { var about = EventCodec.Subject(e); if (about == EntityId.None || e is Spat || ctx.Find(about) is not null) ctx.Events.Add(e); }
    static void Burst(SimContext ctx, Vector3 at)
    {
        int best = -1; float near = 3; for (int i = 0; i < ctx.Projectiles.Count; i++) { float d = Vector3.Distance(ctx.Projectiles[i].At, at); if (d < near) { near = d; best = i; } }
        if (best >= 0) ctx.Projectiles.RemoveAt(best);
    }
}
