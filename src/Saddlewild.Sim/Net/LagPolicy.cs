using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Net;

/// <summary>Where creatures stood over the last second.</summary>
public sealed class PoseHistory
{
    const int Size = 64;
    sealed class Track { public readonly Vector3[] Feet = new Vector3[Size]; public readonly uint[] Tick = new uint[Size]; public uint Last; }
    readonly Dictionary<EntityId, Track> _tracks = []; readonly List<EntityId> _old = [];

    public void Record(uint tick, List<Actor> actors)
    {
        foreach (var a in actors)
        {
            if (a is Enemy or Mount { Passenger: not null }) Record(tick, a);
        }
        if (tick % 120 != 0) return;
        _old.Clear(); foreach (var (id, t) in _tracks) if (t.Last + Size < tick) _old.Add(id);
        foreach (var id in _old) _tracks.Remove(id);
    }

    public void Record(uint tick, Actor a)
    {
        if (!_tracks.TryGetValue(a.Id, out var t)) _tracks[a.Id] = t = new();
        t.Feet[tick % Size] = a.Feet; t.Tick[tick % Size] = t.Last = tick;
    }

    public bool Find(EntityId id, float tick, out Vector3 feet)
    {
        feet = default; if (tick < 0 || !_tracks.TryGetValue(id, out var t)) return false;
        uint a = (uint)tick, b = a + 1; float share = tick - a;
        if (t.Tick[a % Size] != a) return false;
        feet = t.Feet[a % Size]; if (t.Tick[b % Size] == b) feet = Vector3.Lerp(feet, t.Feet[b % Size], share);
        return true;
    }

    readonly List<(Actor Actor, Vector3 Feet)> _moved = [];
    /// <summary>Stands every living creature where it was at a tick. Call Restore straight after.</summary>
    public void Rewind(List<Actor> actors, float tick, HashSet<EntityId>? except = null)
    {
        foreach (var a in actors) if (a is Enemy { Alive: true } && except?.Contains(a.Id) != true && Find(a.Id, tick, out var then)) { _moved.Add((a, a.Feet)); a.Feet = then; }
    }
    public void Rewind(Actor a, float tick) { if (Find(a.Id, tick, out var then)) { _moved.Add((a, a.Feet)); a.Feet = then; } }
    public void Restore() { foreach (var (a, feet) in _moved) a.Feet = feet; _moved.Clear(); }
}

/// <summary>Host side. A distant player's hits count against what was on their screen, and hits on them wait for what they did about it.
/// Players only ever fight creatures, so nobody loses by the generosity.</summary>
public sealed class LagPolicy : ILagPolicy
{
    readonly record struct Held(HitRequest Hit, uint Due, Vector3 From, float Yaw, float Height, Content.AttackDef? Attack, Vector3 Stood, float Reach);
    readonly CombatResolver _combat = new(); readonly PoseHistory _poses = new(); readonly List<Held> _held = []; readonly Dictionary<EntityId, float> _behind = [];
    readonly List<(int From, int To, EntityId Hero)> _spans = []; int _mark; bool _releasing;

    /// <summary>How many ticks in the past this player sees creatures. Zero or less removes them.</summary>
    public void SetDelay(EntityId hero, float ticks)
    {
        if (ticks <= 0) { _behind.Remove(hero); _held.RemoveAll(h => h.Hit.Target == hero); }
        else _behind[hero] = MathF.Min(ticks, Protocol.MaxRewindMs * SimConst.TicksPerSecond / 1000f);
    }
    public int Dodged { get; private set; }

    public void BeginTick() => _spans.Clear();
    public void EndTick(SimContext ctx)
    {
        _poses.Record(ctx.Tick, ctx.Actors);
        for (int i = _thrown.Count - 1; i >= 0; i--)
        {
            var t = _thrown[i]; if (t.Settled == 0 && t.Foe.Grounded && t.Foe.StaggerLeft <= 0) t.Settled = ctx.Tick;
            if (!t.Foe.Alive || !_behind.TryGetValue(t.By, out float ticks) || t.Settled != 0 && ctx.Tick > t.Settled + ticks) _thrown.RemoveAt(i);
        }
        foreach (var e in ctx.Events)
        {
            if (e is not DamageDealt { Hit: { Staggered: true, Killed: false } hit } || !_behind.ContainsKey(hit.Attacker) || ctx.Find(hit.Target) is not Enemy foe) continue;
            var known = _thrown.Find(t => t.By == hit.Attacker && t.Foe == foe); if (known is null) _thrown.Add(new() { By = hit.Attacker, Foe = foe }); else known.Settled = 0;
        }
    }
    /// <summary>A creature a distant player has knocked about. Their screen throws it at once, so until it settles they see it where it is now, not where it was.</summary>
    sealed class Thrown { public EntityId By; public required Enemy Foe; public uint Settled; }
    readonly List<Thrown> _thrown = []; readonly HashSet<EntityId> _here = [];

    /// <summary>The player whose own step raised this event, if any.</summary>
    public EntityId MadeBy(int eventIndex) { foreach (var s in _spans) if (eventIndex >= s.From && eventIndex < s.To) return s.Hero; return EntityId.None; }

    public void Enter(SimContext ctx, Hero hero)
    {
        _mark = ctx.Events.Count; if (!_behind.TryGetValue(hero.Id, out float ticks)) return;
        _here.Clear(); foreach (var t in _thrown) if (t.By == hero.Id) _here.Add(t.Foe.Id);
        _poses.Rewind(ctx.Actors, ctx.Tick - ticks, _here); if (hero is { Seat: 1, Riding: { } under }) _poses.Rewind(under, ctx.Tick - ticks);        // a passenger acts from where they saw themselves
    }

    public void Leave(SimContext ctx, Hero hero)
    {
        _poses.Restore(); if (ctx.Events.Count > _mark) _spans.Add((_mark, ctx.Events.Count, hero.Id));
        for (int i = _held.Count - 1; i >= 0; i--)
        {
            var h = _held[i]; if (h.Hit.Target != hero.Id || h.Due > ctx.Tick) continue;
            _held.RemoveAt(i); var foe = ctx.Find(h.Hit.Attacker);
            // A bite is called off if the player has since stopped the biter. Spit is already on its way.
            if (h.Hit.Ground is null && h.Attack is not null && (foe is null or { Alive: false } || foe.StaggerLeft > 0) || !StillThere(h, hero)) { Dodged++; continue; }
            _releasing = true; _combat.Resolve(ctx, h.Hit); _releasing = false;
        }
    }

    static bool StillThere(in Held h, Hero hero)
    {
        if (h.Hit.Ground is { } g) return !(g.Jumped && !(hero.Riding?.Grounded ?? hero.Grounded)) && Angles.Flat(hero.Feet - g.At).Length() - hero.HalfWidth <= g.Reach + 0.3f;
        if (h.Attack is { } a) return CombatResolver.InArc(h.From, h.Yaw, h.Height, hero, h.Reach + 0.3f, a.ArcDegrees);
        return Angles.Flat(hero.Feet - h.Stood).Length() < 1;
    }

    public bool Hold(SimContext ctx, in HitRequest hit)
    {
        if (_releasing || !_behind.TryGetValue(hit.Target, out float ticks) || ctx.Find(hit.Target) is not Hero target || ctx.Find(hit.Attacker) is not Enemy foe) return false;
        _held.Add(new(hit, ctx.Tick + (uint)MathF.Round(ticks), foe.Feet, foe.Yaw, foe.Height, foe.Attack is { Projectile: false } bite ? bite : null, target.Feet, foe.Attack is { } used ? CombatResolver.ReachOf(foe, used) : 0)); return true;
    }
}
