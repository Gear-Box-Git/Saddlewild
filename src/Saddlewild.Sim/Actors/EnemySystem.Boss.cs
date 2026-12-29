using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

/// <summary>What bosses do beyond an ordinary creature: phases, rushes, rings, volleys and calls. All of it is read from their AttackDefs, so a new boss is mostly data.</summary>
public sealed partial class EnemySystem
{
    const float RoarSeconds = 1.7f, GiveUp = 5;

    static void Phases(SimContext ctx, Enemy e)
    {
        if (e.Target is null) return;
        int now = e.Kind.PhaseAt(e.Health, e.MaxHealth); if (now <= e.Phase) return;
        for (int p = e.Phase + 1; p <= now; p++) if (e.Kind.Stage(p).Sheds is { } part && e.Kind.Parts is { } parts) for (int i = 0; i < parts.Count; i++) if (parts[i].Name == part) CombatResolver.Break(ctx, e, i, false);
        e.Phase = now; e.ReadyAt = null; e.Next = e.Kind.Named(e.Kind.Stage(now).Opens); e.GuardDown = e.GuardLeft = 0; e.Attack = null; e.Roar = RoarSeconds; e.StaggerLeft = 0; e.Poise = 0; e.AttackWait = RoarSeconds + 0.3f; e.LastAttack = null; ctx.Events.Add(new PhaseBegan(ctx.Tick, e.Id, now));
    }

    /// <summary>The fight is over and nobody won: start afresh, without the young ones she called.</summary>
    static void Settle(SimContext ctx, Enemy e)
    {
        if (!e.Boss && e.Kind.Phases is null) return;
        e.Phase = 1; e.Poise = 0; e.LastAttack = e.Next = null; e.ReadyAt = null; e.GuardDown = e.GuardLeft = 0; e.Wear = null; Dismiss(ctx, e);
        if (e.Broken != 0) { e.Broken = 0; ctx.Events.Add(new PartBroken(ctx.Tick, e.Id, -1)); }
    }
    /// <summary>The young of a boss leave when it does.</summary>
    internal static void Dismiss(SimContext ctx, Enemy boss) { foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } o && o != boss && o.Pack == boss.Pack) { o.Health = 0; o.Attack = null; } }

    static Hero? Other(SimContext ctx, Enemy e)
    {
        Hero? best = null; float near = float.MaxValue;
        foreach (var a in ctx.Actors) if (a is Hero { Alive: true, HiddenLeft: <= 0 } h && Angles.Flat(h.Feet - e.Home).Length() <= e.Kind.Leash) { float d = Vector3.Distance(h.Feet, e.Feet); if (d < near) { near = d; best = h; } }
        return best;
    }

    /// <summary>Close in, turn to face, and choose an attack that fits where the target stands.</summary>
    Vector3 Stalk(SimContext ctx, Enemy e)
    {
        if (ctx.Tick % 240 == 0 && Other(ctx, e) is { } nearest) e.Target = nearest;       // with several heroes, she turns on whoever is close
        var t = e.Target!; var to = Angles.Flat(t.Feet - e.Feet); float gap = to.Length() - t.HalfWidth - e.HalfWidth, off = MathF.Abs(Angles.Wrap(Angles.Of(to) - e.Yaw)); var toward = Angles.FlatUnit(to, e.Forward);
        if (e.AttackWait <= 0 && e.Grounded && (Opening(ctx, e, gap, off) ?? (e.Next is null ? Choose(ctx, e, gap, off) : null)) is { } pick)
        {
            e.LastAttack = pick; Start(ctx, e, pick, e.Forward); return Vector3.Zero;
        }
        Face(e, t.Feet, 2.6f); float speed = Speed(e);
        if (gap > 1.6f) return toward * speed * (off > 1 ? 0.4f : 1);
        return new Vector3(-toward.Z, 0, toward.X) * e.OrbitSign * speed * 0.3f;
    }

    static AttackDef? Choose(SimContext ctx, Enemy e, float gap, float off)
    {
        float sum = 0; AttackDef? pick = null;
        foreach (var a in e.Kind.Attacks)
        {
            if (gap < a.MinRange || gap > a.Range + a.Lunge && !Anywhere(a) || !Usable(ctx, e, a)) continue;
            bool all = a.ArcDegrees >= 359; if (!all && off > 0.6f) continue;
            float w = a.Weight; if (a == e.LastAttack) w *= 0.25f;
            if (all && a.Style == AttackStyle.Strike && off > 1.3f) w *= 4;                                                          // someone is behind her
            sum += w; if (ctx.Random.NextFloat() * sum < w) pick = a;
        }
        return pick;
    }

    Vector3 Special(SimContext ctx, Enemy e, AttackDef a, Hero t, float active)
    {
        if (a.Style == AttackStyle.Rush)
        {
            foreach (var o in ctx.Actors.ToArray())
                if (!e.Struck && o is Hero { Alive: true } h && CombatResolver.InArc(e.Feet, e.Yaw, e.Height, h, CombatResolver.ReachOf(e, a), a.ArcDegrees))
                { e.Struck = true; combat.Resolve(ctx, new(e.Id, h.Id, ctx.NewHit(), ctx.Tick, Damage(e, a), DamageSource.Enemy, e.Forward, a.Knock, a.Launch, 0.3f)); }
            return e.AttackDirection * a.Speed;
        }
        if (Move(ctx, e, a, t, active, out var going)) return going;
        int due = Math.Min(a.Count, 1 + (int)(active / a.Active * a.Count));
        while (e.Sent < due)
        {
            int n = e.Sent++;
            switch (a.Style)
            {
                case AttackStyle.Rings:
                    float far = a.Range + e.HalfWidth, begins = a.Speed < 0 ? far : e.HalfWidth; ctx.Rings.Add(new() { At = e.Feet, Speed = a.Speed, Reach = begins, Most = a.Speed < 0 ? e.HalfWidth : far, Power = Damage(e, a), Knock = a.Knock, From = e.Id }); ctx.Events.Add(new RingLaid(ctx.Tick, e.Feet, begins, a.Speed, far)); break;
                case AttackStyle.Volley: Lob(ctx, e, a, t, n); break;
                case AttackStyle.Call: Answer(ctx, e, a.Calls![n % a.Calls.Count], n, a.Count); break;
            }
        }
        return Vector3.Zero;
    }

    /// <summary>After a rush has moved: a wall or a pillar stops her cold.</summary>
    static void Rushed(SimContext ctx, Enemy e, AttackDef a, float went)
    {
        float active = e.AttackTime - a.Windup; if (active < 0.12f || active >= a.Active || went > a.Speed * Dt * 0.35f) return;
        var back = -e.Forward * 3; CombatResolver.Topple(ctx, e, a.WallStun); e.Velocity = new(back.X, e.Velocity.Y, back.Z); e.AttackWait = 0.6f;
    }

    const float Pull = 12;
    /// <summary>The first shot goes where the target is heading, the rest close around, each to a marked spot.</summary>
    static void Lob(SimContext ctx, Enemy e, AttackDef a, Hero t, int n)
    {
        const float time = 1.25f; var spot = t.Feet + Angles.Flat(t.Velocity) * (n % 2 == 0 ? 0.55f : 0);
        if (n > 0) { float turn = ctx.Random.NextFloat() * MathF.Tau; spot += Angles.Forward(turn) * (1.5f + ctx.Random.NextFloat() * 4); }
        var out_ = Angles.Flat(spot - e.Home); if (out_.Length() > e.Kind.Leash - 8) spot = e.Home + Vector3.Normalize(out_) * (e.Kind.Leash - 8);   // never into the walls
        spot.Y = e.Boss ? e.Home.Y : e.Feet.Y; if (ctx.World.Raycast(spot + new Vector3(0, 3.5f, 0), -Vector3.UnitY, 8, out var floor)) spot = floor.Point;
        var from = e.Feet + new Vector3(0, e.Height * 0.85f, 0) + e.Forward * e.HalfWidth; var to = spot - from;
        var p = new Projectile { Id = ctx.NewId(), From = e.Id, At = from, Previous = from, Velocity = new(to.X / time, to.Y / time + Pull * time / 2, to.Z / time), Power = Damage(e, a), Knock = a.Knock, Radius = 0.5f, Blast = a.Radius, Linger = a.Linger, LingerPower = Damage(e, a) / MathF.Max(0.001f, a.Power) * a.LingerPower, Attack = a.Name, Kind = a.Shot };
        ctx.Projectiles.Add(p); ctx.Events.Add(new Spat(ctx.Tick, e.Id, p.Id)); ctx.Events.Add(new GroundMarked(ctx.Tick, spot, a.Radius, time));
    }

    void Land(SimContext ctx, Projectile p, Vector3 at)
    {
        Blast(ctx, p.From, at, p.Blast, p.Power, p.Knock, 0, p.Velocity, "goo");
        if (p.Linger > 0) { ctx.Pools.Add(new() { At = at, Radius = p.Blast, Life = p.Linger, Power = p.LingerPower, From = p.From }); ctx.Events.Add(new PoolLaid(ctx.Tick, at, p.Blast, p.Linger, new(p.Attack))); }
    }
    void Blast(SimContext ctx, EntityId from, Vector3 at, float radius, float power, float knock, float launch, Vector3 way, string kind)
    {
        ctx.Events.Add(new Burst(ctx.Tick, at, radius, kind));
        foreach (var o in ctx.Actors.ToArray())
            if (o is Hero { Alive: true } h && Angles.Flat(h.Feet - at).Length() - h.HalfWidth < radius && MathF.Abs(h.Feet.Y - at.Y) < 2.5f)
                combat.Resolve(ctx, new(from, h.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.Enemy, Angles.FlatUnit(h.Feet - at, way), knock, launch, 0.2f, new(at, radius, false)));
    }

    /// <summary>The young climb out around the edge of the fight, in turn.</summary>
    static void Answer(SimContext ctx, Enemy e, string kind, int n, int of)
    {
        if (ctx.World is not World.VoxelWorld w) return;
        var def = ctx.Content.Get<EnemyDef>(new(kind));
        for (int k = 0; k < 12; k++)
        {
            var at = (e.Boss ? e.Home : e.Feet) + Angles.Forward(e.Yaw + MathF.PI + (n - (of - 1) / 2f) * 0.7f + k * 0.45f) * (e.Boss ? MathF.Max(4, e.Kind.Leash - 11) : 7); at.Y = w.GroundAt(at.X, at.Z) + 0.01f; if (w.Overlaps(at, def.BodyHalfWidth, def.BodyHeight)) continue;
            var o = Spawn(ctx, def, e.Level, at, e.Pack, Angles.Of(e.Feet - at)); o.Target = e.Target; o.Mood = EnemyMood.Alert; o.Wait = 0.7f; o.AttackWait = 1.5f + n; ctx.Events.Add(new PackStirred(ctx.Tick, o.Id)); return;
        }
    }

    public static Enemy Spawn(SimContext ctx, EnemyDef kind, int level, Vector3 at, int pack, float yaw)
    {
        var e = new Enemy { Id = ctx.NewId(), Def = kind.Id, Kind = kind, Side = Side.Beasts, Level = level, Pack = pack, Home = at, WanderTo = at, HalfWidth = kind.BodyHalfWidth, Height = kind.BodyHeight, OrbitSign = ctx.Random.NextFloat() < 0.5f ? -1 : 1 };
        e.MaxHealth = e.Health = Math.Max(1, (int)(Progression.Formulas.EnemyHealth(level, kind.Rank) * kind.HealthScale)); e.Place(at, yaw); e.Grounded = true; ctx.Actors.Add(e); return e;
    }

    bool Spread(SimContext ctx, Ring r)
    {
        float from = r.Reach; r.Reach += r.Speed * Dt;
        foreach (var o in ctx.Actors.ToArray())
        {
            if (o is not Hero { Alive: true } h || r.Hit.Contains(h.Id) || MathF.Abs(h.Feet.Y - r.At.Y) > 2.5f) continue;
            float gap = Angles.Flat(h.Feet - r.At).Length(); if (r.Speed < 0 ? gap < r.Reach || gap > from + 0.3f : gap > r.Reach || gap < from - 0.3f) continue;
            if (!(h.Riding?.Grounded ?? h.Grounded)) continue;            // jumped
            r.Hit.Add(h.Id); combat.Resolve(ctx, new(r.From, h.Id, ctx.NewHit(), ctx.Tick, r.Power, DamageSource.Enemy, Angles.FlatUnit((h.Feet - r.At) * r.Speed, h.Forward), r.Knock, 3, 0.25f, new(r.At, r.Reach + 1.5f, true)));
        }
        return r.Speed < 0 ? r.Reach <= r.Most : r.Reach >= r.Most;
    }
}
