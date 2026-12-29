using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>What one kind of mount does that the others do not. MountSystem does the rest: running, turning, jumping, following, biting, resting.
/// One kit serves every mount of its kind, on the host and in a client's guesses, so it holds no state. State goes in fields on Mount, sent by ActorCodec.</summary>
public abstract class MountKit(IContentDb content, CombatResolver combat, MountKind kind)
{
    protected const float Dt = SimConst.Dt;
    protected CombatResolver Combat { get; } = combat;
    /// <summary>What it does to creatures while keeping its hero company: "attack.&lt;kind&gt;.bite", or the Emberjack's if it has none.</summary>
    public ActionDef Bite { get; } = content.All<ActionDef>().FirstOrDefault(a => a.Id.Value == $"attack.{kind.ToString().ToLowerInvariant()}.bite") ?? content.Get<ActionDef>(new("attack.emberjack.bite"));

    /// <summary>The rider pressed the saddle skill button. Say why not with Refused.</summary>
    public abstract void Skill(SimContext ctx, Mount m, Hero r);
    /// <summary>Return true on ticks where the kit moves the mount itself, such as climbing or flying. Ordinary running is then skipped, and so are Drive and Moved.
    /// The rider is carried along afterwards either way.</summary>
    public virtual bool Ride(SimContext ctx, Mount m, Hero r) => false;
    /// <summary>Return true to set the ground speed, such as in a rush. Gravity, jumping and walls still work as usual.</summary>
    public virtual bool Drive(SimContext ctx, Mount m, Hero r, Vector3 wish, float push, ref Vector3 flat) => false;
    /// <summary>After an ordinary ridden move.</summary>
    /// <param name="driven">Drive had set the speed.</param>
    public virtual void Moved(SimContext ctx, Mount m, Hero r, Vector3 before, bool driven) { }
    /// <summary>Without a rider. Return true on ticks where the kit moves the mount itself, whatever its State, such as flying to a hero who whistled. MountSystem.TakeUp seats them.</summary>
    public virtual bool Loose(SimContext ctx, Mount m, Hero owner) => false;
    /// <summary>How the meter comes back, called every tick, with a rider or without.</summary>
    /// <param name="faster">1 plus what the owner's gear and skills add.</param>
    public virtual void Refill(SimContext ctx, Mount m, float faster) => m.Meter = MathF.Min(1, m.Meter + Dt / m.Tuning.MeterRefill * faster);
    /// <summary>The rider has left or is changing mounts: end whatever was going on.</summary>
    public virtual void Stop(Mount m) { m.ChargeLeft = m.ChargeWindup = 0; m.Doing = MountDoing.None; }
    /// <summary>Is the skill ready? For the tile on the screen.</summary>
    public virtual bool Ready(Mount m) => m.Meter >= m.Tuning.ChargeCost;

    /// <summary>Takes from the meter, or tells the rider it is empty. Warns when too little is left for another go.</summary>
    protected static bool Pay(SimContext ctx, Mount m, Hero r, float cost)
    {
        if (m.Meter < cost) { ctx.Events.Add(new Refused(ctx.Tick, r.Id, "out of breath")); return false; }
        m.Meter -= cost; if (m.Meter < cost && !m.WarnedLow) { m.WarnedLow = true; ctx.Events.Add(new MountMeterLow(ctx.Tick, m.Id, 0)); }
        return true;
    }
    protected static void Turn(Mount m, float want, float most, float snap) => MountSystem.Turn(m, want, most, snap);
}

/// <summary>A kit whose skill is a short rush straight ahead that strikes what it runs into.</summary>
public abstract class RushKit(IContentDb content, CombatResolver combat, MountKind kind, string skill) : MountKit(content, combat, kind)
{
    protected ActionDef Rush { get; } = content.Get<ActionDef>(new(skill));

    public override void Skill(SimContext ctx, Mount m, Hero r)
    {
        if (m.Charging || m.ChargeWindup > 0 || m.InWater) return;
        if (m.Meter < m.Tuning.ChargeCost) { Pay(ctx, m, r, m.Tuning.ChargeCost); return; }
        m.ChargeWindup = m.Tuning.ChargeWindup; m.Skidding = false; ctx.Events.Add(new ChargeBegan(ctx.Tick, m.Id, false)); Pay(ctx, m, r, m.Tuning.ChargeCost);
    }

    public override bool Drive(SimContext ctx, Mount m, Hero r, Vector3 wish, float push, ref Vector3 flat)
    {
        var t = m.Tuning; float want = push > 0.2f ? Angles.Of(wish) : m.Yaw;
        if (m.ChargeWindup > 0)
        {
            m.ChargeWindup -= Dt; Turn(m, want, 6, 60); flat = Angles.Approach(flat, m.Forward * 5, 45 * Dt);
            if (m.ChargeWindup <= 0) { m.ChargeLeft = t.ChargeSeconds; m.ChargeHits.Clear(); m.FireTimer = 0; ctx.Events.Add(new ChargeBegan(ctx.Tick, m.Id, true)); }
            return true;
        }
        if (!m.Charging) return false;
        m.ChargeLeft -= Dt; Turn(m, want, t.ChargeTurn, 20); flat = m.Forward * t.ChargeSpeed; m.Rushed = true; return true;
    }

    public override void Moved(SimContext ctx, Mount m, Hero r, Vector3 before, bool driven)
    {
        if (!m.Rushed) return;
        m.Rushed = false; Trample(ctx, m, r); Trail(ctx, m, r);
        bool wall = Angles.Flat(m.Feet - before).Length() / Dt < m.Tuning.ChargeSpeed * 0.35f;
        if (wall) { m.ChargeLeft = 0; m.Velocity = new(-m.Forward.X * 3, m.Velocity.Y, -m.Forward.Z * 3); }
        if (m.ChargeLeft <= 0) { m.ChargeLeft = 0; ctx.Events.Add(new ChargeEnded(ctx.Tick, m.Id, wall)); }
    }

    /// <summary>Whatever it leaves behind on the way.</summary>
    protected virtual void Trail(SimContext ctx, Mount m, Hero r) { }

    void Trample(SimContext ctx, Mount m, Hero r)
    {
        float power = r.HitPower(DamageSource.SaddleSkill) * Rush.Power * (1 + m.Gear.Rush);
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Enemy { Alive: true } e || m.ChargeHits.Contains(e.Id)) continue;
            var ahead = m.Feet + m.Forward * 0.9f; var to = Angles.Flat(e.Feet - ahead);
            if (to.Length() > Rush.Range + e.HalfWidth || MathF.Abs(e.Feet.Y - m.Feet.Y) > 2.2f) continue;
            m.ChargeHits.Add(e.Id);
            var side = to - m.Forward * Vector3.Dot(to, m.Forward);
            var push = Angles.FlatUnit(m.Forward + Angles.FlatUnit(side, m.Forward) * 0.6f, m.Forward);   // scatter to both sides
            Combat.Resolve(ctx, new(r.Id, e.Id, ctx.NewHit(), ctx.Tick, power, DamageSource.SaddleSkill, push, Rush.Knock, Rush.Launch, Rush.Stagger));
        }
    }
}

/// <summary>Charge: scatters a pack and leaves burning ground.</summary>
public sealed class EmberjackKit(IContentDb content, CombatResolver combat) : RushKit(content, combat, MountKind.Emberjack, "skill.charge")
{
    protected override void Trail(SimContext ctx, Mount m, Hero r)
    {
        m.FireTimer -= Dt; if (m.FireTimer > 0 || !m.Grounded) return;
        m.FireTimer = 0.05f; var at = m.Feet - m.Forward * 0.9f;
        ctx.Hazards.Add(new() { At = at, From = r.Id, Power = r.HitPower(DamageSource.Mount) * 0.12f });
        ctx.Events.Add(new FireLaid(ctx.Tick, at));
    }
}

/// <summary>The kit for each kind. A new kind of mount adds its line here.</summary>
public sealed class MountKits(IContentDb content, CombatResolver combat)
{
    readonly EmberjackKit _emberjack = new(content, combat);
    readonly PondbackKit _pondback = new(content, combat); readonly HushwingKit _hushwing = new(content, combat); readonly CragramKit _cragram = new(content, combat);
    public MountKit Of(MountKind kind) => kind switch
    {
        MountKind.Pondback => _pondback,
        MountKind.Cragram => _cragram,
        MountKind.Hushwing => _hushwing,
        _ => _emberjack,
    };
    public MountKit Of(Mount m) => Of(m.Kind.Kind);
}
