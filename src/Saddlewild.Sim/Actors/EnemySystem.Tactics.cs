using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

/// <summary>Which attack may be used when, and where a creature goes meanwhile. All of it is read from EnemyDef and AttackDef.</summary>
public sealed partial class EnemySystem
{
    /// <summary>Seconds a flanker looks for your back before it settles for your front.</summary>
    const float PatientFor = 3;

    /// <summary>How hard and how fast it is just now: its phase, its friends' encouragement and what it has lost all count.</summary>
    static float Might(Enemy e) => e.Kind.Stage(e.Phase).Power * (e.Roused > 0 ? 1 + e.Boost : 1);
    static float Speed(Enemy e)
    {
        float s = e.Kind.MoveSpeed * e.Kind.Stage(e.Phase).Pace * (e.Roused > 0 ? 1.2f : 1);
        if (e.Broken != 0) for (int i = 0; i < e.Kind.Parts!.Count; i++) if ((e.Broken & 1 << i) != 0) s *= e.Kind.Parts[i].Pace;
        return s;
    }

    /// <summary>How far off it waits for its turn. A beast too tired to go on being angry drifts in close enough to hear a hum.</summary>
    static float Stand(Enemy e) => e.Kind.Calmable && e.Health <= e.MaxHealth * CalmSystem.Tired ? MathF.Min(e.Kind.Standoff, CalmSystem.Reach - 1.7f) : e.Kind.Standoff;

    static bool Shoots(AttackDef a) => a.Projectile || a.Style == AttackStyle.Volley || a is { Style: AttackStyle.Line, Range: >= 8 };
    /// <summary>The attack it keeps its distance for: the first one it still has that is aimed at you.</summary>
    static AttackDef Main(Enemy e) { foreach (var a in e.Kind.Attacks) if (a.Weight > 0 && !Anywhere(a) && e.Has(a.Needs)) return a; return e.Kind.Attacks[0]; }
    /// <summary>Has to be near you to matter.</summary>
    static bool Close(AttackDef a) => !Shoots(a) && a.Style is not (AttackStyle.Rouse or AttackStyle.Call);
    /// <summary>Does not care where you stand.</summary>
    static bool Anywhere(AttackDef a) => a.Style is AttackStyle.Rouse or AttackStyle.Call;
    static bool InReach(Enemy e, AttackDef a, float gap) => Anywhere(a) || gap <= Within(e, a) && gap >= a.MinRange;

    /// <summary>Whether an attack is possible now, distance aside.</summary>
    static bool Usable(SimContext ctx, Enemy e, AttackDef a, bool named = false)
    {
        if (a.Weight <= 0 && !named || e.Phase < a.FromPhase || e.Phase > a.ToPhase || !e.Has(a.Needs)) return false;
        if (a.Every > 0 && e.ReadyAt is { } ready && ready[Index(e, a)] > ctx.Tick) return false;
        if (!Anywhere(a)) return true;
        int friends = 0; bool worth = false;
        foreach (var o in ctx.Actors)
        {
            if (o is not Enemy { Alive: true } f || f == e || f.Pack != e.Pack || e.Pack == 0) continue; friends++;
            if (a.Style == AttackStyle.Rouse && Vector3.Distance(f.Feet, e.Feet) <= a.Range) worth |= a.Boost > 0 && f.Roused <= 0 || a.Mend > 0 && f.Health < f.MaxHealth * 0.7f;
        }
        return a.Style == AttackStyle.Rouse ? worth : friends <= 1;           // nobody is called while help is still there
    }
    static int Index(Enemy e, AttackDef a) { for (int i = 0; i < e.Kind.Attacks.Count; i++) if (ReferenceEquals(e.Kind.Attacks[i], a)) return i; return 0; }

    void Start(SimContext ctx, Enemy e, AttackDef a, Vector3 direction)
    {
        e.Attack = a; e.AttackTime = 0; e.Struck = e.Aimed = false; e.Sent = 0; e.AttackDirection = direction; e.Next = null; if (e.Target is { } t) _pressed[t.Id] = ctx.Tick;
        if (a.Every > 0) (e.ReadyAt ??= new uint[e.Kind.Attacks.Count])[Index(e, a)] = ctx.Tick + (uint)(a.Every * SimConst.TicksPerSecond);
        ctx.Events.Add(new ActionStarted(ctx.Tick, e.Id, new(a.Name), a.Windup));
    }

    /// <summary>The attack a phase opens with, as soon as it can be used. Given up after a while, so nobody can stall a boss by keeping away.</summary>
    static AttackDef? Opening(SimContext ctx, Enemy e, float gap, float off)
    {
        if (e.Next is not { } a) return null;
        if (!Usable(ctx, e, a, true) || e.AttackWait < -4) { e.Next = null; return null; }
        return (Anywhere(a) || gap >= a.MinRange && gap <= a.Range + a.Lunge) && (a.ArcDegrees >= 359 || off < 0.6f) ? a : null;
    }

    /// <summary>Goes straight on to the attack that follows this one, if the target is still there to be hit. It gets its own wind-up, so it can be read.</summary>
    bool Follow(SimContext ctx, Enemy e, AttackDef a, Hero t)
    {
        if (a.Then is null || e.Sent < 0) return false;
        e.Sent = -1;                                                 // decided once, as the blow ends
        if (e.Kind.Named(a.Then) is not { } next || !Usable(ctx, e, next, true) || !t.Alive) return false;
        float gap = Angles.Flat(t.Feet - e.Feet).Length() - t.HalfWidth - e.HalfWidth; if (!Anywhere(next) && (gap > Within(e, next) + 1 || gap < next.MinRange)) return false;
        Start(ctx, e, next, e.Forward); return true;
    }

    // ---- where to wait ----

    static bool Behind(Enemy e, Hero t) => MathF.Abs(Angles.Wrap(Angles.Of(e.Feet - t.Feet) - (t.Riding?.Yaw ?? t.Yaw))) > 1.7f;

    /// <summary>The friend a supporter hides behind: whoever is nearest the target and fights for itself.</summary>
    static Enemy? Shelter(SimContext ctx, Enemy e, Hero t)
    {
        Enemy? best = null; float near = float.MaxValue;
        foreach (var a in ctx.Actors) if (a is Enemy { Alive: true, Kind.Tactic: not Tactic.Support } f && f != e && f.Pack == e.Pack && Vector3.Distance(f.Feet, t.Feet) is var d && d < near && d < 25) { near = d; best = f; }
        return best;
    }

    /// <summary>Where a creature with a plan of its own wants to go, or null to stand off like the rest.</summary>
    static Vector3? Placed(SimContext ctx, Enemy e, Hero t, Vector3 toward, float gap)
    {
        float speed = Speed(e); bool ready = e.AttackWait <= 0.4f;
        switch (e.Kind.Tactic)
        {
            case Tactic.Skirmish when !ready:
                if (gap > Stand(e) + 5) return toward * speed;
                return gap < Stand(e) + 2.5f ? (-toward + new Vector3(-toward.Z, 0, toward.X) * e.OrbitSign * 0.45f) * speed : null;
            case Tactic.Flank when gap < Stand(e) + 6 && !Behind(e, t) && e.AttackWait > -PatientFor:
            {   // round by the shorter way, keeping its distance
                float off = Angles.Wrap(Angles.Of(e.Feet - t.Feet) - (t.Riding?.Yaw ?? t.Yaw)); var round = new Vector3(toward.Z, 0, -toward.X) * (off >= 0 ? -1 : 1); float keep = Math.Clamp(Stand(e) - gap, -1, 1);
                return Angles.FlatUnit(round - toward * keep, round) * speed;
            }
            case Tactic.Support when Shelter(ctx, e, t) is { } friend:
            {
                var spot = friend.Feet + Angles.FlatUnit(friend.Feet - t.Feet, -toward) * 4; var way = Angles.Flat(spot - e.Feet);
                return way.Length() < 1 ? Vector3.Zero : Vector3.Normalize(way) * speed * MathF.Min(1, way.Length() / 3);
            }
            default: return null;
        }
    }

    /// <summary>Turns a swimmer along the shore rather than letting it run aground.</summary>
    static Vector3 Afloat(SimContext ctx, Enemy e, Vector3 want)
    {
        if (ctx.World is not World.VoxelWorld w || want.LengthSquared() < 0.01f) return want;
        float ahead = e.HalfWidth + 0.8f; foreach (float turn in (ReadOnlySpan<float>)[0, 0.6f, -0.6f, 1.2f, -1.2f, 1.9f, -1.9f])
        {
            var way = Vector3.Transform(want, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn * e.OrbitSign)); var at = e.Feet + Vector3.Normalize(way) * ahead;
            if (Deep(w, at, e.Height)) return way * (turn == 0 ? 1 : 0.7f);
        }
        return Vector3.Zero;
    }
    static bool Deep(World.VoxelWorld w, Vector3 at, float height) => w.GroundAt(at.X, at.Z) < w.WaterLevel - height * 0.8f;

    // ---- shields ----

    /// <summary>A shield is up in a fight until it is broken, and comes down for each attack. That is when to strike.</summary>
    static void Shield(Enemy e)
    {
        if (e.Kind.Guard is not { } g) return;
        if (e.GuardDown > 0) e.GuardDown -= Dt; else if (e.GuardLeft <= 0) e.GuardLeft = g.Strength;
        e.Guarding = e.GuardDown <= 0 && e.Phase >= g.FromPhase && e is { StaggerLeft: <= 0, Roar: <= 0, Attack: null, Soother: null, Mood: EnemyMood.Alert or EnemyMood.Fight };
    }
}
