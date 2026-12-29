using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

/// <summary>Bringing a fraught beast back to itself instead of beating it. Tire it out or daze it, then stand close and hum the note its bell used to ring.
/// It listens for as long as the hero keeps still; its friends do not. Host only: it runs after the creatures and before anything that hands out rewards.</summary>
public sealed class CalmSystem : ISimSystem
{
    const float Dt = SimConst.Dt;
    /// <summary>How near to stand, the share of health at which a beast is tired enough to listen, and how much each one calmed settles the rest of its pack.</summary>
    public const float Reach = 5, Tired = 0.5f, Spreads = 0.35f, SpreadsTo = 12;
    /// <summary>Calming is worth more than beating, because the hero stands still for it.</summary>
    public const float Worth = 1.25f;
    const float Fades = 0.12f, Grace = 0.25f, StaysFor = 25, LeavesUnseen = 30;

    /// <summary>Whether it would listen now.</summary>
    public static bool Listens(Enemy e) => e is { Alive: true, Kind.Calmable: true, Buried: false } && e.Mood is EnemyMood.Alert or EnemyMood.Fight && (e.Health <= e.MaxHealth * Tired || e.StaggerLeft > 0.35f || e.Calm > 0);

    /// <summary>The beast this hero could hum to from here, the nearest first.</summary>
    public static Enemy? Near(SimContext ctx, Hero h)
    {
        Enemy? best = null; float near = Reach; if (!h.Alive) return null;
        foreach (var a in ctx.Actors) if (a is Enemy { Soother: null } e && Listens(e) && Vector3.Distance(e.Feet, h.Feet) - e.HalfWidth is var d && d < near) { near = d; best = e; }
        return best;
    }

    public void Step(SimContext ctx)
    {
        foreach (var a in ctx.Actors)
            if (a is Hero { Interact: true } h && !Humming(ctx, h) && Near(ctx, h) is { } beast)
            {
                h.Interact = false; if (h.Riding is not null) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "step off to calm it")); continue; }
                beast.Soother = h; beast.HummedFor = 0; beast.StaggerLeft = MathF.Min(beast.StaggerLeft, 0.2f); ctx.Events.Add(new CalmingBegan(ctx.Tick, h.Id, beast.Id));
            }
        for (int i = 0; i < ctx.Actors.Count; i++) if (ctx.Actors[i] is Enemy { Alive: true, Kind.Calmable: true } e) { Listen(ctx, e); e.Hummed = e.Soother is not null; }
    }
    static bool Humming(SimContext ctx, Hero h) { foreach (var a in ctx.Actors) if (a is Enemy e && e.Soother == h) return true; return false; }

    static void Listen(SimContext ctx, Enemy e)
    {
        if (e.Soother is not { } h) { e.Calm = MathF.Max(0, e.Calm - Fades * Dt); return; }
        e.HummedFor += Dt;
        string? broke = ctx.Find(h.Id) != h || !h.Alive || h.SinceHurt < Dt * 1.5f ? "you were hurt" : Vector3.Distance(h.Feet, e.Feet) > Reach + e.HalfWidth + 2 ? "too far away" : e.HummedFor > Grace && Moved(h) ? "you moved" : e.StaggerLeft > 0.35f ? "it was struck" : null;
        if (broke is not null) { e.Soother = null; e.AttackWait = MathF.Max(e.AttackWait, 0.6f); ctx.Events.Add(new CalmingBroke(ctx.Tick, h.Id, e.Id, broke)); return; }
        h.Yaw = Angles.Towards(h.Yaw, Angles.Of(e.Feet - h.Feet), 6 * Dt);
        e.Calm += Dt / (e.Kind.CalmSeconds * (0.6f + 0.8f * e.Health / e.MaxHealth));         // the more tired it is, the sooner it settles
        if (e.Calm >= 1) Settle(ctx, e, h);
    }
    static bool Moved(Hero h) => h.Input.Move.LengthSquared() > 0.04f || h.Action.Running || h.DodgeLeft > 0 || !h.Grounded || h.Riding is not null;

    static void Settle(SimContext ctx, Enemy e, Hero by)
    {
        e.Mood = EnemyMood.Calm; e.Soother = null; e.Target = null; e.Attack = e.Next = null; e.StaggerLeft = 0; e.Calm = 1; e.Health = e.MaxHealth; e.Wait = 1.5f; e.WanderTo = e.Feet; e.GoneFor = 0; e.Roused = 0;
        ctx.Events.Add(new BeastCalmed(ctx.Tick, e.Id, by.Id));
        foreach (var a in ctx.Actors) if (a is Enemy { Alive: true, Kind.Calmable: true } o && o.Pack == e.Pack && e.Pack != 0 && Vector3.Distance(o.Feet, e.Feet) < SpreadsTo) { o.Calm = MathF.Min(0.7f, o.Calm + Spreads); o.AttackWait = MathF.Max(o.AttackWait, 1.6f); }
    }

    /// <summary>True once a calmed beast has been about for a while and nobody is left to see it go.</summary>
    internal static bool Leaves(SimContext ctx, Enemy e)
    {
        if ((e.GoneFor += Dt) < StaysFor) return false;
        foreach (var a in ctx.Actors) if (a is Hero && Vector3.Distance(a.Feet, e.Feet) < LeavesUnseen) return false;
        return true;
    }

    /// <summary>The creature an event has just put out of the fight, whether beaten or calmed.</summary>
    public static Enemy? Settled(SimContext ctx, ISimEvent e) => e switch { ActorDefeated d => ctx.Find(d.Actor) as Enemy, BeastCalmed c => ctx.Find(c.Beast) as Enemy, _ => null };
}
