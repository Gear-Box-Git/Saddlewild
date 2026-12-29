using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Combat;

/// <summary>The only place health goes down. A distant player's own hits are judged against what they saw, and hits on them may be held: see SimContext.Lag.</summary>
public sealed class CombatResolver : ICombatResolver
{
    public const float PerfectBrace = 0.2f, ToppledBonus = 1.3f, ToppleSeconds = 3.2f, BracePoise = 3;

    public HitResult Resolve(SimContext ctx, in HitRequest asked)
    {
        var r = asked;
        var target = ctx.Find(r.Target); var attacker = ctx.Find(r.Attacker);
        if (target is null || !target.Alive || target.SafeLeft > 0 || target is Enemy { Buried: true }) return new(r.Attacker, r.Target, r.HitId, 0, false, false, false);
        if (target is Mount beast && (beast.Rider ?? beast.Passenger) is { } rider) return Resolve(ctx, r with { Target = rider.Id });
        if (target is Hero safe && attacker is not Hero && Mounts.PondbackKit.Behind(ctx, safe, r.Direction) is { } shell) return Stopped(ctx, r, shell, safe, attacker as Enemy);
        if (attacker is Enemy foeOf && (target as Hero ?? (target as Mount)?.Owner) is { PartyHigh: > 0 } mixed)
            r = r with { Power = (float)(r.Power * Formulas.PlayerHealth(mixed.Level) / Formulas.PlayerHealth(mixed.LevelAgainst(foeOf.Level))) };
        if (target is Mount pet) return MountSystem.Hurt(ctx, pet, r);
        if (ctx.Lag?.Hold(ctx, asked) == true) return new(r.Attacker, r.Target, r.HitId, 0, false, false, false);

        double damage = Formulas.Mitigate(r.Power, target.Armour);
        if (attacker is Hero h) damage *= h.DamageBonus * DifficultyDef.Of(ctx.Content, h).Dealt;
        if (target is Hero whom) damage *= DifficultyDef.Of(ctx.Content, whom).Taken;
        if (target is Enemy { Boss: true, StaggerLeft: > 0 }) damage *= ToppledBonus;
        if (target is Enemy struck && (attacker as Hero ?? (attacker as Mount)?.Owner) is { PartyHigh: > 0 } by) damage *= Formulas.WeaponPower(by.LevelAgainst(struck.Level)) / Formulas.WeaponPower(by.Level);
        bool blocked = false; float knock = r.Knock, launch = r.Launch, stagger = r.Stagger;
        if (target is Hero hero && hero.Bracing && Vector3.Dot(hero.Riding?.Forward ?? hero.Forward, -Angles.FlatUnit(r.Direction, -hero.Forward)) > 0.05f)
        {
            blocked = true; damage = 0; knock *= 0.25f; launch = 0; stagger = 0;
            bool perfect = hero.Action.Time - hero.Action.Def!.Windup <= PerfectBrace * (1 + (hero.Skills?.Gain("skill.brace").Time ?? 0));
            if (perfect && attacker is Enemy { Boss: true } big) { hero.Cooldowns[0] = 0; Shake(ctx, big, BracePoise); }
            else if (perfect && attacker is Enemy e && Vector3.Distance(e.Feet, hero.Feet) < 5) { Interrupt(e, 1.6f); e.Velocity += Angles.FlatUnit(e.Feet - hero.Feet, hero.Forward) * 5; hero.Cooldowns[0] = 0; }
            if (hero.Skills?.Gain("path.bulwark").Power is > 0 and var answer && attacker is Enemy { Alive: true } near && Vector3.Distance(near.Feet, hero.Feet) < 5 + near.HalfWidth)
                Resolve(ctx, new(hero.Id, near.Id, ctx.NewHit(), ctx.Tick, hero.HitPower(DamageSource.ClassSkill) * answer, DamageSource.ClassSkill, Angles.FlatUnit(near.Feet - hero.Feet, hero.Forward), 2, 0, 0.5f));
        }
        if (target is Enemy { Guarding: true, Kind.Guard: { } guard } wall && Covers(guard, wall, r, attacker))
        {
            blocked = true; damage *= guard.Leak; wall.GuardLeft -= MathF.Max(0.12f, stagger) * (r.Source is DamageSource.SaddleSkill or DamageSource.LeapOff ? 3 : 1); knock *= 0.25f; launch = stagger = 0;
            if (wall.GuardLeft <= 0 && !ctx.Guessing) { wall.Guarding = false; wall.GuardDown = guard.Down; Interrupt(wall, wall.Boss ? 2.4f : 1.8f); ctx.Events.Add(new GuardBroken(ctx.Tick, wall.Id)); }
        }
        int dealt = blocked && target is Hero ? 0 : Math.Max(1, (int)Math.Round(damage));
        target.Health = Math.Max(0, target.Health - dealt);
        bool killed = target.Health == 0;
        if (target is Hero hurt) { hurt.SinceHurt = 0; if (hurt.Riding is not null) knock = launch = stagger = 0; if (hurt.Leaping) stagger = 0; stagger = MathF.Min(stagger, 0.35f); }
        if (target is Enemy foe)
        {
            if (foe.Boss) { knock = launch = 0; if (!killed) { Shake(ctx, foe, stagger); stagger = 0; } }
            bool elite = foe.Kind.Rank != Content.EnemyRank.Normal;
            if (elite && !killed) { knock *= 0.25f; launch = 0; stagger = stagger >= 0.9f ? stagger * 0.5f : 0; }
            // A creature that has committed to an attack finishes it unless the hit is a heavy one.
            if (stagger >= (foe.Attack is not null ? 0.5f : 0.01f) || killed) Interrupt(foe, stagger); else stagger = 0;
            if (!killed) Wear(ctx, foe, dealt, r, attacker);
            if (killed && !foe.Boss) { launch = MathF.Max(launch, 5); knock = MathF.Max(knock, 6); }
            foe.Tumbling |= launch >= 6 || killed && !foe.Boss;
        }
        else if (stagger > 0) { target.StaggerLeft = MathF.Max(target.StaggerLeft, stagger); target.Action = default; }
        if (knock > 0 || launch > 0)
        {
            var push = Angles.FlatUnit(r.Direction, target.Forward * -1) * knock;
            target.Velocity = new(push.X, launch > 0 ? launch : target.Velocity.Y, push.Z);
            if (launch > 0) target.Grounded = false;
        }
        var result = new HitResult(r.Attacker, r.Target, r.HitId, dealt, blocked, killed, stagger > 0);
        ctx.Events.Add(new DamageDealt(ctx.Tick, result, r.Source, target.Centre));
        if (killed) ctx.Events.Add(new ActorDefeated(ctx.Tick, r.Target, r.Attacker));
        return result;
    }

    /// <summary>A blow that ends at a Shell Wall. It costs nothing but the turtle's breath, and one raised just in time throws the attacker.</summary>
    static HitResult Stopped(SimContext ctx, in HitRequest r, Mount shell, Hero hero, Enemy? from)
    {
        bool perfect = shell.ShellFor <= Mounts.PondbackKit.Perfect;
        if (from is { Alive: true } && r.Ground is null && Vector3.Distance(from.Feet, shell.Feet) < 5 + from.HalfWidth)
        {
            if (from.Boss) { shell.Meter = MathF.Max(0, shell.Meter - 0.25f); }
            else { from.Velocity += Angles.FlatUnit(from.Feet - shell.Feet, shell.Forward) * (perfect ? 6 : 3); if (perfect) Interrupt(from, 1.6f); }
        }
        var result = new HitResult(r.Attacker, hero.Id, r.HitId, 0, true, false, false); ctx.Events.Add(new DamageDealt(ctx.Tick, result, r.Source, hero.Centre));
        ctx.Events.Add(new Mounts.ShellStruck(ctx.Tick, shell.Id, shell.Centre + shell.Forward * 1.6f, perfect)); return result;
    }

    /// <summary>The way a hit came from, as an angle off the way the creature faces.</summary>
    static float Whence(Enemy e, in HitRequest r, Actor? attacker) => Angles.Wrap(Angles.Of(attacker is not null && Angles.Flat(attacker.Feet - e.Feet).LengthSquared() > 0.04f ? attacker.Feet - e.Feet : -r.Direction) - e.Yaw);
    static bool Covers(Content.GuardDef g, Enemy e, in HitRequest r, Actor? attacker) => g.Arc >= 359 || MathF.Abs(Whence(e, r, attacker)) <= g.Arc * MathF.PI / 360;

    static void Wear(SimContext ctx, Enemy e, int dealt, in HitRequest r, Actor? attacker)
    {
        if (ctx.Guessing || e.Kind.Parts is not { Count: > 0 } parts) return;
        float from = Whence(e, r, attacker), near = float.MaxValue; int at = -1;
        for (int i = 0; i < parts.Count; i++) if ((e.Broken & 1 << i) == 0 && MathF.Abs(Angles.Wrap(from - parts[i].Side * MathF.PI / 180)) is var off && off < near) { near = off; at = i; }
        if (at < 0) return;
        e.Wear ??= new int[parts.Count]; if ((e.Wear[at] += dealt) >= e.MaxHealth * parts[at].Share) Break(ctx, e, at);
    }
    /// <summary>A part comes off: the creature reels, and has lost every attack that needed it.</summary>
    public static void Break(SimContext ctx, Enemy e, int part, bool reel = true)
    {
        if ((e.Broken & 1 << part) != 0) return;
        e.Broken |= (byte)(1 << part); ctx.Events.Add(new PartBroken(ctx.Tick, e.Id, part)); if (reel && e.Kind.Parts![part].Stun > 0) Topple(ctx, e, e.Kind.Parts[part].Stun);
    }

    /// <summary>Hard blows add up until a boss loses its footing.</summary>
    static void Shake(SimContext ctx, Enemy boss, float by)
    {
        if (boss.StaggerLeft > 0 || boss.Kind.Poise <= 0) return;
        boss.Poise += by; if (boss.Poise >= boss.Kind.Poise) Topple(ctx, boss, ToppleSeconds);
    }
    public static void Topple(SimContext ctx, Enemy boss, float seconds) { boss.Poise = 0; Interrupt(boss, seconds); ctx.Events.Add(new Toppled(ctx.Tick, boss.Id, seconds)); }

    static void Interrupt(Enemy e, float stagger) { e.Attack = null; e.AttackTime = 0; e.StaggerLeft = MathF.Max(e.StaggerLeft, stagger); e.AttackWait = MathF.Max(e.AttackWait, 0.4f); }

    /// <summary>How far from its middle a creature's attack reaches. A lunge only hits what it touches.</summary>
    public static float ReachOf(Enemy e, Content.AttackDef a) => a.Lunge <= 0 && a.Style != Content.AttackStyle.Rush ? a.Range : e.HalfWidth < 0.6f ? 0.85f : e.HalfWidth + 1 + e.Kind.HalfLength * 0.6f;

    /// <summary>True if any part of the target is inside a flat arc in front of the attacker.</summary>
    public static bool InArc(in Vector3 from, float yaw, float height, Actor target, float range, float arcDegrees)
    {
        var to = Angles.Flat(target.Feet - from); float gap = to.Length();
        if (gap - target.HalfWidth > range) return false;
        if (target.Feet.Y > from.Y + height + 1.0f || target.Feet.Y + target.Height < from.Y - 1.0f) return false;
        if (arcDegrees >= 359 || gap < target.HalfWidth + 0.3f) return true;
        float slack = MathF.Asin(MathF.Min(1, target.HalfWidth / gap));
        return MathF.Abs(Angles.Wrap(Angles.Of(to) - yaw)) <= arcDegrees * MathF.PI / 360 + slack;
    }
}
