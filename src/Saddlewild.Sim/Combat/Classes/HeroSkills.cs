using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Actors;

/// <summary>What each class's skills do when they go off, and the flight of everything a hero shoots.
/// Runs inside the hero's own step, so a distant player's shots meet creatures where that player saw them.</summary>
public sealed partial class HeroSystem
{
    public const float RainReach = 6.5f, HawkBonus = 1.25f, AmbushBonus = 1.5f, BehindBonus = 1.2f, SoakedBonus = 1.3f;
    const float LongshotFar = 22, ArcJump = 6.5f, ArcFade = 0.85f; const int ArcMost = 5;

    /// <summary>The moment an action lands. Called once for each of its hits.</summary>
    void Perform(SimContext ctx, Hero h, ActionDef def)
    {
        var gain = Gain(h, def);
        switch (def.Id.Value)
        {
            case "skill.rally":
                Wave(ctx, h.Feet, 5, def);
                foreach (var a in ctx.Actors)
                    if (a is Hero { Alive: true } o && Vector3.Distance(o.Feet, h.Feet) <= def.Range)
                    { o.RallyLeft = MathF.Max(o.RallyLeft, 6 * (1 + gain.Time)); o.HealLeft = 3 * (1 + gain.Time); Heal(ctx, o, o.MaxHealth / 10, "rally"); if ((o.Riding ?? o.Companion) is { } pal) pal.Meter = 1; }
                return;
            case "skill.quake": Wave(ctx, h.Feet + h.Forward, def.Range * (1 + gain.Reach), def); break;
            case "skill.backspring": Backspring(h); break;
            case "skill.hawkeye": h.HawkLeft = 8 * (1 + gain.Time); Wave(ctx, h.Feet, 2.5f, def); return;
            case "skill.thunderstep": Thunderstep(ctx, h, def); return;
            case "skill.arc": Arc(ctx, h, def); return;
            case "skill.downburst": Downburst(ctx, h, def); return;
            case "skill.mending_rain": h.RainLeft = 6 * (1 + Path(h, "path.rainkeeper").Time); Wave(ctx, h.Feet, RainReachOf(h), def); return;
            case "skill.smoke_fold": SmokeFold(ctx, h, def); return;
        }
        var source = def.Id.Value.StartsWith("skill.", StringComparison.Ordinal) ? DamageSource.ClassSkill : DamageSource.Basic;
        if (def.Shot is { } shot) { Loose(ctx, h, def, shot, source); return; }
        float scale = 1; if (h.Riding is { } ride) scale += MathF.Min(1, Angles.Flat(ride.Velocity).Length() / 13) * 0.5f;     // riding past makes a swing heavier
        if (def.Id.Value is "attack.mace.3" or "skill.quake" && Path(h, "path.rockbreaker").Power is > 0 and var crack)
        { var ahead = h.Feet + h.Forward * (def.Range + 1.4f); Wave(ctx, ahead, _crack.Range, _crack); Strike(ctx, h, _crack, ahead, h.Yaw, _crack.Range, crack, source); }
        if (Strike(ctx, h, def, h.Feet, h.Yaw, def.Range * (1 + gain.Reach), scale, source) > 0 && def.Id.Value == "skill.finish") h.Cooldowns[3] = MathF.Min(h.Cooldowns[3], 2);
    }

    static void Wave(SimContext ctx, in Vector3 at, float radius, ActionDef def) => ctx.Events.Add(new Shockwave(ctx.Tick, at, radius, def.Id.Value));
    static Vector3 Wish(Hero h, in Vector3 otherwise) => Angles.FlatUnit(new(h.Input.Move.X, 0, h.Input.Move.Y), otherwise);

    // ---- Fletcher ----

    static void Backspring(Hero h)
    {
        h.SafeLeft = 0.4f; if (h.Seat == 1) return;                              // a passenger is not the one to move the mount
        h.Rush = -h.Forward * (h.Riding is null ? 13.5f : 12); h.RushLeft = 0.42f;
        if (h.Riding is { } m) m.Velocity.Y = 6; else h.Velocity.Y = 5.2f;
    }

    // ---- Stormhand ----

    void Thunderstep(SimContext ctx, Hero h, ActionDef def)
    {
        Actor body = (Actor?)h.Riding ?? h; var way = Wish(h, body.Forward); var from = body.Feet; var at = from; float far = h.Seat == 1 ? 0 : h.Riding is null ? 7.5f : 11;
        for (float went = 0; went < far; went += 0.5f)
        {
            var step = ctx.World.Move(at, body.HalfWidth, body.Height, way * 0.5f, 1.05f); if (step.HitWall) break;
            at = step.Feet;
        }
        body.Feet = at; h.Feet = at; h.SafeLeft = 0.35f; if (h is { Seat: 0, Riding: { } m }) m.Yaw = Angles.Of(way); else h.Yaw = Angles.Of(way);
        ctx.Events.Add(new Blinked(ctx.Tick, h.Id, from, at)); Wave(ctx, from, def.Range, def);
        Strike(ctx, h, def, from, h.Yaw, def.Range, 1, DamageSource.ClassSkill);
    }

    readonly List<Enemy> _chain = [];
    void Arc(SimContext ctx, Hero h, ActionDef def)
    {
        _chain.Clear(); var at = Muzzle(h); var next = ctx.Find(h.Focus) as Enemy; var gain = Gain(h, def); float power = h.HitPower(DamageSource.ClassSkill) * def.Power * (1 + gain.Power);
        if (next is not { Alive: true } || Vector3.Distance(next.Feet, h.Feet) > def.Range + 3) { ctx.Events.Add(new Arced(ctx.Tick, h.Id, at, at + h.Forward * 6)); return; }
        while (next is not null)
        {
            _chain.Add(next); var to = next.Centre; ctx.Events.Add(new Arced(ctx.Tick, h.Id, at, to));
            _combat.Resolve(ctx, new(h.Id, next.Id, ctx.NewHit(), ctx.Tick, power * Soaked(ctx, next), DamageSource.ClassSkill, Angles.FlatUnit(to - at, h.Forward), def.Knock, def.Launch, def.Stagger));
            power *= ArcFade; at = to; next = null; if (_chain.Count >= ArcMost + (Path(h, "path.thunderhead").Power > 0 ? 2 : 0)) break;
            float near = ArcJump * (1 + gain.Reach);
            foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && !_chain.Contains(e) && Vector3.Distance(e.Centre, at) - e.HalfWidth is var d && d < near) { near = d; next = e; }
        }
    }
    /// <summary>What a landed bolt does for those with a specialisation: a Thunderhead's jumps on, a Rainkeeper's mends.</summary>
    void BoltLanded(SimContext ctx, Hero h, Projectile p, Enemy struck)
    {
        if (Path(h, "path.rainkeeper").Power is > 0 and var mend) foreach (var a in ctx.Actors) if (a is Hero o && Vector3.Distance(o.Feet, h.Feet) < RainReachOf(h)) Heal(ctx, o, (int)(o.MaxHealth * mend), "rain");
        if (Path(h, "path.thunderhead").Power is not (> 0 and var share)) return;
        Enemy? next = null; float near = ArcJump; foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && e != struck && Vector3.Distance(e.Centre, struck.Centre) - e.HalfWidth is var d && d < near) (near, next) = (d, e);
        if (next is null) return; ctx.Events.Add(new Arced(ctx.Tick, h.Id, struck.Centre, next.Centre));
        _combat.Resolve(ctx, new(h.Id, next.Id, ctx.NewHit(), ctx.Tick, p.Power * share * Soaked(ctx, next), p.Source, Angles.FlatUnit(next.Feet - struck.Feet, h.Forward), p.Knock, 0, p.Stagger));
    }
    static float Soaked(SimContext ctx, Enemy e) => e.SoakedUntil > ctx.Tick ? SoakedBonus : 1;

    void Downburst(SimContext ctx, Hero h, ActionDef def)
    {
        float radius = 4.2f * (1 + Gain(h, def).Reach); Vector3 at;
        if (ctx.Find(h.Focus) is Enemy { Alive: true } e && Vector3.Distance(e.Feet, h.Feet) < def.Range + 4) at = e.Feet;
        else { at = h.Feet + h.Forward * 7; if (ctx.World.Raycast(at + new Vector3(0, 4, 0), -Vector3.UnitY, 12, out var ground)) at = ground.Point; }
        Wave(ctx, at, radius, def); Strike(ctx, h, def, at, h.Yaw, radius, 1, DamageSource.ClassSkill);
    }

    /// <summary>How far this hero's rain falls.</summary>
    public static float RainReachOf(Hero h) => RainReach * (1 + Path(h, "path.rainkeeper").Reach);
    void Rain(SimContext ctx, Hero h)
    {
        float more = 1 + (h.Skills?.Gain("skill.mending_rain").Power ?? 0);
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            var a = ctx.Actors[i]; if (!a.Alive || Vector3.Distance(a.Feet, h.Feet) > RainReachOf(h)) continue;
            if (a is Hero friend) Heal(ctx, friend, (int)(friend.MaxHealth / 32f * more), "rain"); else if (a is Enemy e) e.SoakedUntil = ctx.Tick + 60;
        }
    }

    // ---- Slipknife ----

    static void SmokeFold(SimContext ctx, Hero h, ActionDef def)
    {
        Wave(ctx, h.Feet, 2.5f, def); h.HiddenLeft = 2.4f * (1 + Gain(h, def).Time); h.SafeLeft = 0.45f; if (h.Riding is not null) return;
        h.Rush = Wish(h, -h.Forward) * 15; h.RushLeft = 0.24f; h.Yaw = Angles.Of(h.Rush);
    }

    /// <summary>Set off as the wind-up ends: through the target and out behind it.</summary>
    void SlipThrough(SimContext ctx, Hero h, ActionDef def)
    {
        float far = def.Range; var way = h.Forward;
        // On foot the player's own screen settled the way and the distance as the skill began, so a poor connection cannot change where the dash ends.
        if (h.Riding is null) { if (h.LungeGap >= 0) far = MathF.Min(def.Range, h.LungeGap + 2 * (ctx.Find(h.Focus)?.HalfWidth ?? 0.5f) + h.HalfWidth + 1.95f); }
        else if (ctx.Find(h.Focus) is Enemy { Alive: true } e) { var to = Angles.Flat(e.Feet - h.Feet); way = Angles.FlatUnit(to, way); far = MathF.Min(def.Range, to.Length() + e.HalfWidth + 1.4f); }
        h.Yaw = Angles.Of(way); h.Rush = way * (far / def.Active); h.RushLeft = def.Active; h.SafeLeft = def.Active + 0.12f; h.Action.HitIds?.Clear(); if (h is { Seat: 0, Riding: { } m }) m.Yaw = h.Yaw;
    }

    /// <summary>Every tick of the dash: whoever it passes is cut once.</summary>
    void SlipCut(SimContext ctx, Hero h, ActionDef def)
    {
        var hit = h.Action.HitIds ??= []; float scale = Ambush(h, false);
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Enemy { Alive: true } e || hit.Contains(e.Id) || !CombatResolver.InArc(h.Feet, h.Yaw, h.Height, e, 1.3f, 360)) continue;
            hit.Add(e.Id); if (scale > 1) h.HiddenLeft = 0;
            var cut = _combat.Resolve(ctx, new(h.Id, e.Id, ctx.NewHit(), ctx.Tick, h.HitPower(DamageSource.ClassSkill) * def.Power * scale * (1 + Gain(h, def).Power), scale > 1 ? DamageSource.Ambush : DamageSource.ClassSkill, h.Forward, def.Knock, def.Launch, def.Stagger));
            Danced(h); if (cut.Killed && scale > 1) Vanish(h);
        }
    }

    /// <summary>The first blow out of the smoke is a heavy one, and gives the hero away.</summary>
    static float Ambush(Hero h, bool spend = true) { if (h.HiddenLeft <= 0) return 1; if (spend) h.HiddenLeft = 0; return AmbushBonus * (1 + Path(h, "path.shade").Power); }
    /// <summary>A Shade who fells something from the smoke is hidden again.</summary>
    static void Vanish(Hero h) { if (Path(h, "path.shade").Time is > 0 and var share) h.HiddenLeft = 2.4f * share; }
    /// <summary>Each creature a Dancer strikes brings their skills back sooner.</summary>
    static void Danced(Hero h) { if (Path(h, "path.dancer").Cooldown is > 0 and var share) for (int i = 0; i < 4; i++) h.Cooldowns[i] *= 1 - share; }

    // ---- shots ----

    static Vector3 Muzzle(Hero h) => h.Feet + new Vector3(0, h.Height * 0.62f + (h.Riding is null ? 0 : 1.05f), 0) + h.Forward * 0.45f;

    readonly List<(float Score, Enemy Foe)> _marks = [];
    void Loose(SimContext ctx, Hero h, ActionDef def, ShotDef s, DamageSource source)
    {
        var from = Muzzle(h); bool hawk = h.HawkLeft > 0; float speed = s.Speed * (hawk ? 1.35f : 1), range = def.Range * (hawk ? 1.3f : 1), scale = Ambush(h); var gain = Gain(h, def);
        _marks.Clear(); if (ctx.Find(h.Focus) is Enemy { Alive: true } first) _marks.Add((-1, first));
        if (s.Count > 1)
            foreach (var a in ctx.Actors)
                if (a is Enemy { Alive: true } e && e.Id != h.Focus && Angles.Flat(e.Feet - h.Feet) is var to && to.Length() < range && MathF.Abs(Angles.Wrap(Angles.Of(to) - h.Yaw)) < s.SpreadDegrees * MathF.PI / 360 + 0.1f) _marks.Add((to.Length(), e));
        _marks.Sort(static (x, y) => x.Score != y.Score ? x.Score.CompareTo(y.Score) : x.Foe.Id.Value.CompareTo(y.Foe.Id.Value));
        for (int i = 0; i < s.Count; i++)
        {   // one each for whoever is in front, and the rest spread out
            var mark = i < _marks.Count ? _marks[i].Foe : null; Vector3 way;
            if (mark is not null)
            {
                var to = mark.Centre - from; float time = MathF.Min(1.2f, to.Length() / speed); to += Angles.Flat(mark.Velocity) * (time * 0.8f); time = MathF.Max(0.02f, to.Length() / speed);
                way = to / time + new Vector3(0, s.Fall * time / 2, 0);
            }
            else
            {
                float off = s.Count == 1 ? 0 : (i / (s.Count - 1f) - 0.5f) * s.SpreadDegrees * MathF.PI / 180; if (s.SpreadDegrees >= 359) off = i * MathF.Tau / s.Count;
                way = Angles.Forward(h.Yaw + off) * speed + new Vector3(0, s.Fall * 0.12f, 0);
            }
            ctx.Projectiles.Add(new()
            {
                Id = ctx.NewId(), From = h.Id, ByHero = true, Kind = s.Kind, At = from, Previous = from, Velocity = way, Radius = s.Radius, Life = range / speed, Fall = s.Fall, Seek = s.Seek, Mark = mark?.Id ?? EntityId.None,
                Power = h.HitPower(source) * def.Power * scale * (1 + gain.Power), Knock = def.Knock, Launch = def.Launch, Stagger = def.Stagger, Burst = s.Burst, Pin = s.Pin * (1 + gain.Time), Through = s.Through + (hawk ? 1 : 0), Source = scale > 1 ? DamageSource.Ambush : source,
            });
        }
        ctx.Events.Add(new ShotLoosed(ctx.Tick, h.Id, s.Kind, from, Angles.Forward(h.Yaw)));
    }

    void FlyShots(SimContext ctx, Hero h)
    {
        for (int i = ctx.Projectiles.Count - 1; i >= 0; i--) if (ctx.Projectiles[i] is { ByHero: true } p && p.From == h.Id && Fly(ctx, h, p)) ctx.Projectiles.RemoveAt(i);
    }

    bool Fly(SimContext ctx, Hero h, Projectile p)
    {
        p.Previous = p.At; p.Life -= Dt;
        if (p.Seek > 0 && ctx.Find(p.Mark) is { Alive: true } mark)
        {
            float speed = p.Velocity.Length(); var want = Vector3.Normalize(mark.Centre - p.At + new Vector3(0, 0.001f, 0)) * speed;
            var turned = Angles.Approach(p.Velocity, want, speed * p.Seek * Dt); if (turned.LengthSquared() > 1) p.Velocity = Vector3.Normalize(turned) * speed;
        }
        p.Velocity.Y -= p.Fall * Dt; var step = p.Velocity * Dt; float far = step.Length(); bool ground = ctx.World.Raycast(p.At, step, far, out var wall); if (ground) far = wall.Distance;
        while (true)
        {
            Enemy? foe = null; float best = float.MaxValue;
            foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && p.Struck?.Contains(e.Id) != true && Meets(p, step, far, e, out float t) && t < best) { best = t; foe = e; }
            if (foe is null) break;
            (p.Struck ??= []).Add(foe.Id); var at = p.At + step * best; float far0 = Path(h, "path.longshot").Power * MathF.Min(1, Angles.Flat(foe.Feet - h.Feet).Length() / LongshotFar);
            var result = _combat.Resolve(ctx, new(h.Id, foe.Id, ctx.NewHit(), ctx.Tick, p.Power * (1 + far0) * (p.Kind is "bolt" or "bolt.rain" ? Soaked(ctx, foe) : 1), p.Source, Angles.FlatUnit(p.Velocity, h.Forward), p.Knock, p.Launch, p.Stagger));
            Danced(h); if (result.Killed && p.Source == DamageSource.Ambush) Vanish(h); if (p.Kind.StartsWith("bolt", StringComparison.Ordinal)) BoltLanded(ctx, h, p, foe);
            if (p.Pin > 0 && !result.Killed && foe.Alive) foe.PinnedUntil = ctx.Tick + (uint)(p.Pin * SimConst.TicksPerSecond * (foe.Kind.Rank switch { EnemyRank.Normal => 1, EnemyRank.Elite => 0.5f, _ => 0.25f }));
            if (p.Through-- > 0) { p.Power *= 0.8f; continue; }
            End(ctx, h, p, at, foe); return true;
        }
        if (ground) { End(ctx, h, p, wall.Point, null); return true; }
        p.At += step; if (p.Life > 0) return false;
        End(ctx, h, p, p.At, null); return true;
    }

    /// <summary>Does this tick's flight pass through the creature, and how far along?</summary>
    static bool Meets(Projectile p, in Vector3 step, float far, Enemy e, out float t)
    {
        var to = e.Centre - p.At; float l = step.LengthSquared(); t = l < 1e-8f ? 0 : Math.Clamp(Vector3.Dot(to, step) / l, 0, far / MathF.Sqrt(l)); var d = p.At + step * t - e.Centre; float w = e.HalfWidth + p.Radius;
        return MathF.Abs(d.X) <= w && MathF.Abs(d.Z) <= w && MathF.Abs(d.Y) <= e.Height / 2 + p.Radius;
    }

    void End(SimContext ctx, Hero h, Projectile p, in Vector3 at, Enemy? struck)
    {
        ctx.Events.Add(new ShotEnded(ctx.Tick, h.Id, p.Id, p.Kind, at, struck?.Id ?? EntityId.None)); if (p.Burst <= 0) return;
        for (int i = 0; i < ctx.Actors.Count; i++)
            if (ctx.Actors[i] is Enemy { Alive: true } e && e != struck && Vector3.Distance(e.Centre, at) - e.HalfWidth < p.Burst)
                _combat.Resolve(ctx, new(h.Id, e.Id, ctx.NewHit(), ctx.Tick, p.Power * 0.6f * Soaked(ctx, e), p.Source, Angles.FlatUnit(e.Feet - at, h.Forward), p.Knock, p.Launch, p.Stagger));
    }

    /// <summary>For shots and spells: whoever is nearest the middle of the player's view, or right beside them. Nobody behind a hill.</summary>
    public static Enemy? InSight(SimContext ctx, Hero h, float range)
    {
        Enemy? best = null; float score = float.MaxValue; var eye = h.Feet + new Vector3(0, h.Riding is null ? 1.3f : 2.4f, 0);
        foreach (var a in ctx.Actors)
        {
            if (a is not Enemy { Alive: true, Buried: false } e || MathF.Abs(e.Feet.Y - h.Feet.Y) > 14) continue;
            var to = Angles.Flat(e.Feet - h.Feet); float gap = to.Length() - e.HalfWidth; if (gap > range) continue;
            float off = MathF.Abs(Angles.Wrap(Angles.Of(to) - h.AimYaw)); if (off > (gap < 5 ? 2.2f : 0.75f)) continue;
            float s = gap * 0.5f + off * 12; if (s >= score) continue;
            var look = e.Centre - eye; if (gap > 3 && ctx.World.Raycast(eye, look, look.Length() - 0.6f, out _)) continue;
            score = s; best = e;
        }
        return best;
    }
}
