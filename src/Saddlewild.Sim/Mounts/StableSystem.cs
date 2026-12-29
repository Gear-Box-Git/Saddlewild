using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>A hero has changed mounts. The old one is gone from the world, and the new one stands, or is ridden, in its place.</summary>
public sealed record MountSwapped(uint Tick, EntityId Hero, EntityId From, EntityId To, bool Ridden) : ISimEvent;

/// <summary>All of a hero's mounts, whenever any of them changes. A joined player's copy of the list comes from this.</summary>
public sealed record StableTold(uint Tick, EntityId Hero, IReadOnlyList<MountRecord> Mounts) : IPersonalEvent;

/// <summary>The mounts a hero has but is not using, and changing between them. Host only.</summary>
public sealed class StableSystem(MountKits kits) : ISimSystem
{
    /// <summary>Seconds between changes.</summary>
    public const float Pause = 0.6f;
    /// <summary>Falling or flying this far above the ground counts as in the air. A jump does not.</summary>
    const float HighUp = 3;
    sealed record Away(int Health, int MaxHealth, float Meter, float RetreatLeft, uint Since);
    readonly Dictionary<Guid, Away> _away = []; readonly Dictionary<EntityId, uint> _again = []; readonly Dictionary<EntityId, MountRecord[]> _told = [];

    public void Step(SimContext ctx)
    {
        foreach (var (h, c) in ctx.Commands) if (c is MountOrder o && (o is ChooseMount && _again.TryGetValue(h.Id, out uint soon) && ctx.Tick < soon ? "one at a time" : Do(ctx, h, o)) is { } no) ctx.Events.Add(new Refused(ctx.Tick, h.Id, no));
        for (int i = ctx.Actors.Count - 1; i >= 0; i--) if (ctx.Actors[i] is Hero { Swap: not 0 } h) { int way = h.Swap; h.Swap = 0; Next(ctx, h, way); }
        Together(ctx);
        foreach (var a in ctx.Actors)
        {
            if (a is not Mount { Owner: { } keeper } m) continue; if ((ctx.Tick + m.Id.Value) % 15 == 0) MountCare.Refresh(keeper, m);
            // An order given while the world was paused is told here too.
            if (m.LookTold is { } was && !ReferenceEquals(was, m.Look)) ctx.Events.Add(new TackChanged(ctx.Tick, m.Id, m.Look)); m.LookTold = m.Look;
        }
        foreach (var a in ctx.Actors) if (a is Hero o && !(_told.TryGetValue(o.Id, out var was) && Same(was, o.Stable))) { var now = _told[o.Id] = [.. o.Stable]; ctx.Events.Add(new StableTold(ctx.Tick, o.Id, now)); }
    }

    readonly Dictionary<EntityId, float> _ridden = []; readonly Dictionary<Guid, uint> _hungry = [];
    /// <summary>Bond grows by riding, a point for every hundred metres, and by fights won side by side.</summary>
    void Together(SimContext ctx)
    {
        for (int n = 0, all = ctx.Events.Count; n < all; n++)
        {
            if (CalmSystem.Settled(ctx, ctx.Events[n]) is not { } e) continue;
            foreach (var a in ctx.Actors) if (a is Hero { Alive: true, Companion: { State: not MountState.Retreated } m } h && Vector3.Distance(m.Feet, e.Feet) < 30 && MountCare.IndexOf(h, m.Record) is var i and >= 0) MountCare.AddBond(ctx, h, i, e.Kind.Rank switch { Content.EnemyRank.Boss => 30, Content.EnemyRank.Elite => 8, _ => 2 });
        }
        foreach (var a in ctx.Actors)
        {
            if (a is not Hero { Riding: { } m } h) continue;
            float far = _ridden.GetValueOrDefault(h.Id) + Vector3.Distance(m.Feet, m.PrevFeet); if (far >= 100) { far -= 100; if (MountCare.IndexOf(h, m.Record) is var i and >= 0) MountCare.AddBond(ctx, h, i, 1); }
            _ridden[h.Id] = MathF.Min(far, 100);
        }
    }

    /// <summary>Does what a player asks with one of their mounts. Returns why not, or null when done.</summary>
    public string? Do(SimContext ctx, Hero h, MountOrder order)
    {
        if (!h.Alive) return "not while you are down"; if (MountCare.WhyNot(h, order) is { } no) return no;
        int at = MountCare.IndexOf(h, order.Mount); var r = h.Stable[at]; var here = h.Companion is { } c && c.Record == r.Id ? c : null;
        switch (order)
        {
            case ChooseMount: { string? why = ChangeTo(ctx, h, r); if (why is null) _again[h.Id] = ctx.Tick + (uint)(Pause * SimConst.TicksPerSecond); return why; }
            case NameMount o: h.Stable[at] = r with { Name = MountCare.Clean(o.Name) }; return null;
            case FeedMount:
                if (_hungry.TryGetValue(r.Id, out uint until) && ctx.Tick < until) return "it is full for now"; if (MountRules.DefOf(ctx.Content, r.Kind) is not { } def) return "made by a newer version of the game";
                if (!Pantry.Take(h, def.Food)) return "you have none of its food";
                _hungry[r.Id] = ctx.Tick + (uint)(MountCare.FedFor * SimConst.TicksPerSecond); MountCare.AddBond(ctx, h, at, MountCare.FeedBond); if (here is null) return null;
                if (here.State != MountState.Retreated) here.Health = here.MaxHealth; here.Meter = 1; ctx.Events.Add(new MountFed(ctx.Tick, h.Id, here.Id)); return null;
            case PutOnTack o:
                {
                    var slot = h.Items!.Def(h.Items.Find(o.Item)!)!.Tack!; var old = MountCare.Worn(h, r, slot)?.Uid;
                    for (int i = 0; i < h.Stable.Count; i++) if (h.Stable[i].Tack.Contains(o.Item)) h.Stable[i] = h.Stable[i] with { Tack = [.. h.Stable[i].Tack.Where(t => t != o.Item)] };
                    h.Stable[at] = r with { Tack = [.. r.Tack.Where(t => t != old), o.Item] }; break;
                }
            case TakeOffTack o: h.Stable[at] = r with { Tack = [.. r.Tack.Where(t => t != o.Item)] }; break;
            case ReleaseMount:
                if (here is not null && ChangeTo(ctx, h, h.Stable[at == 0 ? 1 : 0]) is { } stuck) return stuck;
                h.Stable.RemoveAt(at); _away.Remove(r.Id); return null;
        }
        if (h.Companion is { } m) MountCare.Refresh(h, m); return null;
    }

    static bool Same(MountRecord[] a, List<MountRecord> b) { if (a.Length != b.Count) return false; for (int i = 0; i < a.Length; i++) if (!ReferenceEquals(a[i], b[i])) return false; return true; }

    public static Medium MediumOf(SimContext ctx, Hero h)
    {
        Actor a = h.Riding is { } m ? m : h;
        if (a.InWater) return Medium.DeepWater; if (a.Grounded) return Medium.Ground;
        float below = ctx.World is World.VoxelWorld w ? MathF.Max(w.GroundAt(a.Feet.X, a.Feet.Z), w.WaterLevel) : 0; return a.Feet.Y - below > HighUp ? Medium.Air : Medium.Ground;
    }

    /// <summary>Why this mount cannot come now, or null.</summary>
    public string? WhyNot(SimContext ctx, Hero h, MountRecord to)
    {
        if (MountRules.DefOf(ctx.Content, to.Kind) is not { } def) return "made by a newer version of the game";
        var at = MediumOf(ctx, h);
        if (!MountRules.CanSwapTo(to.Kind, at)) return at == Medium.Air ? "only an owl can meet you in the air" : "too deep for that mount";
        if (_away.TryGetValue(to.Id, out var a) && a.RetreatLeft - (ctx.Tick - a.Since) * SimConst.Dt > 0) return "that mount is resting";
        return null;
    }

    void Next(SimContext ctx, Hero h, int way)
    {
        if (!h.Alive || _again.TryGetValue(h.Id, out uint wait) && ctx.Tick < wait) return;
        var row = MountRules.InOrder(h.Stable).ToList(); int n = row.Count, now = row.FindIndex(r => r.Id == h.Companion?.Record); string? no = n < 2 ? "you have no other mount yet" : null;
        for (int i = 1; i < n || now < 0 && i <= n; i++)
        {
            var to = row[((now < 0 && way > 0 ? -1 : Math.Max(0, now)) + way * i % n + n) % n]; if (WhyNot(ctx, h, to) is { } why) { no ??= why; continue; }
            no = ChangeTo(ctx, h, to); break;
        }
        if (no is not null) ctx.Events.Add(new Refused(ctx.Tick, h.Id, no)); else _again[h.Id] = ctx.Tick + (uint)(Pause * SimConst.TicksPerSecond);
    }

    /// <summary>Changes to a mount from the hero's stable, from the saddle or on foot. Returns why it could not, or null when done.</summary>
    public string? ChangeTo(SimContext ctx, Hero h, MountRecord to)
    {
        if (h.Companion?.Record == to.Id) return "already with you";
        if (WhyNot(ctx, h, to) is { } no) return no;
        if (h.Seat == 1) return "hop off first";
        if (h.Companion?.Passenger is not null && MediumOf(ctx, h) == Medium.DeepWater) return "your friend is still aboard";
        var old = h.Companion; bool riding = h.Riding is not null, lift = !riding && MediumOf(ctx, h) != Medium.Ground;          // it cannot run up to someone falling or swimming
        Actor from = riding ? h.Riding! : h; var m = Make(ctx, h, to, from.Feet, from.Yaw);
        if (riding || lift)
        {
            if (Room(ctx, m, from.Feet) is not { } at) return "no room for that mount here";
            m.Place(at, from.Yaw); m.Velocity = from.Velocity; m.Speed = MathF.Min(Angles.Flat(from.Velocity).Length(), m.RunSpeed); m.Grounded = from.Grounded; m.InWater = from.InWater;
        }
        if (!from.Grounded && old is { Kind.Wingbeats: > 0 }) m.Wingbeats = Math.Min(m.Wingbeats, old.Wingbeats);             // two owls do not climb twice as high
        if (old is not null) { Put(ctx, old); m.State = old.State == MountState.Returning ? MountState.Returning : MountState.Following; }
        _away.Remove(to.Id); h.Companion = m; ctx.Actors.Add(m);
        if (riding) { m.State = MountState.Ridden; m.Rider = h; h.Riding = m; m.YawRate = old!.YawRate; m.Skidding = false; }
        else if (lift) { var v = h.Velocity; MountSystem.Climb(ctx, m, h); m.Velocity = v; h.Leaping = false; h.RushLeft = h.DodgeLeft = 0; }
        else if (old is not null && old.State is MountState.Following or MountState.Returning && Vector3.Distance(old.Feet, h.Feet) < 15 && Room(ctx, m, old.Feet) is { } spot) { m.Place(spot, old.Yaw); m.Grounded = old.Grounded; }
        else MountSystem.BringClose(ctx, m, h, 4);
        ctx.Events.Add(new MountSwapped(ctx.Tick, h.Id, old?.Id ?? EntityId.None, m.Id, riding || lift)); return null;
    }

    /// <summary>Takes a mount out of the world, remembering how it was.</summary>
    void Put(SimContext ctx, Mount m)
    {
        if (m.Passenger is { } friend) SecondSeat.SetDown(ctx, friend); kits.Of(m).Stop(m); m.Rider = null; ctx.Actors.Remove(m); _away[m.Record] = new(m.Health, m.MaxHealth, m.Meter, m.State == MountState.Retreated ? m.RetreatLeft : 0, ctx.Tick);
    }

    Mount Make(SimContext ctx, Hero h, MountRecord to, Vector3 at, float yaw)
    {
        var m = MountRules.Create(ctx, MountRules.DefOf(ctx.Content, to.Kind)!.Id, to.Level, at, yaw); m.Owner = h; m.Record = to.Id; MountCare.Refresh(h, m); m.MaxHealth = m.Health = MountRules.HealthOf(m); if (!_away.TryGetValue(to.Id, out var a)) return m;
        // Time in the stable heals and gives breath back as time outside would.
        float gone = (ctx.Tick - a.Since) * SimConst.Dt; if (a.RetreatLeft > 0) return m;
        m.Health = Math.Clamp((int)(m.MaxHealth * ((float)a.Health / a.MaxHealth + gone / 15)), 1, m.MaxHealth); m.Meter = MathF.Min(1, a.Meter + gone / m.Tuning.MeterRefill); return m;
    }

    /// <summary>The spot itself, or a little above it, if this mount fits there.</summary>
    static Vector3? Room(SimContext ctx, Mount m, Vector3 at)
    {
        if (ctx.World is not World.VoxelWorld w) return at;
        for (int up = 0; up < 4; up++, at.Y += 0.5f) if (!w.Overlaps(at, m.HalfWidth, m.Height)) return at;
        return null;
    }
}
