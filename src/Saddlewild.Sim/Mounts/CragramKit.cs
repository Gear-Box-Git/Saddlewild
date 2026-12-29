using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>The climber. Its meter is grip, spent on cliffs and on Headbutt, and given back only by standing on something level.
/// Headbutt is one heavy blow: it ends on the first thing it meets and throws whatever stands there, where a Charge runs through.</summary>
public sealed class CragramKit(IContentDb content, CombatResolver combat) : RushKit(content, combat, MountKind.Cragram, "skill.headbutt")
{
    public override void Skill(SimContext ctx, Mount m, Hero r)
    {
        string? no = Cliffs.Climbs(m) ? "find a ledge first" : m.Meter < m.Tuning.ChargeCost && !m.Charging && m.ChargeWindup <= 0 ? "let it catch its breath" : null;
        if (no is not null) ctx.Events.Add(new Refused(ctx.Tick, r.Id, no)); else base.Skill(ctx, m, r);
    }
    public override bool Ready(Mount m) => !Cliffs.Climbs(m) && base.Ready(m);

    public override bool Ride(SimContext ctx, Mount m, Hero r)
    {
        if (r.RushLeft > 0) { Cliffs.Finish(ctx, m, "leap"); return false; }        // a class skill carries them both off the wall
        if (!Cliffs.Climbs(m) && (m.Charging || m.ChargeWindup > 0 || !Cliffs.TryStart(ctx, m, r))) return false;
        Cliffs.Step(ctx, m, r, 1 + (m.Owner?.Gear.Breath ?? 0)); return true;
    }

    public override void Refill(SimContext ctx, Mount m, float faster) { if (!Cliffs.Climbs(m) && (m.Grounded || m.InWater) && m.ChargeWindup <= 0) base.Refill(ctx, m, faster); }

    public override void Moved(SimContext ctx, Mount m, Hero r, Vector3 before, bool driven)
    {
        if (!m.Rushed) return;
        m.Rushed = false; bool met = Butt(ctx, m, r), wall = !met && Angles.Flat(m.Feet - before).Length() / Dt < m.Tuning.ChargeSpeed * 0.35f;
        if (met || wall) { m.ChargeLeft = 0; m.Speed = 0; m.Velocity = new(-m.Forward.X * 3, m.Velocity.Y, -m.Forward.Z * 3); }
        if (m.ChargeLeft <= 0) { m.ChargeLeft = 0; ctx.Events.Add(new ChargeEnded(ctx.Tick, m.Id, wall)); }
    }

    /// <summary>Everything right in front of the horns at the moment of the first touch, straight ahead and hard.</summary>
    bool Butt(SimContext ctx, Mount m, Hero r)
    {
        bool touched = false;
        foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && CombatResolver.InArc(m.Feet, m.Yaw, m.Height, e, Rush.Range * 0.7f, Rush.ArcDegrees)) { touched = true; break; }
        if (!touched) return false;
        float power = r.HitPower(DamageSource.SaddleSkill) * Rush.Power * (1 + m.Gear.Rush);
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Enemy { Alive: true } e || m.ChargeHits.Contains(e.Id) || !CombatResolver.InArc(m.Feet, m.Yaw, m.Height, e, Rush.Range, Rush.ArcDegrees)) continue;
            m.ChargeHits.Add(e.Id); Combat.Resolve(ctx, new(r.Id, e.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.SaddleSkill, m.Forward, Rush.Knock, Rush.Launch, Rush.Stagger));
        }
        return true;
    }

    /// <summary>However the rider came off, a ram alone does not hang on a cliff.</summary>
    public override bool Loose(SimContext ctx, Mount m, Hero owner) { if (Cliffs.Climbs(m)) base.Stop(m); return false; }

    /// <summary>A rider who leaps from a cliff is thrown clear of it, and the ram drops after them.</summary>
    public override void Stop(Mount m)
    {
        if (Cliffs.Climbs(m)) { m.Velocity = -m.Forward * 7 + new Vector3(0, 3, 0); m.Yaw = Angles.Wrap(m.Yaw + MathF.PI); m.Speed = 0; m.YawRate = 0; }
        base.Stop(m);
    }
}
