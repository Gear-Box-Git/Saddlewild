using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

/// <summary>Attacks that mark the ground, leap, dig or rouse friends, ground that goes on hurting, and what a creature leaves where it falls. Any creature may use them, bosses included.</summary>
public sealed partial class EnemySystem
{
    /// <summary>Share of the wind-up after which a line or a leap no longer follows you, warning of a digger's return, seconds a corpse lies before its last attack begins, and a shout's reach.</summary>
    const float Settles = 0.35f, Surfacing = 0.7f, PartingWait = 0.35f, Gravity = 22, Seethes = 0.5f;

    static float Share(Enemy e, AttackDef a) => a.Power > 0 ? Damage(e, a) / a.Power : 0;
    static void Soak(SimContext ctx, Enemy e, AttackDef a, Vector3 at, float radius)
    {
        if (a.Linger <= 0) return;
        ctx.Pools.Add(new() { At = at, Radius = radius, Life = a.Linger, Power = Share(e, a) * a.LingerPower, From = e.Id }); ctx.Events.Add(new PoolLaid(ctx.Tick, at, radius, a.Linger, new(a.Name)));
    }

    /// <summary>During the wind-up: settles where a line or a leap will land and shows it. True once it is settled, after which the creature only waits.</summary>
    static bool Mark(SimContext ctx, Enemy e, AttackDef a, Hero t)
    {
        if (a.Style is not (AttackStyle.Line or AttackStyle.Leap)) return false;
        if (e.Aimed) return true;
        if (e.AttackTime < a.Windup * Settles) return false;
        e.Aimed = true; float left = a.Windup - e.AttackTime; e.AttackDirection = e.Forward;
        if (a.Style == AttackStyle.Line) { e.Spot = e.Feet; ctx.Events.Add(new LineMarked(ctx.Tick, e.Id, e.Feet, e.Yaw, a.Range + e.HalfWidth, a.Width, left)); return true; }
        var to = Angles.Flat(t.Feet + Angles.Flat(t.Velocity) * 0.3f - e.Feet); float far = to.Length(); if (far > a.Range) to *= a.Range / far;
        e.Spot = Floor(ctx, Kept(e, e.Feet + to)); e.Yaw = Angles.Of(Angles.FlatUnit(e.Spot - e.Feet, e.Forward)); ctx.Events.Add(new GroundMarked(ctx.Tick, e.Spot, a.Radius, left + a.Active)); return true;
    }
    /// <summary>Bosses do not leave their arena, whatever they are chasing.</summary>
    static Vector3 Kept(Enemy e, Vector3 at) { var out_ = Angles.Flat(at - e.Home); return e.Boss && out_.Length() > e.Kind.Leash - 2 ? e.Home + Vector3.Normalize(out_) * (e.Kind.Leash - 7) : at; }
    static Vector3 Floor(SimContext ctx, Vector3 at) => ctx.World.Raycast(at + new Vector3(0, 3.5f, 0), -Vector3.UnitY, 9, out var floor) ? floor.Point : at;

    /// <summary>The active part of the newer styles. False leaves it to the older ones.</summary>
    bool Move(SimContext ctx, Enemy e, AttackDef a, Hero t, float active, out Vector3 going)
    {
        going = Vector3.Zero;
        switch (a.Style)
        {
            case AttackStyle.Line: if (!e.Struck) { e.Struck = true; Strip(ctx, e, a); } return true;
            case AttackStyle.Rouse: if (!e.Struck) { e.Struck = true; Rouse(ctx, e, a); } return true;
            case AttackStyle.Leap:
                if (e.Sent == 0) { e.Sent = 1; e.Grounded = false; e.Velocity.Y = Gravity * a.Active / 2 + (e.Spot.Y - e.Feet.Y) / a.Active; }
                else if (e.Grounded && !e.Struck && active > a.Active * 0.4f) Arrive(ctx, e, a);
                going = e.Struck ? Vector3.Zero : Angles.Flat(e.Spot - e.Feet) / MathF.Max(a.Active - active, 0.1f); if (going.Length() > 40) going *= 40 / going.Length(); return true;
            case AttackStyle.Burrow:
                if (a.Active - active > Surfacing) { var to = Angles.Flat(Kept(e, t.Feet) - e.Feet); if (to.Length() > 0.3f) { going = Vector3.Normalize(to) * MathF.Min(a.Speed, to.Length() / Dt); e.Yaw = Angles.Towards(e.Yaw, Angles.Of(to), 8 * Dt); } return true; }
                if (!e.Aimed) { e.Aimed = true; e.Spot = e.Feet; ctx.Events.Add(new GroundMarked(ctx.Tick, e.Feet, a.Radius, a.Active - active)); } return true;
            default: return false;
        }
    }

    /// <summary>A leap comes down, or a digger comes up.</summary>
    void Arrive(SimContext ctx, Enemy e, AttackDef a) { e.Struck = true; Blast(ctx, e.Id, e.Feet, a.Radius, Damage(e, a), a.Knock, a.Launch, e.Forward, "earth"); Soak(ctx, e, a, e.Feet, a.Radius); }

    void Strip(SimContext ctx, Enemy e, AttackDef a)
    {
        float length = a.Range + e.HalfWidth; var along = e.AttackDirection * length; var ground = new GroundHit(e.Spot, a.Width / 2, false, along); float yaw = Angles.Of(e.AttackDirection);
        ctx.Events.Add(new LineStruck(ctx.Tick, e.Spot, yaw, length, a.Width));
        foreach (var o in ctx.Actors.ToArray())
            if (o is Hero { Alive: true } h && ground.From(h.Feet) - h.HalfWidth < ground.Reach && MathF.Abs(h.Feet.Y - e.Spot.Y) < 3)
                combat.Resolve(ctx, new(e.Id, h.Id, ctx.NewHit(), ctx.Tick, Damage(e, a), DamageSource.Enemy, e.AttackDirection, a.Knock, a.Launch, 0.25f, ground));
        if (a.Linger > 0) for (float at = a.Width; at <= length; at += a.Width) Soak(ctx, e, a, Floor(ctx, e.Spot + e.AttackDirection * at), a.Width / 2);
    }

    static void Rouse(SimContext ctx, Enemy e, AttackDef a)
    {
        ctx.Events.Add(new FoesRoused(ctx.Tick, e.Id, a.Range));
        foreach (var o in ctx.Actors)
        {
            if (o is not Enemy { Alive: true } f || f == e || f.Pack != e.Pack || Vector3.Distance(f.Feet, e.Feet) > a.Range) continue;
            if (a.Boost > 0) { f.Roused = a.Seconds; f.Boost = a.Boost; }
            if (a.Mend > 0) f.Health = Math.Min(f.MaxHealth, f.Health + (int)(f.MaxHealth * a.Mend));
        }
    }

    /// <summary>Quick flat shots, one or a fan of them.</summary>
    static void Loose(SimContext ctx, Enemy e, AttackDef a, Hero t)
    {
        var from = e.Feet + new Vector3(0, e.Height * 0.7f, 0) + e.Forward * (e.HalfWidth + 0.2f); var to = t.Centre - from; float time = to.Length() / a.Speed; to += Angles.Flat(t.Velocity) * MathF.Min(time, 0.6f) * 0.45f;
        // It committed to a direction during the wind-up, so a late sidestep beats it. Only the height is still free.
        float rise = Math.Clamp(to.Y / MathF.Max(1, Angles.Flat(to).Length()), -0.8f, 0.8f), aim = Angles.Of(e.AttackDirection);
        for (int i = 0; i < a.Count; i++)
        {
            float turn = a.Count == 1 ? 0 : (i / (a.Count - 1f) - 0.5f) * a.Spread * MathF.PI / 180; var way = Vector3.Normalize(Angles.Forward(aim + turn) + new Vector3(0, rise, 0));
            var p = new Projectile { Id = ctx.NewId(), From = e.Id, At = from, Previous = from, Velocity = way * a.Speed, Power = Damage(e, a), Knock = a.Knock, Fall = 0, Radius = 0.25f, Kind = a.Shot, Life = (a.Range + 4) / a.Speed };
            ctx.Projectiles.Add(p); ctx.Events.Add(new Spat(ctx.Tick, e.Id, p.Id));
        }
    }

    /// <summary>Hurts heroes standing in it twice a second. True once it is gone.</summary>
    bool Seethe(SimContext ctx, Pool p)
    {
        float before = p.Life; p.Life -= Dt; if (p.Life <= 0) return true;
        if ((int)(before / Seethes) == (int)(p.Life / Seethes)) return false;
        foreach (var o in ctx.Actors.ToArray())
            if (o is Hero { Alive: true } h && (h.Riding?.Grounded ?? h.Grounded) && Angles.Flat(h.Feet - p.At).Length() < p.Radius && MathF.Abs(h.Feet.Y - p.At.Y) < 1.5f)
                combat.Resolve(ctx, new(p.From, h.Id, ctx.NewHit(), ctx.Tick, p.Power, DamageSource.Enemy, Vector3.UnitZ, 0, 0, 0, new(p.At, p.Radius, true)));
        return false;
    }

    /// <summary>Its last attack goes off where it fell, after a warning.</summary>
    void Part(SimContext ctx, Enemy e, AttackDef a)
    {
        float before = e.GoneFor, now = before + Dt;
        if (before < PartingWait && now >= PartingWait) { e.Spot = Floor(ctx, e.Feet); ctx.Events.Add(new GroundMarked(ctx.Tick, e.Spot, a.Radius, a.Windup)); }
        float goes = PartingWait + a.Windup; if (before < goes && now >= goes) { Blast(ctx, e.Id, e.Spot, a.Radius, Damage(e, a), a.Knock, a.Launch, e.Forward, "earth"); Soak(ctx, e, a, e.Spot, a.Radius); }
    }
}
