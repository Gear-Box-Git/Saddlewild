using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Mounts;

/// <summary>Wild mounts: how they graze, take fright, test whoever holds out their food, and choose them. No harm and no dice:
/// the same patience always works, and trust once won is never lost.</summary>
public sealed class TamingSystem(IContentDb content) : ISimSystem
{
    const float Dt = SimConst.Dt, StepUp = 1.05f;
    /// <summary>Picking and freeing reach, how near to offer, and the pace that does not frighten.</summary>
    public const float Reach = 3, OfferRange = 7, CalmPace = 3;
    const float EatSeconds = 1.1f, HandReach = 1.75f, Grace = 0.3f, Roam = 9, BushRegrows = 90;

    sealed class Home { public required MountDef Kind; public Vector3 At; public int Level, Guards, Breed; public bool Trapped; public EntityId Now; public float Empty; public Sleep Sleep; public bool Away; }
    sealed class Bush { public required ForageDef Kind; public Vector3 At; public EntityId Now; public float Empty; public Sleep Sleep; }
    /// <summary>Those from data are taken away while everyone is far off, so a big world costs nothing.</summary>
    enum Sleep : byte { Never, Awake, Asleep }
    const float Wakes = 140, Dozes = 190;
    readonly List<Home> _homes = []; readonly List<Bush> _bushes = []; readonly List<Mount> _won = [];

    /// <summary>Where wild mounts live: the kind, the breed and the spot.</summary>
    public IEnumerable<(MountDef Kind, int Breed, Vector3 At)> Homes => _homes.Select(h => (h.Kind, h.Breed, h.At));
    public Mount AddHome(SimContext ctx, string mount, Vector3 at, int level, bool trapped = false, int guards = 0, int breed = 0)
    {
        var h = new Home { Kind = content.Get<MountDef>(new(mount)), At = at, Level = level, Trapped = trapped, Guards = guards, Breed = breed }; _homes.Add(h); return Appear(ctx, h);
    }
    public Forage AddBush(SimContext ctx, string kind, Vector3 at)
    {
        var b = new Bush { Kind = content.Get<ForageDef>(new(kind)), At = at }; _bushes.Add(b); return Grow(ctx, b);
    }

    /// <summary>All the wild places in data/mounts. Nothing appears until someone comes near.</summary>
    public void AddFromData(Func<float, float, Vector3> ground)
    {
        foreach (var d in content.All<WildDef>())
        {
            for (int i = 0; i < d.Homes.Count; i++) _homes.Add(new() { Kind = content.Get<MountDef>(d.Mount), At = ground(d.Homes[i].X, d.Homes[i].Y), Level = d.Level, Breed = d.Breeds?[i] ?? 0, Sleep = Sleep.Asleep });
            foreach (var p in d.Bushes) _bushes.Add(new() { Kind = content.Get<ForageDef>(d.Forage), At = ground(p.X, p.Y), Sleep = Sleep.Asleep });
        }
    }
    /// <summary>True while there is nothing more to do for it, because it is asleep.</summary>
    static bool Dozing(SimContext ctx, Vector3 at, EntityId now, ref Sleep sleep, out bool wakes)
    {
        wakes = false; if (sleep == Sleep.Never) return false;
        if (sleep == Sleep.Asleep) { if (!Near(ctx, at, Wakes)) return true; sleep = Sleep.Awake; wakes = true; return false; }
        if (Near(ctx, at, Dozes) || ctx.Find(now) is not { } a) return false;
        ctx.Actors.Remove(a); sleep = Sleep.Asleep; return true;
    }

    Mount Appear(SimContext ctx, Home h)
    {
        var m = MountRules.Create(ctx, h.Kind.Id, h.Level, h.At, ctx.Random.NextFloat() * MathF.Tau - MathF.PI, breed: h.Breed); m.State = h.Trapped ? MountState.Trapped : MountState.Wild;
        m.Wild = new() { Home = h.At, GoTo = h.At, Guards = h.Guards, Mood = h.Trapped ? WildMood.Trapped : WildMood.Grazing }; h.Now = m.Id; h.Empty = 0; ctx.Actors.Add(m); return m;
    }
    static Forage Grow(SimContext ctx, Bush b)
    {
        var f = new Forage { Id = ctx.NewId(), Def = b.Kind.Id, Kind = b.Kind, HalfWidth = 0.4f, Height = 0.9f, Grounded = true }; f.Place(b.At, b.At.X * 1.7f + b.At.Z); b.Now = f.Id; b.Empty = 0; ctx.Actors.Add(f); return f;
    }

    public void Step(SimContext ctx)
    {
        for (int i = ctx.Actors.Count - 1; i >= 0; i--) if (ctx.Actors[i] is Hero { Interact: true } h) Press(ctx, h);       // backwards, because a picked bush goes
        for (int i = 0; i < ctx.Actors.Count; i++)
            if (ctx.Actors[i] is Mount { Owner: null, Wild: { } w } m) { if (m.State == MountState.Trapped) Stand(ctx, m); else Live(ctx, m, w, content.Get<TamingDef>(m.Def)); }
        foreach (var m in _won) Win(ctx, m); _won.Clear();
        if (ctx.Tick % 60 == 0) GrowBack(ctx);
    }

    // ---- the button ----

    void Press(SimContext ctx, Hero h)
    {
        if (!h.Alive) return;
        Actor? near = null; float best = float.MaxValue;
        foreach (var a in ctx.Actors)
        {
            float reach = a switch { Forage => Reach, Mount { State: MountState.Trapped } => Reach + 0.5f, Mount { State: MountState.Wild } => OfferRange, _ => 0 }; if (reach == 0) continue;
            float gap = Vector3.Distance(a.Feet, h.Feet); if (gap > reach) continue;
            if (a is Mount { State: MountState.Wild }) gap += Reach;                    // a bush at your feet comes before an animal further off
            if (gap < best) { best = gap; near = a; }
        }
        if (near is null) return;
        h.Interact = false;
        switch (near)
        {
            case Forage f: float keen = h.Skills?.Gain("adventure.foraging").Power ?? 0; int found = f.Kind.Count + (keen > 0 && ctx.Random.NextFloat() < keen ? 1 : 0);
                Pantry.Give(ctx, h, f.Kind.Food, found, f.Centre); ctx.Events.Add(new Foraged(ctx.Tick, h.Id, f.Kind.Food, found, f.Centre)); ctx.Actors.Remove(f); break;
            case Mount { State: MountState.Trapped } m: Free(ctx, h, m, m.Wild!); break;
            case Mount m: Offer(ctx, h, m, m.Wild!); break;
        }
    }

    static void No(SimContext ctx, Hero h, string why) => ctx.Events.Add(new Refused(ctx.Tick, h.Id, why));

    static void Free(SimContext ctx, Hero h, Mount m, WildState w)
    {
        if (h.Riding is not null) { No(ctx, h, "step off to open the snare"); return; }
        if (w.Guards != 0) foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && e.Pack == w.Guards) { No(ctx, h, "beat the guards first"); return; }
        m.State = MountState.Wild; w.Trust = 1; w.Suitor = h; w.Mood = WildMood.Watching; w.Wait = 0;
        ctx.Events.Add(new MountFreed(ctx.Tick, h.Id, m.Id)); ctx.Events.Add(new TrustGained(ctx.Tick, h.Id, m.Id, 1));
    }

    static void Offer(SimContext ctx, Hero h, Mount m, WildState w)
    {
        if (w.Offering || w.Eating > 0) { if (w.Suitor != h) No(ctx, h, "someone else is feeding it"); return; }
        string? no = h.Riding is not null ? "step off to offer food" : h.Stable.Count >= MountRules.StableSize ? "your stable is full" : Pantry.Count(h, m.Kind.Food) == 0 ? "you have none of its food"
            : w.Startled > 0 ? "let it settle first" : null;
        if (no is not null) { No(ctx, h, no); return; }
        if (w.Suitor != h) { w.Suitor = h; w.Trust = 0; }
        w.Offering = true; w.OfferFor = 0; w.From = m.Feet; ctx.Events.Add(new FoodOffered(ctx.Tick, h.Id, m.Id));
    }

    // ---- the animal ----

    void Live(SimContext ctx, Mount m, WildState w, TamingDef t)
    {
        if (w.Suitor is { } s && ctx.Find(s.Id) != s) { if (w.Offering) w.Offering = false; w.Suitor = null; w.Trust = 0; w.Eating = 0; }
        if (w.Startled > 0) { w.Startled -= Dt; w.Mood = WildMood.Startled; Go(ctx, m, w.GoTo, t.FleeSpeed, 0.8f); return; }
        if (w.Eating > 0) { Eat(ctx, m, w); return; }
        if (w.Offering) { Coax(ctx, m, w, t); return; }
        Hero? near = null; float gap = t.NoticeRange;
        foreach (var a in ctx.Actors)
        {
            if (a is not Hero { Alive: true } h) continue;
            float d = Vector3.Distance(h.Feet, m.Feet); if (d < gap) { gap = d; near = h; }
        }
        if (near is null) { Graze(ctx, m, w); return; }
        bool loud = near.Action.Running || near.DodgeLeft > 0 || near.Riding is not null; float pace = Angles.Flat(near.Velocity).Length();
        if (gap < t.NoticeRange * 0.75f && (pace > CalmPace && Vector3.Dot(near.Velocity, m.Feet - near.Feet) > 0 || loud && gap < t.NoticeRange * 0.6f))
        {
            string why = near.Riding is not null ? "step off and walk" : loud ? "it fears a fight" : "walk, do not run";
            Bolt(ctx, m, w, near, 8, 1.3f); ctx.Events.Add(new MountStartled(ctx.Tick, m.Id, near.Id, why)); return;
        }
        w.Mood = WildMood.Watching; Face(m, near.Feet); Stand(ctx, m);
    }

    static void Graze(SimContext ctx, Mount m, WildState w)
    {
        w.Mood = WildMood.Grazing;
        if ((w.Wait -= Dt) <= 0)
        {
            w.Wait = 3 + ctx.Random.NextFloat() * 5; float turn = ctx.Random.NextFloat() * MathF.Tau; w.GoTo = Dry(ctx, m, w.Home + Angles.Forward(turn) * (2 + ctx.Random.NextFloat() * (Roam - 2)), w.Home);
        }
        bool astray = Angles.Flat(m.Feet - w.Home).Length() > Roam + 4; Go(ctx, m, w.GoTo, astray ? 6 : 2, 1);
    }

    /// <summary>Runs clear of someone, but never far from home, so it can always be found again.</summary>
    static void Bolt(SimContext ctx, Mount m, WildState w, Hero from, float distance, float seconds)
    {
        var away = Angles.FlatUnit(m.Feet - from.Feet, m.Forward); var to = m.Feet + away * distance; var out_ = Angles.Flat(to - w.Home);
        if (out_.Length() > 24) { var side = new Vector3(-away.Z, 0, away.X); if (Vector3.Dot(side, w.Home - m.Feet) < 0) side = -side; to = m.Feet + side * distance; }
        w.GoTo = Dry(ctx, m, to, w.Home); w.Startled = seconds; w.Wait = 2;
    }
    /// <summary>Keeps wild ones out of the water, or for a swimmer in the shallows, where someone on foot can reach it.</summary>
    static Vector3 Dry(SimContext ctx, Mount m, Vector3 to, Vector3 otherwise) => ctx.World is World.VoxelWorld g && g.GroundAt(to.X, to.Z) < g.WaterLevel - (m.Kind.Swims ? 0.9f : 0) ? otherwise : to;

    /// <summary>Someone is holding out food. Each part is its own test: it creeps closer, circles behind, rushes up to see whether they flinch, then walks up openly.</summary>
    static void Coax(SimContext ctx, Mount m, WildState w, TamingDef t)
    {
        var h = w.Suitor!; w.OfferFor += Dt; float gap = Angles.Flat(h.Feet - m.Feet).Length();
        string? broke = !h.Alive || h.SinceHurt < 0.3f ? "you were hurt" : gap > OfferRange + 6 ? "too far away" : w.OfferFor > Grace && Moved(h) ? "you moved" : null;
        if (broke is not null)
        {
            w.Offering = false; w.Trust = w.Parts; if (gap < 6) Bolt(ctx, m, w, h, 3.5f, 0.7f); ctx.Events.Add(new OfferEnded(ctx.Tick, h.Id, m.Id, broke)); return;
        }
        h.Yaw = Angles.Towards(h.Yaw, Angles.Of(m.Feet - h.Feet), 4 * Dt);
        int part = Math.Min(w.Parts, MountRules.TrustParts - 1); float done = w.Trust - part, length = t.Seconds[part];
        if (done < 0.98f) w.Trust = part + MathF.Min(0.98f, done + Dt / length);
        done = w.Trust - part; bool come = done >= 0.98f; var away = Angles.FlatUnit(m.Feet - h.Feet, h.Forward); w.Mood = come ? WildMood.Coming : WildMood.Testing;
        if (come)
        {
            if (gap <= HandReach + 0.1f) { Take(ctx, m, w, h); return; }
            Go(ctx, m, h.Feet, part == 0 ? 2 : 3.2f, HandReach); return;
        }
        switch (part)
        {
            case 0: if (gap > 4.2f) Go(ctx, m, h.Feet, 1.6f, 4.2f); else { Face(m, h.Feet); Stand(ctx, m); } break;
            case 1: { var ahead = h.Feet + Angles.Forward(Angles.Of(away) + 0.7f) * 3.6f; Go(ctx, m, ahead, 3, 0.3f); break; }
            case 2:
                if (done < 0.55f) { if (gap < 5) Go(ctx, m, h.Feet + away * 6, 4, 0.5f); else { Face(m, h.Feet); Stand(ctx, m); } }
                else if (gap > 2.2f) Go(ctx, m, h.Feet, 9, 2.2f); else { Face(m, h.Feet); Stand(ctx, m); }
                break;
            default: if (gap > 2.6f) Go(ctx, m, h.Feet, 2, 2.6f); else { Face(m, h.Feet); Stand(ctx, m); } break;
        }
    }

    /// <summary>Looking around is free. Anything that shifts the feet or the arms is not.</summary>
    static bool Moved(Hero h) => h.Input.Move.LengthSquared() > 0.04f || Angles.Flat(h.Velocity).Length() > 0.8f || h.Action.Running || h.DodgeLeft > 0 || !h.Grounded || h.Riding is not null || h.StaggerLeft > 0;

    static void Take(SimContext ctx, Mount m, WildState w, Hero h)
    {
        if (!Pantry.Take(h, m.Kind.Food)) { w.Offering = false; w.Trust = w.Parts; ctx.Events.Add(new OfferEnded(ctx.Tick, h.Id, m.Id, "no food left")); return; }
        w.Trust = w.Parts + 1; w.Eating = EatSeconds; w.Mood = WildMood.Eating; ctx.Events.Add(new TrustGained(ctx.Tick, h.Id, m.Id, w.Parts));
    }

    void Eat(SimContext ctx, Mount m, WildState w)
    {
        w.Mood = WildMood.Eating; if (w.Suitor is { } h) Face(m, h.Feet); Stand(ctx, m);
        if ((w.Eating -= Dt) > 0) return;
        w.Eating = 0;
        if (w.Parts >= MountRules.TrustParts) { _won.Add(m); return; }
        // The hand stays out while there is food in it, so patience alone finishes the job.
        if (w.Suitor is { } s && Pantry.Count(s, m.Kind.Food) > 0) { w.OfferFor = 0; return; }
        w.Offering = false; if (w.Suitor is { } o) ctx.Events.Add(new OfferEnded(ctx.Tick, o.Id, m.Id, "it wants more"));
    }

    void Win(SimContext ctx, Mount wild)
    {
        var h = wild.Wild!.Suitor!; ctx.Actors.Remove(wild);
        foreach (var home in _homes) if (home.Now == wild.Id) home.Now = EntityId.None;
        var record = MountCare.Fresh(h, wild.Kind.Kind, MountRules.NewGuid(ref ctx.Random), wild.Breed); h.Stable.Add(record);
        if (h.Companion is null)
        {
            var m = MountRules.Create(ctx, wild.Def, h.Level, wild.Feet, wild.Yaw); m.Owner = h; m.Record = record.Id; MountCare.Refresh(h, m); h.Companion = m; ctx.Actors.Add(m);
        }
        ctx.Events.Add(new OfferEnded(ctx.Tick, h.Id, wild.Id, "")); ctx.Events.Add(new MountTamed(ctx.Tick, h.Id, record));
        RewardSystem.Grant(ctx, h, Formulas.EnemyXp(wild.Level) * 5, h.Centre);
    }

    void GrowBack(SimContext ctx)
    {
        foreach (var b in _bushes)
        {
            if (Dozing(ctx, b.At, b.Now, ref b.Sleep, out bool wakes)) continue; if (wakes) { Grow(ctx, b); continue; }
            if (ctx.Find(b.Now) is not null) continue;
            if ((b.Empty += 1) > BushRegrows || b.Empty > 15 && Wanted(ctx, b.At)) Grow(ctx, b);
        }
        foreach (var h in _homes)
        {
            if (Dozing(ctx, h.At, h.Now, ref h.Sleep, out bool wakes)) continue; bool late = !h.Trapped && content.Get<TamingDef>(h.Kind.Id).Nocturnal, night = World.WorldSky.IsNight(ctx.Now);
            // By day a creature of the night is away, but it does not leave while someone is close or has won some trust.
            if (late && !night && (wakes || ctx.Find(h.Now) is Mount { Wild.Suitor: null } && !Near(ctx, h.At, 40))) { if (ctx.Find(h.Now) is { } gone) ctx.Actors.Remove(gone); h.Away = true; }
            if (h.Away) { if (night && !Near(ctx, h.At, 8)) { h.Away = false; Appear(ctx, h); } continue; }
            if (wakes) { Appear(ctx, h); continue; }
            if (ctx.Find(h.Now) is not null) continue;
            // A snared one comes back only for someone who still has no mount, so nobody in a party goes without.
            if (h.Trapped ? (h.Empty += 1) > 15 && Wanted(ctx, h.At) : (h.Empty += 1) > 300 && !Near(ctx, h.At, 60)) Appear(ctx, h);
        }
    }
    static bool Near(SimContext ctx, Vector3 at, float reach) { foreach (var a in ctx.Actors) if (a is Hero && Vector3.Distance(a.Feet, at) < reach) return true; return false; }
    static bool Wanted(SimContext ctx, Vector3 at) { foreach (var a in ctx.Actors) if (a is Hero { Stable.Count: 0, Companion: null } && Vector3.Distance(a.Feet, at) < 150) return true; return false; }

    // ---- legs ----

    static void Face(Mount m, Vector3 at) => m.Yaw = Angles.Towards(m.Yaw, Angles.Of(at - m.Feet), 5 * Dt);
    static void Stand(SimContext ctx, Mount m) => HeroSystem.MoveBody(ctx, m, Angles.Approach(Angles.Flat(m.Velocity), Vector3.Zero, 26 * Dt), m.Velocity.Y, m.Tuning.Gravity, 1.15f, false, StepUp);
    static void Go(SimContext ctx, Mount m, Vector3 to, float speed, float arrive)
    {
        var way = Angles.Flat(to - m.Feet); float far = way.Length(); if (far <= arrive) { Stand(ctx, m); return; }
        float want = Angles.Of(way), off = MathF.Abs(Angles.Wrap(want - m.Yaw)); m.Yaw = Angles.Towards(m.Yaw, want, (speed > 6 ? 11 : 6) * Dt); if (off > 1) speed *= 0.4f;
        speed = MathF.Min(speed, 1 + (far - arrive) * 5);
        HeroSystem.MoveBody(ctx, m, Angles.Approach(Angles.Flat(m.Velocity), m.Forward * speed, 30 * Dt), m.Velocity.Y, m.Tuning.Gravity, 1.15f, false, StepUp);
    }
}
