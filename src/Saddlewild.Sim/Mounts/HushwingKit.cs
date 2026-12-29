using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>How a flyer handles in the air.</summary>
/// <param name="GlideSpeed">Metres a second with the stick held; SlowSpeed with it let go. Each has its own rate of sinking.</param>
/// <param name="BeatWait">Seconds between two wingbeats.</param>
/// <param name="FloatBeatSeconds">Resting on water gives one beat back in this time, so nobody is stranded at sea.</param>
/// <param name="DropReach">How far off a dive can pick its target.</param>
/// <param name="DropHeightBonus">Extra share of damage for a dive from DropFullHeight metres or more.</param>
public sealed record FlightTuning(ContentId Id, float GlideSpeed, float SlowSpeed, float Sink, float SlowSink, float Turn, float Acceleration, float BeatWait,
    float FloatBeatSeconds, float DropReach, float DropFullHeight, float DropHeightBonus) : IContentDef;

/// <summary>One beat of the wings. Left counts those that remain.</summary>
public sealed record WingBeat(uint Tick, EntityId Mount, int Left) : ISimEvent;
/// <summary>It has folded its wings to dive.</summary>
public sealed record DropBegan(uint Tick, EntityId Mount) : ISimEvent;

/// <summary>The Hushwing: five wingbeats of height, then a glide that never turns into a fall. Its beats come back when it stands on something.
/// Talon Drop dives on whoever the rider looks at, and hits harder from higher up.</summary>
public sealed class HushwingKit(IContentDb content, CombatResolver combat) : MountKit(content, combat, MountKind.Hushwing)
{
    const float AirStep = 0.55f;
    readonly FlightTuning _f = content.Get<FlightTuning>(new("tuning.flight.hushwing"));
    readonly ActionDef _drop = content.Get<ActionDef>(new("skill.talon_drop"));

    public override void Refill(SimContext ctx, Mount m, float faster)
    {
        base.Refill(ctx, m, faster); m.Doing = m.Grounded || m.InWater ? MountDoing.None : MountDoing.Gliding; m.BeatWait = MathF.Max(0, m.BeatWait - Dt);
        if (m.Grounded) { m.Wingbeats = m.Kind.Wingbeats; m.FloatFor = 0; }
        else if (m.InWater && m.Wingbeats < m.Kind.Wingbeats) { if ((m.FloatFor += Dt) >= _f.FloatBeatSeconds) { m.FloatFor = 0; m.Wingbeats++; } }
        else m.FloatFor = 0;
    }

    public override void Stop(Mount m) { base.Stop(m); m.DropMark = EntityId.None; }

    public override bool Ride(SimContext ctx, Mount m, Hero r)
    {
        if (m.ChargeWindup > 0 || m.ChargeLeft > 0) { Dive(ctx, m, r); return true; }
        bool beat = (r.Buffered & Buttons.Jump) != 0 && m.BeatWait <= 0;
        if (!beat && (m.Grounded || m.InWater)) return false;                        // on its feet, or paddling
        float vy = m.Velocity.Y;
        if (beat)
        {
            r.Buffered = 0; r.BufferLeft = 0;
            if (m.Wingbeats > 0)
            {
                vy = m.Tuning.JumpSpeed; m.Wingbeats--; m.BeatWait = _f.BeatWait; m.Skidding = false; ctx.Events.Add(new WingBeat(ctx.Tick, m.Id, m.Wingbeats));
                if (m.Wingbeats == 1) ctx.Events.Add(new MountMeterLow(ctx.Tick, m.Id, 1));
            }
            else { beat = false; ctx.Events.Add(new Refused(ctx.Tick, r.Id, "no wingbeats left, land to rest")); if (m.InWater) return false; }
        }
        var wish = new Vector3(r.Input.Move.X, 0, r.Input.Move.Y); float push = MathF.Min(1, wish.Length()); bool steer = push > 0.12f;
        Turn(m, steer ? Angles.Of(wish) : m.Yaw, steer ? _f.Turn : 0, 14);
        float fast = steer ? _f.SlowSpeed + (_f.GlideSpeed - _f.SlowSpeed) * push : _f.SlowSpeed; if ((r.Input.Held & Buttons.Walk) != 0) fast = _f.SlowSpeed;
        m.Speed = Angles.Approach(m.Speed, fast * (1 + m.Gear.Speed), _f.Acceleration * Dt);
        var flat = r.RushLeft > 0 ? r.Rush : Angles.Approach(Angles.Flat(m.Velocity), m.Forward * m.Speed, 30 * Dt);
        Glide(ctx, m, flat, vy, beat, Sink(m.Speed)); HeroSystem.PushOut(ctx, m);
        m.Speed = MathF.Min(m.Speed, MathF.Max(0, Vector3.Dot(Angles.Flat(m.Velocity), m.Forward)) + 3);                                  // a wall costs the speed
        return true;
    }

    float Sink(float speed) => _f.SlowSink + (_f.Sink - _f.SlowSink) * Math.Clamp((speed - _f.SlowSpeed) / (_f.GlideSpeed - _f.SlowSpeed), 0, 1);

    /// <summary>One tick on spread wings: it rises as any leap does, and coming down it is held to a gentle sinking.</summary>
    void Glide(SimContext ctx, Mount m, Vector3 flat, float vy, bool leaving, float sink)
    {
        vy = vy < -sink ? MathF.Min(-sink, vy + 110 * Dt) : MathF.Max(-sink, vy - m.Tuning.Gravity * Dt);
        HeroSystem.MoveBody(ctx, m, flat, vy, 0, 1, leaving, AirStep);
    }

    // ---- without a rider ----

    /// <summary>In the air it always has the strength to reach its hero, but nobody can use it to climb: the beats are for riders.</summary>
    public override bool Loose(SimContext ctx, Mount m, Hero o)
    {
        if (m.Action.Running || m.RunOn > 0 || m.State is not (MountState.Following or MountState.Returning)) return false;
        if (m.State == MountState.Returning && o.WantsMount <= 0) m.State = MountState.Following;
        Vector3 goal; float speed;
        if (m.State == MountState.Returning)
        {
            if (MountSystem.TakeUp(ctx, m, o)) return true;
            float gap = Angles.Flat(o.Feet - m.Feet).Length(); goal = o.Feet + Angles.Flat(o.Velocity) * Math.Clamp(gap / m.Tuning.CallSpeed, 0, 1.2f); speed = MathF.Max(7, MathF.Min(m.Tuning.CallSpeed, 6 + gap * 2.2f));
        }
        else if (o.Alive && MountSystem.Foe(ctx, m, o) is { } foe) { goal = foe.Feet; speed = 9; }
        else (goal, speed, _) = MountSystem.Heel(m, o);
        var to = goal - m.Feet; float far = Angles.Flat(to).Length();
        if (far < (m.Grounded ? 7 : 3.5f) && MathF.Abs(to.Y) < 1.6f) return false;                 // near enough to walk: it comes down, bites and keeps company as any mount does
        if (m.InWater && far < 3 && to.Y < 1.6f) return false;
        Turn(m, far > 0.3f ? Angles.Of(to) : m.Yaw, 7, 60); m.Speed = Angles.Approach(m.Speed, MathF.Min(MathF.Max(speed, 5), 2 + far * 2.5f), 30 * Dt);
        float height = goal.Y + MathF.Min(3, MathF.Max(0, far - 2) * 0.4f);
        if (ctx.World is World.VoxelWorld w && far > 2) { var ahead = m.Feet + m.Forward * 3; height = MathF.Max(height, w.GroundAt(ahead.X, ahead.Z) + 1.2f); }
        if (m.StuckFor > 0.1f) height = MathF.Max(height, m.Feet.Y + 3);              // over whatever is in the way
        float vy = Angles.Approach(m.Velocity.Y, Math.Clamp((height - m.Feet.Y) * 3, -9, 10), 60 * Dt); var before = m.Feet;
        HeroSystem.MoveBody(ctx, m, m.Forward * m.Speed, vy, 0, 1, vy > 0.5f, AirStep);
        m.StuckFor = far > 2 && Angles.Flat(m.Feet - before).Length() < m.Speed * Dt * 0.3f ? m.StuckFor + Dt : 0;
        if (m.StuckFor > 1.5f || Angles.Flat(o.Feet - m.Feet).Length() > 60) MountSystem.BringClose(ctx, m, o, 14);
        return true;
    }

    // ---- Talon Drop ----

    public override void Skill(SimContext ctx, Mount m, Hero r)
    {
        if (m.ChargeWindup > 0 || m.ChargeLeft > 0) return;
        if (m.InWater) { ctx.Events.Add(new Refused(ctx.Tick, r.Id, "take off first")); return; }
        if (!Pay(ctx, m, r, m.Tuning.ChargeCost)) return;
        m.ChargeWindup = m.Tuning.ChargeWindup; m.Skidding = false; m.DropFrom = m.Feet.Y;
        m.DropMark = Mark(ctx, m, r)?.Id ?? EntityId.None; m.Velocity.Y = m.Grounded ? 10 : MathF.Max(m.Velocity.Y, 3.5f);
        ctx.Events.Add(new DropBegan(ctx.Tick, m.Id));
    }

    /// <summary>Whoever is nearest to where the rider looks, in plain sight and not above.</summary>
    public Enemy? Mark(SimContext ctx, Mount m, Hero r)
    {
        Enemy? best = null; float least = float.MaxValue; var eye = m.Centre;
        foreach (var a in ctx.Actors)
        {
            if (a is not Enemy { Alive: true } e || e.Feet.Y > m.Feet.Y + 3 || m.Feet.Y - e.Feet.Y > 45) continue;
            var to = Angles.Flat(e.Feet - m.Feet); float gap = to.Length() - e.HalfWidth; if (gap > _f.DropReach + MathF.Max(0, m.Feet.Y - e.Feet.Y) * 0.4f) continue;
            float off = MathF.Abs(Angles.Wrap(Angles.Of(to) - r.AimYaw)); if (off > 1.1f && gap > 4) continue;
            float score = gap * 0.5f + off * 8; if (score >= least) continue;
            var look = e.Centre - eye; if (ctx.World.Raycast(eye, look, MathF.Max(0.1f, look.Length() - 1.2f), out _)) continue;
            least = score; best = e;
        }
        return best;
    }

    void Dive(SimContext ctx, Mount m, Hero r)
    {
        m.Doing = MountDoing.Dropping; var mark = ctx.Find(m.DropMark) as Enemy; if (mark is { Alive: false }) mark = null;
        if (m.ChargeWindup > 0)
        {   // hang for a moment, talons out
            m.ChargeWindup -= Dt; if (mark is not null) Turn(m, Angles.Of(mark.Feet - m.Feet), 12, 90);
            Glide(ctx, m, Angles.Approach(Angles.Flat(m.Velocity), m.Forward * 3, 30 * Dt), m.Velocity.Y, m.Velocity.Y > 0, 1);
            m.DropFrom = MathF.Max(m.DropFrom, m.Feet.Y); if (m.ChargeWindup <= 0) { m.ChargeWindup = 0; m.ChargeLeft = m.Tuning.ChargeSeconds; }
            return;
        }
        m.ChargeLeft -= Dt; var way = mark is not null ? mark.Centre - m.Feet : m.Forward * 0.8f - Vector3.UnitY;
        way = way.LengthSquared() > 0.01f ? Vector3.Normalize(way) : -Vector3.UnitY; if (way.Y > -0.2f) way = Vector3.Normalize(way with { Y = -0.2f });
        if (mark is not null && Angles.Flat(way).LengthSquared() > 0.01f) { m.Yaw = Angles.Towards(m.Yaw, Angles.Of(way), 14 * Dt); m.YawRate = 0; }
        var v = Angles.Approach(m.Velocity, way * m.Tuning.ChargeSpeed, 170 * Dt); var before = m.Feet;
        HeroSystem.MoveBody(ctx, m, Angles.Flat(v), v.Y, 0, 1, false, AirStep);
        bool struck = false; foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && Touches(m, e)) { struck = true; break; }
        bool stopped = Vector3.Distance(m.Feet, before) < m.Tuning.ChargeSpeed * Dt * 0.2f && m.ChargeLeft < m.Tuning.ChargeSeconds - 0.15f;
        if (struck || m.Grounded || m.InWater || stopped) Strike(ctx, m, r);
        else if (m.ChargeLeft <= 0) { Stop(m); m.Speed = Angles.Flat(m.Velocity).Length(); }            // too high: it spreads its wings again
    }

    static bool Touches(Mount m, Enemy e) => Angles.Flat(e.Feet - m.Feet).Length() < e.HalfWidth + 0.9f && m.Feet.Y < e.Feet.Y + e.Height + 0.3f && m.Feet.Y + m.Height > e.Feet.Y;

    void Strike(SimContext ctx, Mount m, Hero r)
    {
        float fell = MathF.Max(0, m.DropFrom - m.Feet.Y), power = r.HitPower(DamageSource.SaddleSkill) * _drop.Power * (1 + m.Gear.Rush) * (1 + _f.DropHeightBonus * MathF.Min(1, fell / _f.DropFullHeight));
        Stop(m); r.SafeLeft = MathF.Max(r.SafeLeft, 0.3f); m.Speed = 2; m.Velocity = m.Forward * 2 + new Vector3(0, m.Grounded || m.InWater ? 0 : 5, 0);
        ctx.Events.Add(new Shockwave(ctx.Tick, m.Feet, _drop.Range, _drop.Id.Value));
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Enemy { Alive: true } e || !CombatResolver.InArc(m.Feet, m.Yaw, m.Height, e, _drop.Range, _drop.ArcDegrees)) continue;
            Combat.Resolve(ctx, new(r.Id, e.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.SaddleSkill, Angles.FlatUnit(e.Feet - m.Feet, m.Forward), _drop.Knock, _drop.Launch, _drop.Stagger));
        }
    }
}
