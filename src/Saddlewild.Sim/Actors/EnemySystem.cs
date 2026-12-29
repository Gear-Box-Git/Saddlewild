using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Actors;

/// <summary>Packs that notice, surround and take turns. At most two of a pack attack one hero at once, never on the same beat.
/// Bosses take no turns: see EnemySystem.Boss.cs. The attacks that mark ground, dig, leap or rouse are in EnemySystem.Moves.cs, and the ways to wait in EnemySystem.Tactics.cs.</summary>
public sealed partial class EnemySystem(CombatResolver combat) : ISimSystem
{
    const float Dt = SimConst.Dt, StepUp = 0.55f; const int AttackersAtOnce = 2;
    /// <summary>When each hero was last attacked, so that nobody has to answer two at once.</summary>
    readonly Dictionary<EntityId, uint> _pressed = [];
    float SincePressed(SimContext ctx, Hero h) => _pressed.TryGetValue(h.Id, out uint t) ? (ctx.Tick - t) * Dt : 9;

    public void Step(SimContext ctx)
    {
        for (int i = ctx.Actors.Count - 1; i >= 0; i--)
            if (ctx.Actors[i] is Enemy e) { if (e.Alive) Live(ctx, e); else if (e.Health > 0 ? Peaceful(ctx, e) : Dead(ctx, e)) ctx.Actors.RemoveAt(i); }
        for (int i = ctx.Rings.Count - 1; i >= 0; i--) if (Spread(ctx, ctx.Rings[i])) ctx.Rings.RemoveAt(i);
        for (int i = ctx.Pools.Count - 1; i >= 0; i--) if (Seethe(ctx, ctx.Pools[i])) ctx.Pools.RemoveAt(i);
        for (int i = ctx.Projectiles.Count - 1; i >= 0; i--) if (!ctx.Projectiles[i].ByHero && Fly(ctx, ctx.Projectiles[i])) ctx.Projectiles.RemoveAt(i);
    }

    static float Damage(Enemy e, AttackDef a) => Formulas.PlayerHealth(e.Level) * a.Power * e.Kind.DamageScale * Might(e);

    /// <summary>A calmed beast grazes about its home until nobody is looking.</summary>
    static bool Peaceful(SimContext ctx, Enemy e)
    {
        e.Wait -= Dt; e.Tumbling = false; var want = Wander(ctx, e) + Apart(ctx, e); if (e.Kind.Swims) want = Afloat(ctx, e, want); if (want.LengthSquared() > 0.5f) e.Yaw = Angles.Towards(e.Yaw, Angles.Of(want), 4 * Dt);
        HeroSystem.MoveBody(ctx, e, Angles.Approach(Angles.Flat(e.Velocity), want, 14 * Dt), e.Velocity.Y, 22, 1, false, StepUp); return CalmSystem.Leaves(ctx, e);
    }

    bool Dead(SimContext ctx, Enemy e)
    {
        if (e.Kind.Named(e.Kind.Parting) is { } last) Part(ctx, e, last);
        e.GoneFor += Dt; var flat = Angles.Flat(e.Velocity); if (e.Grounded) flat = Angles.Approach(flat, Vector3.Zero, 14 * Dt);
        HeroSystem.MoveBody(ctx, e, flat, e.Velocity.Y, 22, 1, !e.Grounded, StepUp);
        return e.GoneFor > (e.Boss ? 4 : MathF.Max(1.6f, e.Kind.Named(e.Kind.Parting) is { } a ? PartingWait + a.Windup + 0.1f : 0));
    }

    void Live(SimContext ctx, Enemy e)
    {
        e.BurnTick -= Dt; e.AttackWait -= Dt; e.Wait -= Dt; e.Roused = MathF.Max(0, e.Roused - Dt); if (e.Boss || e.Kind.Phases is not null) Phases(ctx, e); Shield(e);
        var flat = Angles.Flat(e.Velocity);
        if (e.StaggerLeft > 0)
        {
            e.StaggerLeft -= Dt; if (e.Grounded) { e.Tumbling = false; flat = Angles.Approach(flat, Vector3.Zero, 18 * Dt); }
            HeroSystem.MoveBody(ctx, e, flat, e.Velocity.Y, 22, 1, !e.Grounded, StepUp); return;
        }
        if (e.Roar > 0) { e.Roar -= Dt; if (e.Target is { } heard) Face(e, heard.Feet, 2); HeroSystem.MoveBody(ctx, e, Angles.Approach(flat, Vector3.Zero, 26 * Dt), e.Velocity.Y, 22, 1, false, StepUp); return; }
        e.Tumbling = false;
        if (e.Soother is { } kind)
        {   // it listens, and comes a little closer
            e.Attack = null; e.Next = null; e.AttackWait = MathF.Max(e.AttackWait, 1); Face(e, kind.Feet, 4); var near = Angles.Flat(kind.Feet - e.Feet); near = near.Length() > e.HalfWidth + 1.6f ? Vector3.Normalize(near) * 1.5f : Vector3.Zero;
            HeroSystem.MoveBody(ctx, e, Angles.Approach(flat, near, 20 * Dt), e.Velocity.Y, 22, 1, false, StepUp); return;
        }
        Notice(ctx, e);
        Vector3 want = Vector3.Zero; float turn = 7;
        if (e.Attack is { } a) { want = Attacking(ctx, e, a, ref turn); }
        else switch (e.Mood)
        {
            case EnemyMood.Idle when MathF.Abs(e.Home.Y - e.Feet.Y) > OutOfReach && e.Grounded: e.Mood = EnemyMood.Return; e.Lost = 0; break;       // knocked off a wall and forgotten there
            case EnemyMood.Idle: want = Wander(ctx, e); break;
            case EnemyMood.Alert: Face(e, e.Target!.Feet, 9); if (e.Wait <= 0) e.Mood = EnemyMood.Fight; break;
            case EnemyMood.Fight: want = Around(e, e.Boss ? Stalk(ctx, e) : Fight(ctx, e)); break;
            case EnemyMood.Return:
                bool home = Angles.Flat(e.Home - e.Feet).Length() < 2 && MathF.Abs(e.Home.Y - e.Feet.Y) < OutOfReach, over = !e.Boss || e.Lost > GiveUp;
                want = home ? Vector3.Zero : Angles.FlatUnit(e.Home - e.Feet, Vector3.Zero) * e.Kind.MoveSpeed * 1.2f; if (over) e.Health = Math.Min(e.MaxHealth, e.Health + Math.Max(1, e.MaxHealth / 60));
                want = Around(e, want); e.Lost += Dt;
                if (e.Lost > 9 && !home) e.Place(e.Home, e.Yaw);                       // something is in the way and nobody is looking
                if (home && over) { e.Mood = EnemyMood.Idle; e.Health = e.MaxHealth; e.Lost = 0; Settle(ctx, e); } break;
        }
        if (e.PinnedUntil > ctx.Tick && e.Attack is not { Style: AttackStyle.Rush }) want = Vector3.Zero; else want += Apart(ctx, e);
        if (e.Kind.Swims) want = Afloat(ctx, e, want);
        flat = Angles.Approach(flat, want, (e.Attack is null ? 26 : 700) * Dt); var before = e.Feet;
        if (e.Attack is null && e.Mood != EnemyMood.Fight && want.LengthSquared() > 0.5f) e.Yaw = Angles.Towards(e.Yaw, Angles.Of(want), turn * Dt);
        HeroSystem.MoveBody(ctx, e, flat, e.Velocity.Y, 22, 1, false, e.HalfWidth > 0.6f ? 1.05f : StepUp);
        float went = Angles.Flat(e.Feet - before).Length(); e.Blocked = e.Attack is null && want.LengthSquared() > 1 && went < want.Length() * Dt * 0.25f ? e.Blocked + Dt : 0;
        if (e.Attack is { Style: AttackStyle.Rush } rush) Rushed(ctx, e, rush, Vector3.Dot(Angles.Flat(e.Feet - before), e.AttackDirection));      // how far on, so that it cannot slide round a post
        if (e.Feet.Y < -20) { e.Health = 0; }
    }

    /// <summary>Something solid is in the way: go round it for a moment, then try again.</summary>
    static Vector3 Around(Enemy e, Vector3 want)
    {
        if (e.Blocked > 0.35f) { e.Blocked = 0; e.Detour = 1.1f; e.OrbitSign = -e.OrbitSign; }
        if (e.Detour <= 0 || want == Vector3.Zero) return want;
        e.Detour -= Dt; return want * 0.25f + new Vector3(-want.Z, 0, want.X) * e.OrbitSign;
    }

    /// <summary>Knocked off a cliff, with the hero still up there: it goes home instead of raging where nobody can reach it. A hero who follows it down can still fight it.</summary>
    static bool Below(Enemy e, Hero t) => e.Grounded && MathF.Min(e.Home.Y, t.Feet.Y) - e.Feet.Y > 6;

    static void Face(Enemy e, Vector3 at, float rate) => e.Yaw = Angles.Towards(e.Yaw, Angles.Of(at - e.Feet), rate * Dt);

    void Notice(SimContext ctx, Enemy e)
    {
        if (e.Mood == EnemyMood.Return)
        {   // a boss is slow to believe that it has won
            if (e.Boss && e.Lost < GiveUp && Other(ctx, e) is { } again) { e.Target = again; e.Mood = EnemyMood.Fight; e.Lost = 0; }
            return;
        }
        if (!e.Boss && e.Target is { Alive: false } fallen)
            foreach (var a in ctx.Actors) if (a is Hero { Alive: true } next && next != fallen && Vector3.Distance(next.Feet, e.Feet) < 30) { e.Target = next; e.Attack = null; break; }          // their friend is still fighting
        if (e.Target is { } t && (!t.Alive || Angles.Flat(e.Feet - e.Home).Length() > e.Kind.Leash || Vector3.Distance(t.Feet, e.Feet) > 45 || Below(e, t) || e.Boss && Angles.Flat(t.Feet - e.Home).Length() > e.Kind.Leash + 1.5f))
        {
            // Someone else may still be fighting.
            if (e.Boss && Other(ctx, e) is { } next) { e.Target = next; return; }
            e.Target = null; e.Attack = null; e.Mood = EnemyMood.Return; e.Lost = 0; return;
        }
        if (!e.Boss && e.Mood == EnemyMood.Fight && e.Target is { } high)
        {   // up on a wall, or down in a pit: it cannot get there, so after a while it stops trying
            e.Lost = Beyond(ctx, e, high) ? e.Lost + Dt : 0; if (e.Lost > Patience) { e.Target = null; e.Attack = null; e.Mood = EnemyMood.Return; e.Lost = 0; return; }
        }
        if (e.Target is { HiddenLeft: > 0 } && !(e.Boss && e.Attack is not null))
        {   // lost in the smoke
            if (e.Boss && Other(ctx, e) is { } next) { e.Target = next; return; }
            e.Target = null; e.Attack = null; e.Mood = EnemyMood.Idle; e.WanderTo = e.Feet; e.Wait = 1;
        }
        if (e.Mood is EnemyMood.Alert or EnemyMood.Fight) return;
        Hero? seen = null; float near = float.MaxValue;
        foreach (var a in ctx.Actors)
            if (a is Hero { Alive: true, HiddenLeft: <= 0 } h && Vector3.Distance(h.Feet, e.Feet) is var far && far < near && far < (e.Health < e.MaxHealth ? 60 : h.Riding is null ? e.Kind.Sight : e.Kind.Sight * 1.46f)
                && (e.Health < e.MaxHealth || far < 4 || Sees(ctx, e, h)) && (e.Boss || e.Health < e.MaxHealth || !Beyond(ctx, e, h))) (seen, near) = (h, far);
        if (seen is null || e.Boss && Angles.Flat(seen.Feet - e.Home).Length() > e.Kind.Leash) return;
        foreach (var a in ctx.Actors)
            if (a is Enemy { Alive: true, Mood: EnemyMood.Idle } o && o.Pack == e.Pack)
            { o.Target = seen; o.Mood = EnemyMood.Alert; o.Wait = 0.35f + ctx.Random.NextFloat() * 0.35f; o.AttackWait = 0.5f + ctx.Random.NextFloat() * 1.4f; ctx.Events.Add(new PackStirred(ctx.Tick, o.Id)); }
    }

    const float Patience = 6, OutOfReach = 7;
    /// <summary>Whether the hero stands far above or below, where this creature can neither walk to them nor shoot them.</summary>
    static bool Beyond(SimContext ctx, Enemy e, Hero h) => MathF.Abs(h.Feet.Y - e.Feet.Y) > OutOfReach && !(e.Kind.Attacks.Any(a => Shoots(a) && Vector3.Distance(h.Feet, e.Feet) < a.Range + 4) && Sees(ctx, e, h));

    static bool Sees(SimContext ctx, Enemy e, Hero h)
    {
        var eye = e.Feet + new Vector3(0, e.Height * 0.9f, 0); var to = h.Feet + new Vector3(0, h.Height * 0.8f, 0) - eye;
        return !ctx.World.Raycast(eye, to, to.Length(), out var hit) || Cubes.IsLeaf((byte)hit.Cube);
    }

    static Vector3 Wander(SimContext ctx, Enemy e)
    {
        if (e.Wait <= 0) { e.Wait = 2 + ctx.Random.NextFloat() * 4; float a = ctx.Random.NextFloat() * MathF.Tau; e.WanderTo = e.Home + Angles.Forward(a) * (1 + ctx.Random.NextFloat() * 4); }
        var to = Angles.Flat(e.WanderTo - e.Feet); return to.Length() < 0.6f ? Vector3.Zero : Vector3.Normalize(to) * 1.4f;
    }

    Vector3 Fight(SimContext ctx, Enemy e)
    {
        var t = e.Target!; var to = Angles.Flat(t.Feet - e.Feet); float gap = to.Length() - t.HalfWidth - e.HalfWidth; var toward = Angles.FlatUnit(to, e.Forward);
        Face(e, t.Feet, 8);
        AttackDef? pick = null; bool helping = e.Kind.Tactic == Tactic.Support && Shelter(ctx, e, t) is not null;
        foreach (var a in e.Kind.Attacks)
            if (InReach(e, a, gap) && Usable(ctx, e, a) && !(helping && Close(a) && gap > 2.5f)) { pick = a; if (ctx.Random.NextFloat() < 0.5f) break; }
        if (pick is not null && e.AttackWait <= 0 && (e.Grounded || e.InWater) && t.DodgeLeft <= 0 && SincePressed(ctx, t) > 0.45f && Attackers(ctx, t, out bool boss) < (boss ? 1 : AttackersAtOnce)
            && MathF.Abs(Angles.Wrap(Angles.Of(to) - e.Yaw)) < 0.6f && !(e.Kind.Tactic == Tactic.Flank && Close(pick) && !Behind(e, t) && e.AttackWait > -PatientFor))
        {
            Start(ctx, e, pick, toward); return Vector3.Zero;
        }
        if (Placed(ctx, e, t, toward, gap) is { } place) return place;
        bool ranged = Shoots(Main(e));
        float reach = Within(e, Main(e)) - 0.05f; bool ready = e.AttackWait <= 0.4f;       // once ready, it comes close enough for its first attack
        float near = ranged ? 8 : ready ? MathF.Min(1.6f, reach * 0.8f) : Stand(e), far = ranged ? 12 : ready ? MathF.Min(near + 1.2f, reach) : near + 1.2f, speed = Speed(e);
        if (ctx.Random.NextFloat() < 0.004f) e.OrbitSign = -e.OrbitSign;
        var side = new Vector3(-toward.Z, 0, toward.X) * e.OrbitSign;
        if (gap > far + 5) return toward * speed * 1.25f;
        if (gap > far) return (toward + side * 0.35f) * speed;
        if (gap < near) return (-toward * (ranged ? 1 : 0.6f) + side * 0.5f) * speed * 0.7f;
        return side * speed * e.Kind.Circling;
    }

    /// <summary>The widest gap between the two bodies at which this attack is worth starting. A blow without a lunge is measured from the middle of whoever strikes it.</summary>
    static float Within(Enemy e, AttackDef a) => a.Range + a.Lunge * 0.8f - 0.2f - (a is { Lunge: <= 0, Projectile: false, Style: AttackStyle.Strike } ? e.HalfWidth : 0);

    /// <summary>A boss is not counted, but beside one the rest hold back.</summary>
    static int Attackers(SimContext ctx, Hero t, out bool boss)
    {
        int n = 0; boss = false; foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && e.Target == t) { if (e.Boss) boss = true; else if (e.Attack is not null) n++; }
        return n;
    }

    Vector3 Attacking(SimContext ctx, Enemy e, AttackDef a, ref float turn)
    {
        e.AttackTime += Dt; var t = e.Target;
        if (t is null) { e.Attack = null; return Vector3.Zero; }
        if (e.AttackTime < a.Windup)
        {   // follow the target until the last moment, then commit
            if (Mark(ctx, e, a, t)) return Vector3.Zero;
            if (e.AttackTime < a.Windup * 0.72f) { Face(e, t.Feet, e.Boss ? 3.4f : 7); e.AttackDirection = e.Forward; }
            return e.AttackDirection * (a.Style == AttackStyle.Rush ? -3.5f : a.Lunge > 0 ? -0.8f : 0);   // backing up before a rush is part of the warning
        }
        float active = e.AttackTime - a.Windup;
        if (active < a.Active)
        {
            if (a.Style != AttackStyle.Strike) return Special(ctx, e, a, t, active);
            if (a.Projectile) { if (!e.Struck) { e.Struck = true; Spit(ctx, e, a, t); } return Vector3.Zero; }
            if (!e.Struck)
            {
                if (a.ArcDegrees >= 359) { ctx.Events.Add(new Shockwave(ctx.Tick, e.Feet, a.Range, a.Name)); Soak(ctx, e, a, e.Feet, a.Range); }
                float reach = CombatResolver.ReachOf(e, a);
                foreach (var o in ctx.Actors.ToArray())
                    if (o is Hero { Alive: true } or Mount { Owner: not null, Rider: null, Passenger: null, State: not Mounts.MountState.Retreated } && o is var h && CombatResolver.InArc(e.Feet, e.Yaw, e.Height, h, reach, a.ArcDegrees))
                    {
                        e.Struck = true;
                        combat.Resolve(ctx, new(e.Id, h.Id, ctx.NewHit(), ctx.Tick, Damage(e, a), DamageSource.Enemy, a.ArcDegrees >= 359 ? Angles.FlatUnit(h.Feet - e.Feet, e.Forward) : e.Forward, a.Knock, a.Launch, 0.25f));
                    }
                if (a.Lunge <= 0) e.Struck = true;
            }
            return e.AttackDirection * (e.Struck ? 2 : a.Lunge / a.Active);
        }
        if (a.Style is AttackStyle.Leap or AttackStyle.Burrow && !e.Struck) Arrive(ctx, e, a);
        if (Follow(ctx, e, a, t) || active < a.Active + a.Recovery) return Vector3.Zero;
        e.Attack = null; e.AttackWait = a.Cooldown * (0.7f + ctx.Random.NextFloat() * 0.7f) * e.Kind.Stage(e.Phase).Haste * (e.Roused > 0 ? 0.8f : 1); return Vector3.Zero;
    }

    static void Spit(SimContext ctx, Enemy e, AttackDef a, Hero t)
    {
        if (a.Speed > 0) { Loose(ctx, e, a, t); return; }
        var from = e.Feet + new Vector3(0, e.Height * 0.8f, 0) + e.Forward * 0.5f; var to = t.Centre - from;
        float time = Math.Clamp(Angles.Flat(to).Length() / 13, 0.45f, 1.2f); const float g = 12;
        to += Angles.Flat(t.Velocity) * time * 0.45f;                        // leads a little, so changing direction beats it
        var p = new Projectile { Id = ctx.NewId(), From = e.Id, At = from, Previous = from, Velocity = new(to.X / time, to.Y / time + g * time / 2, to.Z / time), Power = Damage(e, a), Knock = a.Knock };
        ctx.Projectiles.Add(p); ctx.Events.Add(new Spat(ctx.Tick, e.Id, p.Id));
    }

    bool Fly(SimContext ctx, Projectile p)
    {
        p.Previous = p.At; p.Life -= Dt; p.Velocity.Y -= p.Fall * Dt; var step = p.Velocity * Dt; float far = step.Length();
        foreach (var o in ctx.Actors)
        {
            if (o is not Hero { Alive: true } h) continue;
            var d = p.At + step - h.Centre; if (MathF.Abs(d.X) > h.HalfWidth + p.Radius || MathF.Abs(d.Z) > h.HalfWidth + p.Radius || MathF.Abs(d.Y) > h.Height / 2 + p.Radius) continue;
            if (p.Blast > 0) { Land(ctx, p, p.At); return true; }
            if (h.SafeLeft > 0) continue;
            combat.Resolve(ctx, new(p.From, h.Id, ctx.NewHit(), ctx.Tick, p.Power, DamageSource.Enemy, Angles.FlatUnit(p.Velocity, Vector3.UnitZ), p.Knock, 0, 0.15f));
            ctx.Events.Add(new Splashed(ctx.Tick, p.At, p.Kind)); return true;
        }
        if (ctx.World.Raycast(p.At, step, far, out var hit)) { if (p.Blast > 0) Land(ctx, p, hit.Point); else ctx.Events.Add(new Splashed(ctx.Tick, hit.Point, p.Kind)); return true; }
        p.At += step; return p.Life <= 0;
    }

    static Vector3 Apart(SimContext ctx, Enemy e)
    {
        var push = Vector3.Zero;
        foreach (var o in ctx.Actors)
        {
            if (o == e || !o.Alive || o is Hero { Riding: not null }) continue;
            var d = Angles.Flat(e.Feet - o.Feet); float room = e.HalfWidth + o.HalfWidth + (o is Enemy ? 0.45f : 0.1f), l = d.Length();
            if (l < room && MathF.Abs(e.Feet.Y - o.Feet.Y) < 1.5f) push += (l < 0.01f ? new Vector3(e.Id.Value % 2 == 0 ? 1 : -1, 0, 0.3f) : d / l) * (room - l) * 9;
        }
        return push;
    }
}
