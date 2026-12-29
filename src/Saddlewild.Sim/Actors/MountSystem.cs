using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Actors;

/// <summary>Moves mounts: under a rider, coming to a whistle, or keeping their hero company and biting whatever bites them.</summary>
public sealed class MountSystem(IContentDb content, CombatResolver combat) : ISimSystem
{
    const float Dt = SimConst.Dt, StepUp = 1.05f, SeatReach = 1.9f;
    readonly ActionDef _charge = content.Get<ActionDef>(new("skill.charge")), _bite = content.Get<ActionDef>(new("attack.emberjack.bite"));

    public void Step(SimContext ctx)
    {
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Mount { Wild: null } m) continue;             // wild ones belong to TamingSystem
            if (m.Owner is { } mine) ctx.Lag?.Enter(ctx, mine);
            m.BiteWait = MathF.Max(0, m.BiteWait - Dt); Mend(m);
            if (!m.Charging) m.Meter = MathF.Min(1, m.Meter + Dt / m.Tuning.MeterRefill * (1 + (m.Owner?.Gear.Breath ?? 0)));
            if (m.Meter > 0.5f) m.WarnedLow = false;
            if (m.Rider is { } r) Ridden(ctx, m, r); else Loose(ctx, m);
            if (m.Feet.Y < -20 && m.Owner is { } o) BringClose(ctx, m, o, 5);
            if (m.Owner is { } still) ctx.Lag?.Leave(ctx, still);
        }
        for (int i = ctx.Hazards.Count - 1; i >= 0; i--) Burn(ctx, i);
    }

    // ---- under a rider ----

    void Ridden(SimContext ctx, Mount m, Hero r)
    {
        var t = m.Tuning; var wish = new Vector3(r.Input.Move.X, 0, r.Input.Move.Y); float push = MathF.Min(1, wish.Length());
        float top = m.InWater ? m.Kind.SwimSpeed : m.Kind.RunSpeed * ((r.Input.Held & Buttons.Walk) != 0 ? 0.4f : 1);
        var flat = Angles.Flat(m.Velocity);
        bool leaving = false, was = m.Charging, steered = false; float vy = m.Velocity.Y;

        if (m.ChargeWindup > 0)
        {
            m.ChargeWindup -= Dt; Turn(m, push > 0.2f ? Angles.Of(wish) : m.Yaw, 6, 60); flat = Angles.Approach(flat, m.Forward * 5, 45 * Dt);
            if (m.ChargeWindup <= 0) { m.ChargeLeft = t.ChargeSeconds; m.ChargeHits.Clear(); m.FireTimer = 0; ctx.Events.Add(new ChargeBegan(ctx.Tick, m.Id, true)); }
        }
        else if (m.Charging)
        {
            m.ChargeLeft -= Dt; Turn(m, push > 0.2f ? Angles.Of(wish) : m.Yaw, t.ChargeTurn, 20);
            flat = m.Forward * t.ChargeSpeed;
        }
        else if (r.RushLeft > 0) flat = r.Rush;                                // a class skill is carrying them both
        else { steered = true; flat = Steered(ctx, m, flat, wish, push, top); }

        if (m.Grounded && (r.Buffered & Buttons.Jump) != 0) { vy = t.JumpSpeed; r.Buffered = 0; r.BufferLeft = 0; leaving = true; ctx.Events.Add(new Jumped(ctx.Tick, m.Id)); }
        var before = m.Feet;
        HeroSystem.MoveBody(ctx, m, flat, vy, t.Gravity, 1.15f, leaving, StepUp); HeroSystem.PushOut(ctx, m);
        // Running into something costs the speed; turning does not.
        float real = Vector3.Dot(Angles.Flat(m.Velocity), m.Forward);
        m.Speed = steered ? MathF.Min(m.Speed, MathF.Max(0, real) + 4) : MathF.Max(0, real);
        if (was)
        {
            Trample(ctx, m, r, before); LayFire(ctx, m, r);
            float went = Angles.Flat(m.Feet - before).Length() / Dt;
            bool wall = went < t.ChargeSpeed * 0.35f;
            if (wall) { m.ChargeLeft = 0; m.Velocity = new(-m.Forward.X * 3, m.Velocity.Y, -m.Forward.Z * 3); }
            if (m.ChargeLeft <= 0) { m.ChargeLeft = 0; ctx.Events.Add(new ChargeEnded(ctx.Tick, m.Id, wall)); }
        }
        r.Feet = m.Feet; if (!r.Action.Running) r.Yaw = m.Yaw; r.Velocity = m.Velocity; r.LastSafe = m.Grounded && !m.InWater && ctx.Tick % 30 == 0 ? m.Feet : r.LastSafe;
    }

    /// <summary>The animal runs where it faces, and the stick turns its head: tight turns when slow, wide ones at a gallop, a skid to reverse.</summary>
    static Vector3 Steered(SimContext ctx, Mount m, Vector3 flat, Vector3 wish, float push, float top)
    {
        var t = m.Tuning; float speed = m.Speed, share = Math.Clamp(speed / m.Kind.RunSpeed, 0, 1);
        if (push < 0.12f)
        {
            m.Skidding = false; Turn(m, m.Yaw, 0, 40); speed = Angles.Approach(speed, 0, t.Coast * Dt);
        }
        else
        {
            float want = Angles.Of(wish), off = MathF.Abs(Angles.Wrap(want - m.Yaw));
            if (!m.Skidding && off > 2.0f && speed > 6.5f && m.Grounded) { m.Skidding = true; ctx.Events.Add(new Skidded(ctx.Tick, m.Id)); }
            if (m.Skidding)
            {
                speed = Angles.Approach(speed, 0, t.Brake * Dt); Turn(m, want, speed < 6 ? t.TurnSnap : t.TurnFast, 90);
                if (off < 0.7f || speed < 0.5f && off < 1.4f) m.Skidding = false;
            }
            else
            {
                Turn(m, want, t.TurnSlow + (t.TurnFast - t.TurnSlow) * share, 45);
                float hold = off > 0.9f ? 0.72f : 1;       // ease off through a hard turn
                float target = top * push * hold;
                float pull = t.Acceleration * (1.25f - 0.6f * share);
                speed = Angles.Approach(speed, target, (speed > target ? t.Coast : pull) * (m.Grounded ? 1 : 0.4f) * Dt);
            }
        }
        m.Speed = speed; var aim = m.Forward * speed;
        return flat + (aim - flat) * (1 - MathF.Exp(-t.Grip * (m.Grounded ? 1 : 0.35f) * Dt * 2));
    }

    static void Turn(Mount m, float want, float most, float snap)
    {
        float off = Angles.Wrap(want - m.Yaw), rate = Math.Clamp(off * 9, -most, most);
        m.YawRate = Angles.Approach(m.YawRate, rate, snap * Dt); m.Yaw = Angles.Wrap(m.Yaw + m.YawRate * Dt);
    }

    public static void TryCharge(SimContext ctx, Mount m, Hero r)
    {
        if (m.Charging || m.ChargeWindup > 0 || m.InWater) return;
        if (m.Meter < m.Tuning.ChargeCost) { ctx.Events.Add(new Refused(ctx.Tick, r.Id, "out of breath")); return; }
        m.Meter -= m.Tuning.ChargeCost; m.ChargeWindup = m.Tuning.ChargeWindup; m.Skidding = false;
        ctx.Events.Add(new ChargeBegan(ctx.Tick, m.Id, false));
        if (m.Meter < m.Tuning.ChargeCost && !m.WarnedLow) { m.WarnedLow = true; ctx.Events.Add(new MountMeterLow(ctx.Tick, m.Id, 0)); }
    }

    void Trample(SimContext ctx, Mount m, Hero r, Vector3 before)
    {
        float power = r.HitPower(DamageSource.SaddleSkill) * _charge.Power;
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Enemy { Alive: true } e || m.ChargeHits.Contains(e.Id)) continue;
            var ahead = m.Feet + m.Forward * 0.9f; var to = Angles.Flat(e.Feet - ahead);
            if (to.Length() > _charge.Range + e.HalfWidth || MathF.Abs(e.Feet.Y - m.Feet.Y) > 2.2f) continue;
            m.ChargeHits.Add(e.Id);
            var side = to - m.Forward * Vector3.Dot(to, m.Forward);
            var push = Angles.FlatUnit(m.Forward + Angles.FlatUnit(side, m.Forward) * 0.6f, m.Forward);   // scatter to both sides
            combat.Resolve(ctx, new(r.Id, e.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.SaddleSkill, push, _charge.Knock, _charge.Launch, _charge.Stagger));
        }
    }

    static void LayFire(SimContext ctx, Mount m, Hero r)
    {
        m.FireTimer -= Dt; if (m.FireTimer > 0 || !m.Grounded) return;
        m.FireTimer = 0.05f; var at = m.Feet - m.Forward * 0.9f;
        ctx.Hazards.Add(new() { At = at, From = r.Id, Power = r.HitPower(DamageSource.Mount) * 0.12f });
        ctx.Events.Add(new FireLaid(ctx.Tick, at));
    }

    void Burn(SimContext ctx, int index)
    {
        var f = ctx.Hazards[index]; f.Life -= Dt;
        if (f.Life <= 0) { ctx.Hazards.RemoveAt(index); return; }
        for (int i = 0; i < ctx.Actors.Count; i++)
            if (ctx.Actors[i] is Enemy { Alive: true, Grounded: true, BurnTick: <= 0 } e && Vector3.DistanceSquared(e.Feet, f.At) < (f.Radius + e.HalfWidth) * (f.Radius + e.HalfWidth))
            { e.BurnTick = 0.5f; combat.Resolve(ctx, new(f.From, e.Id, ctx.NewHit(), ctx.Tick, f.Power, DamageSource.Mount, default)); }
    }

    // ---- without a rider ----

    void Loose(SimContext ctx, Mount m)
    {
        if (m.Owner is not { } o) { HeroSystem.MoveBody(ctx, m, Vector3.Zero, m.Velocity.Y, m.Tuning.Gravity, 1, false, StepUp); return; }
        var flat = Angles.Flat(m.Velocity); float speed; Vector3 goal; float arrive = 0.5f;
        var foe = m.State == MountState.Following && o.Alive ? Foe(ctx, m, o) : null;

        if (m.Action.Running) { RunBite(ctx, m); if (m.Action.Phase == ActionPhase.Windup) flat = m.Forward * 5; else flat = Angles.Approach(flat, Vector3.Zero, 40 * Dt); Move(ctx, m, flat); return; }
        if (m.RunOn > 0)
        {   // carry on past the fight the rider leapt into, then come round
            m.RunOn -= Dt; flat = m.Forward * MathF.Max(7, flat.Length() - 10 * Dt); Move(ctx, m, flat); return;
        }
        if (m.State == MountState.Retreated) { Rest(ctx, m, o, flat); return; }
        if (m.State == MountState.Waiting) { Wait(ctx, m, o, flat); return; }
        if (m.State == MountState.Returning && o.WantsMount <= 0) m.State = MountState.Following;
        if (m.State == MountState.Returning)
        {
            var lead = Angles.Flat(o.Velocity); float gap = Angles.Flat(o.Feet - m.Feet).Length();
            goal = o.Feet + lead * Math.Clamp(gap / m.Tuning.CallSpeed, 0, 1.2f); speed = MathF.Max(7, MathF.Min(m.Tuning.CallSpeed, 6 + gap * 2.2f)); arrive = 0;
            if (gap < SeatReach && MathF.Abs(o.Feet.Y - m.Feet.Y) < 2.4f && o.Alive && o.StaggerLeft <= 0 && !o.Leaping && o.DodgeLeft <= 0 && (!o.Action.Running || o.Action.Phase == ActionPhase.Recovery)) { Climb(ctx, m, o); return; }
        }
        else if (foe is not null)
        {
            goal = foe.Feet; speed = 9; arrive = _bite.Range * 0.7f + foe.HalfWidth;
            if (Angles.Flat(goal - m.Feet).Length() < arrive + 0.6f && m.BiteWait <= 0)
            {
                m.Yaw = Angles.Of(foe.Feet - m.Feet); m.Action = new() { Def = _bite, StartTick = ctx.Tick }; m.BiteWait = _bite.Cooldown + _bite.Windup + _bite.Recovery;
                ctx.Events.Add(new ActionStarted(ctx.Tick, m.Id, _bite.Id, _bite.Windup)); return;
            }
        }
        else (goal, speed, arrive) = Heel(m, o);

        var to = Angles.Flat(goal - m.Feet); float far = to.Length();
        if (far > arrive)
        {
            float want = Angles.Of(to), off = MathF.Abs(Angles.Wrap(want - m.Yaw));
            Turn(m, want, m.State == MountState.Returning ? 9 : 7, 70);
            float target = off > 1.2f ? MathF.Min(speed, 4) : speed;
            m.Speed = Angles.Approach(MathF.Max(0, Vector3.Dot(flat, m.Forward)), target, 34 * Dt); flat = m.Forward * m.Speed;
        }
        else { m.Speed = 0; Turn(m, m.Yaw, 0, 40); flat = Angles.Approach(flat, Vector3.Zero, 30 * Dt); }
        Move(ctx, m, flat, far > arrive + 2);
        if (m.StuckFor > 1.2f || far > 60) { BringClose(ctx, m, o, 14); }
    }

    /// <summary>Where to keep company: beside the hero, never between them and their player's view. Standing still, it only stirs to get out of the way.</summary>
    static (Vector3 Goal, float Speed, float Arrive) Heel(Mount m, Hero o)
    {
        var ahead = Angles.Forward(o.AimYaw); var right = new Vector3(-ahead.Z, 0, ahead.X); var from = Angles.Flat(m.Feet - o.Feet);
        float gap = from.Length(), across = Vector3.Dot(from, right), front = Vector3.Dot(from, ahead), pace = Angles.Flat(o.Velocity).Length(); bool inView = front is < 0.5f and > -8 && MathF.Abs(across) < 2;
        if (pace < 0.5f && !inView) return (o.Feet, gap > 9 ? 12 : gap > 5 ? 6.5f : 3, m.Speed > 0.5f ? 3 : 4.5f);
        var goal = o.Feet + right * (across < 0 ? -3 : 3) + ahead * (front < -3 ? 0 : 1); float far = Angles.Flat(goal - m.Feet).Length();
        return (goal, far > 7 ? 12 : far > 1.5f ? MathF.Max(5, pace + 2) : MathF.Max(2, pace), 0.6f);
    }

    static void Move(SimContext ctx, Mount m, Vector3 flat, bool trying = false)
    {
        var before = m.Feet; float vy = m.Velocity.Y; bool leaving = false;
        if (trying && m.StuckFor is > 0.12f and < 0.15f && m.Grounded) { vy = m.Tuning.JumpSpeed; leaving = true; }
        HeroSystem.MoveBody(ctx, m, flat, vy, m.Tuning.Gravity, 1.15f, leaving, StepUp);
        float went = Angles.Flat(m.Feet - before).Length();
        m.StuckFor = trying && went < flat.Length() * Dt * 0.3f ? m.StuckFor + Dt : 0;
    }

    void RunBite(SimContext ctx, Mount m)
    {
        var d = m.Action.Def!; m.Action.Time += Dt;
        if (m.Action.Phase == ActionPhase.None) { m.Action = default; return; }
        if (m.Action.Phase != ActionPhase.Active || m.Action.Struck > 0) return;
        m.Action.Struck = 1; float power = (float)Formulas.WeaponPower(m.Level) * d.Power;
        for (int i = 0; i < ctx.Actors.Count; i++)
            if (ctx.Actors[i] is Enemy { Alive: true } e && CombatResolver.InArc(m.Feet, m.Yaw, m.Height, e, d.Range, d.ArcDegrees))
                combat.Resolve(ctx, new(m.Owner!.Id, e.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.Mount, m.Forward, d.Knock, 0, d.Stagger));
    }

    static Enemy? Foe(SimContext ctx, Mount m, Hero o)
    {
        Enemy? best = null; float near = 12;
        foreach (var a in ctx.Actors)
            if (a is Enemy { Alive: true, Mood: EnemyMood.Fight } e && Vector3.Distance(e.Feet, o.Feet) < 11) { float d = Vector3.Distance(e.Feet, m.Feet); if (d < near) { near = d; best = e; } }
        return best;
    }

    public static void Climb(SimContext ctx, Mount m, Hero h)
    {
        bool run = MathF.Max(Angles.Flat(h.Velocity).Length(), m.Speed) > 5;
        float speed = MathF.Max(Angles.Flat(h.Velocity).Length(), MathF.Min(m.Speed, 11));
        var way = new Vector3(h.Input.Move.X, 0, h.Input.Move.Y);
        if (way.LengthSquared() > 0.1f) m.Yaw = Angles.Of(way); else speed = 0;
        m.Velocity = m.Forward * speed + new Vector3(0, m.Velocity.Y, 0); m.Speed = speed; m.YawRate = 0; m.StuckFor = 0;
        m.State = MountState.Ridden; m.Rider = h; m.RetreatLeft = 0; m.Action = default; h.Riding = m; h.WantsMount = 0; h.Action = default; h.Feet = m.Feet; h.Buffered = 0;
        ctx.Events.Add(new MountedUp(ctx.Tick, h.Id, m.Id, run));
    }

    // ---- care ----

    static void Mend(Mount m)
    {
        int most = MountRules.Health(m.Level); if (m.MaxHealth != most) { m.Health = Math.Clamp((int)((long)m.Health * most / Math.Max(1, m.MaxHealth)), 1, most); m.MaxHealth = most; }
        m.SinceHurt = MathF.Min(99, m.SinceHurt + Dt); if (m.SinceHurt > 6 && m.Health < most && (int)(m.SinceHurt * 2) != (int)((m.SinceHurt - Dt) * 2)) m.Health = Math.Min(most, m.Health + Math.Max(1, most / 30));
    }

    /// <summary>A blow to a mount without its rider. It can be driven off, but never killed.</summary>
    internal static HitResult Hurt(SimContext ctx, Mount m, in HitRequest r)
    {
        var none = new HitResult(r.Attacker, r.Target, r.HitId, 0, false, false, false); if (m.Owner is null || m.State == MountState.Retreated) return none;
        int dealt = Math.Min(m.Health - 1, Math.Max(1, (int)Math.Round(Formulas.Mitigate(r.Power, m.Armour) * DifficultyDef.Of(ctx.Content, m.Owner).Taken))); m.Health -= dealt; m.SinceHurt = 0;
        var result = none with { Damage = dealt }; ctx.Events.Add(new DamageDealt(ctx.Tick, result, r.Source, m.Centre)); if (m.Health > 1) return result;
        m.State = MountState.Retreated; m.RetreatLeft = MountRules.RetreatSeconds; m.Action = default; m.RunOn = 0; m.Owner.WantsMount = 0; ctx.Events.Add(new MountRetreated(ctx.Tick, m.Id, m.RetreatLeft)); return result;
    }

    /// <summary>Runs clear of the fight, lies down, and comes back well.</summary>
    static void Rest(SimContext ctx, Mount m, Hero o, Vector3 flat)
    {
        m.RetreatLeft -= Dt; var from = Angles.Flat(m.Feet - o.Feet);
        if (m.RetreatLeft <= 0) { m.RetreatLeft = 0; m.Health = m.MaxHealth; m.State = MountState.Following; ctx.Events.Add(new MountRecovered(ctx.Tick, m.Id)); return; }
        if (from.Length() < 20 && m.RetreatLeft > MountRules.RetreatSeconds - 5) { Turn(m, Angles.Of(Angles.FlatUnit(from, -o.Forward)), 7, 70); m.Speed = Angles.Approach(m.Speed, 11, 30 * Dt); flat = m.Forward * m.Speed; }
        else { m.Speed = 0; Turn(m, m.Yaw, 0, 40); flat = Angles.Approach(flat, Vector3.Zero, 24 * Dt); }
        Move(ctx, m, flat); m.StuckFor = 0;
    }

    /// <summary>Sits where it is until its hero is somewhere it can go.</summary>
    static void Wait(SimContext ctx, Mount m, Hero o, Vector3 flat)
    {
        m.Speed = 0; Turn(m, m.Yaw, 0, 40); Move(ctx, m, Angles.Approach(flat, Vector3.Zero, 30 * Dt));
        if (ctx.Tick % 30 != 0 || !o.Alive || o.InWater) return;
        float gap = Angles.Flat(o.Feet - m.Feet).Length(); if (gap < 8 && MathF.Abs(o.Feet.Y - m.Feet.Y) < 1.5f) { m.State = MountState.Following; m.StuckFor = 0; return; }
        BringClose(ctx, m, o, 14);
    }

    /// <summary>Moves a mount that is lost or blocked to open ground behind its hero, out of view. Where there is none, it sits down to wait and this returns false.</summary>
    public static bool BringClose(SimContext ctx, Mount m, Hero h, float distance)
    {
        if (ctx.World is not World.VoxelWorld w) return false;
        for (int i = 0; i < 12; i++)
        {
            float turn = MathF.PI + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 0.45f; float reach = distance * (1 - i / 12 * 0.5f);
            var at = h.Feet + Angles.Forward(h.AimYaw + turn) * reach; at.Y = w.GroundAt(at.X, at.Z) + 0.01f;
            for (int up = 0; up < 3 && w.Overlaps(at, m.HalfWidth, m.Height); up++) at.Y += 0.5f;
            if (at.Y < w.WaterLevel || MathF.Abs(at.Y - h.Feet.Y) > MathF.Max(4, reach * 0.7f) || w.Overlaps(at, m.HalfWidth, m.Height)) continue;    // not on the roof above, or down a cliff
            m.Place(at, Angles.Of(h.Feet - at)); m.StuckFor = 0; m.Speed = 0; m.Grounded = true; if (m.State == MountState.Waiting) m.State = MountState.Following; return true;
        }
        if (m.Feet.Y < -20 || !float.IsFinite(m.Feet.Length())) m.Place(h.LastSafe, h.Yaw);
        m.StuckFor = 0; m.Speed = 0; if (m.State is MountState.Retreated or MountState.Waiting) return false;
        m.State = MountState.Waiting; ctx.Events.Add(new MountWaits(ctx.Tick, m.Id)); return false;
    }
}
