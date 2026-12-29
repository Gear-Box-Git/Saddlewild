using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>A turtle has gone under.</summary>
public sealed record Dived(uint Tick, EntityId Mount) : ISimEvent;
/// <summary>It is back at the surface. Leapt says it came out of the water with a bound.</summary>
public sealed record Surfaced(uint Tick, EntityId Mount, bool Leapt) : ISimEvent;
public sealed record ShellRaised(uint Tick, EntityId Mount) : ISimEvent;
public sealed record ShellDropped(uint Tick, EntityId Mount) : ISimEvent;
/// <summary>A blow has stopped at the Shell Wall. Perfect says it was raised just in time.</summary>
public sealed record ShellStruck(uint Tick, EntityId Mount, Vector3 At, bool Perfect) : ISimEvent;

/// <summary>Swims, dives while its breath lasts, and holds up a wall of shell that nothing from the front gets past. The meter is its breath, for both.
/// The rider steers under water by looking: up, down or level. Holding jump rises. Out of breath it floats up by itself, so nobody drowns.</summary>
public sealed class PondbackKit(IContentDb content, CombatResolver combat) : MountKit(content, combat, MountKind.Pondback)
{
    /// <summary>The camera's own tilt while riding, which counts as looking level, and how far off it still does.</summary>
    const float LevelLook = -0.19f, LookSlack = 0.1f;
    const float Plunge = 7, RiseSpeed = 5.5f, LeapSpeed = 6, WallSpeed = 2.4f, WallHold = 0.35f, BashAt = 0.12f, ShortOfBreath = 5;
    /// <summary>A wall raised this shortly before the blow throws the attacker off balance.</summary>
    public const float Perfect = 0.25f;
    readonly ActionDef _wall = content.Get<ActionDef>(new("skill.shell_wall"));

    static float Afloat(SimContext ctx, Mount m) => ctx.World.WaterLevel - m.Kind.Draught;
    /// <summary>Below the surface on purpose. One that merely finds itself there floats up.</summary>
    public static bool Under(SimContext ctx, Mount m) => m.Doing == MountDoing.Diving || m is { Doing: MountDoing.Shelled, InWater: true } && m.Feet.Y < Afloat(ctx, m) - 0.3f;

    // ---- the wall ----

    public override void Skill(SimContext ctx, Mount m, Hero r)
    {
        if (m.Doing == MountDoing.Shelled || !m.Grounded && !m.InWater) return;
        if (!Pay(ctx, m, r, m.Tuning.ChargeCost)) return;
        m.Doing = MountDoing.Shelled; m.ShellFor = 0; m.Skidding = false; ctx.Events.Add(new ShellRaised(ctx.Tick, m.Id));
    }

    /// <summary>One tick behind the wall. False once it has come down.</summary>
    bool Hold(SimContext ctx, Mount m, Hero r)
    {
        float was = m.ShellFor; m.ShellFor += Dt; if (was < BashAt && m.ShellFor >= BashAt) Bash(ctx, m, r);
        Breathe(ctx, m, r, m.Tuning.ChargeSeconds, 1.5f);
        if (m.Meter > 0 && ((r.Input.Held & Buttons.Dodge) != 0 || m.ShellFor < WallHold)) return true;
        m.Doing = MountDoing.None; m.ShellFor = 0; ctx.Events.Add(new ShellDropped(ctx.Tick, m.Id)); return false;
    }

    /// <summary>Raising the wall shoves away whatever stands in front.</summary>
    void Bash(SimContext ctx, Mount m, Hero r)
    {
        float power = r.HitPower(DamageSource.SaddleSkill) * _wall.Power * (1 + m.Gear.Rush);
        for (int i = 0; i < ctx.Actors.Count; i++)
            if (ctx.Actors[i] is Enemy { Alive: true } e && CombatResolver.InArc(m.Feet, m.Yaw, m.Height, e, _wall.Range + m.HalfWidth, _wall.ArcDegrees))
                Combat.Resolve(ctx, new(r.Id, e.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.SaddleSkill, Angles.FlatUnit(e.Feet - m.Feet, m.Forward), _wall.Knock, _wall.Launch, _wall.Stagger));
    }

    /// <summary>Turns the way the stick points, or by itself towards the nearest creature.</summary>
    static void FaceThreat(SimContext ctx, Mount m, Vector3 wish, float push)
    {
        float want = m.Yaw, near = 9;
        if (push > 0.2f) want = Angles.Of(wish);
        else foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, m.Feet) is var far && far < near) { near = far; want = Angles.Of(e.Feet - m.Feet); }
        Turn(m, want, m.Tuning.ChargeTurn, 40);
    }

    public override bool Drive(SimContext ctx, Mount m, Hero r, Vector3 wish, float push, ref Vector3 flat)
    {
        if (m.Doing != MountDoing.Shelled || !Hold(ctx, m, r)) return false;
        r.Buffered &= ~Buttons.Jump; FaceThreat(ctx, m, wish, push); flat = Angles.Approach(flat, wish * WallSpeed, 40 * Dt); return true;
    }

    /// <summary>The Shell Wall between this hero and a blow from some direction, if there is one: their own mount's, or one they shelter close behind.</summary>
    public static Mount? Behind(SimContext ctx, Hero h, in Vector3 direction)
    {
        foreach (var a in ctx.Actors)
        {
            if (a is not Mount { Doing: MountDoing.Shelled } m || Vector3.Dot(m.Forward, -Angles.FlatUnit(direction, -m.Forward)) <= 0.05f) continue;
            if (h.Riding == m) return m; if (h.Riding is not null) continue;
            var from = h.Feet - m.Feet; float back = -Vector3.Dot(from, m.Forward), side = Angles.Flat(from + m.Forward * back).Length();
            if (back is > 0 and < 3.2f && side < 1.6f && MathF.Abs(from.Y) < 1.5f) return m;
        }
        return null;
    }

    // ---- the water ----

    public override bool Ride(SimContext ctx, Mount m, Hero r)
    {
        if (Under(ctx, m)) { Swim(ctx, m, r); return true; }
        if (!m.InWater || m.Grounded || m.Doing == MountDoing.Shelled || (r.Buffered & Buttons.Jump) == 0) return false;
        r.Buffered = 0; r.BufferLeft = 0;
        string? no = m.Meter < 0.15f ? "let it catch its breath" : ctx.World.Move(m.Feet, m.HalfWidth, m.Height, new(0, -1.2f, 0), 0).Grounded ? "too shallow to dive" : null;
        if (no is not null) { ctx.Events.Add(new Refused(ctx.Tick, r.Id, no)); return false; }
        m.Doing = MountDoing.Diving; m.Velocity.Y = -Plunge; r.JumpHeld = true; ctx.Events.Add(new Dived(ctx.Tick, m.Id)); Swim(ctx, m, r); return true;
    }

    void Swim(SimContext ctx, Mount m, Hero r)
    {
        var wish = new Vector3(r.Input.Move.X, 0, r.Input.Move.Y); float push = MathF.Min(1, wish.Length()); bool walled = m.Doing == MountDoing.Shelled && Hold(ctx, m, r);
        if (!walled) m.Doing = MountDoing.Diving;
        bool jump = (r.Input.Held & Buttons.Jump) != 0; if (!jump) r.JumpHeld = false;                    // the press that began the dive does not end it
        if (!walled) Breathe(ctx, m, r, m.Kind.MeterSeconds, ShortOfBreath);
        bool rise = jump && !r.JumpHeld || m.Meter <= 0;

        float tilt = r.Input.AimPitch - LevelLook; tilt = MathF.Abs(tilt) < LookSlack ? 0 : Math.Clamp((tilt - MathF.Sign(tilt) * LookSlack) * 1.4f, -1.25f, 1.25f);
        float along = Vector3.Dot(wish, Angles.Forward(r.Input.AimYaw)), top = walled ? WallSpeed : m.SwimSpeed, up = MathF.Sin(tilt) * along * top;
        if (rise) up = MathF.Max(up, RiseSpeed);
        var flat = Angles.Flat(m.Velocity);
        if (walled) { FaceThreat(ctx, m, wish, push); flat = Angles.Approach(flat, wish * WallSpeed, 30 * Dt); m.Speed = flat.Length(); }
        else if (r.RushLeft > 0) flat = r.Rush;
        else flat = MountSystem.Steered(ctx, m, flat, wish, push, top * (1 - MathF.Abs(along) * (1 - MathF.Cos(tilt))));
        float vy = Angles.Approach(m.Velocity.Y, up, (up == 0 ? 9 : 24) * Dt), line = Afloat(ctx, m);

        var move = ctx.World.Move(m.Feet, m.HalfWidth, m.Height, new Vector3(flat.X, vy, flat.Z) * Dt, 1.05f);
        if (move.HitWall) { if (move.WallNormal.X != 0) flat.X = 0; else flat.Z = 0; m.Speed = MathF.Min(m.Speed, flat.Length() + 2); }
        if (move.HitCeiling && vy > 0 || move.Grounded && vy < 0) vy = 0;
        m.Feet = move.Feet; m.Grounded = false; m.InWater = true;
        if (m.Feet.Y >= line)
        {   // up again: a fast climb carries on into the air
            bool leap = vy > LeapSpeed; m.Feet.Y = leap ? MathF.Max(m.Feet.Y, line + 0.1f) : MathF.Max(line, MathF.Min(m.Feet.Y, line + 0.05f)); vy = leap ? MathF.Min(vy, 9) : 0;
            m.InWater = !leap; r.JumpHeld = true; if (m.Doing == MountDoing.Diving) m.Doing = MountDoing.None; ctx.Events.Add(new Surfaced(ctx.Tick, m.Id, leap));
        }
        m.Velocity = new(flat.X, vy, flat.Z);
    }

    /// <summary>Uses up breath, warning before it runs out.</summary>
    static void Breathe(SimContext ctx, Mount m, Hero r, float lasts, float warn)
    {
        if (m.Meter <= 0) return;
        lasts *= 1 + (m.Owner?.Gear.Breath ?? 0); m.Meter = MathF.Max(0, m.Meter - Dt / lasts);
        if (!m.WarnedLow && m.Meter * lasts < warn) { m.WarnedLow = true; ctx.Events.Add(new MountMeterLow(ctx.Tick, m.Id, warn)); }
        if (m.Meter <= 0) ctx.Events.Add(new Refused(ctx.Tick, r.Id, "out of breath"));
    }

    /// <summary>Afloat it fills its lungs at once; ashore, after the wall, it takes its time.</summary>
    public override void Refill(SimContext ctx, Mount m, float faster) { if (m.Rider is null || m.Doing != MountDoing.Shelled && !Under(ctx, m)) base.Refill(ctx, m, m.InWater ? faster * AfloatRefill : faster); }
    const float AfloatRefill = 2;
    public override void Stop(Mount m) { base.Stop(m); m.ShellFor = 0; }
}
