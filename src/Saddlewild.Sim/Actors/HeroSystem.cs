using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Actors;

/// <summary>Turns one player's buttons into movement, attacks and skills, on foot and in the saddle.</summary>
public sealed partial class HeroSystem : ISimSystem
{
    const float Dt = SimConst.Dt, StepUp = 0.55f;
    readonly CombatResolver _combat; readonly HeroTuning _t; readonly Dictionary<ContentId, ClassKit> _kits; readonly ActionDef _leap, _crack; readonly MountKits _mounts;

    public HeroSystem(IContentDb content, CombatResolver combat, MountKits mounts, string tuning = "tuning.hero")
    {
        _combat = combat; _mounts = mounts; _t = content.Get<HeroTuning>(new(tuning));
        _kits = content.All<Items.WeaponFrameDef>().ToDictionary(f => f.Path, f => ClassKit.Load(content, f)); _leap = content.Get<ActionDef>(new("skill.leap_off")); _crack = content.Get<ActionDef>(new("skill.crack"));
    }
    /// <summary>What this hero fights with, by the weapon in their hand.</summary>
    public ClassKit Kit(Hero h) => _kits[h.Weapon.Path];
    /// <summary>The four skills are the same with either weapon.</summary>
    public ActionDef[] SkillsOf(HeroClass c) => _kits.Values.First(k => k.Class == c).Skills;

    public void Step(SimContext ctx)
    {
        Progression.SkillOrders.Step(ctx);
        foreach (var (h, c) in ctx.Commands) if (c is Unstick && h.Alive) Rescue(ctx, h, "stuck", h.Campfire); else if (c is SetDifficulty d && Enum.IsDefined(d.To)) h.Difficulty = d.To;
        for (int i = 0; i < ctx.Actors.Count; i++) if (ctx.Actors[i] is Hero h) { ctx.Lag?.Enter(ctx, h); StepHero(ctx, h); ctx.Lag?.Leave(ctx, h); }
        for (int i = ctx.Projectiles.Count - 1; i >= 0; i--) if (ctx.Projectiles[i] is { ByHero: true } p && ctx.Find(p.From) is null) ctx.Projectiles.RemoveAt(i);      // the shooter has left
    }

    void StepHero(SimContext ctx, Hero h)
    {
        var held = h.Input.Held; var pressed = held & ~h.Previous; h.Previous = held;
        h.AimYaw = h.Input.AimYaw; h.Interact = h.Alive && (pressed & Buttons.Interact) != 0; h.Swap = (sbyte)((pressed & Buttons.SwapNext) != 0 ? 1 : (pressed & Buttons.SwapPrev) != 0 ? -1 : 0);
        Tick(ref h.BufferLeft); Tick(ref h.DodgeWait); Tick(ref h.RallyLeft); Tick(ref h.StaggerLeft); Tick(ref h.SafeLeft); Tick(ref h.WantsMount); Tick(ref h.ComboLeft); Tick(ref h.HiddenLeft); Tick(ref h.HawkLeft); Tick(ref h.RainLeft);
        if (h.RushLeft > 0 && (h.RushLeft -= Dt) <= 0) { h.RushLeft = 0; if (h.Riding is null) h.Velocity = Angles.Flat(h.Velocity) * 0.15f + new Vector3(0, h.Velocity.Y, 0); }
        for (int i = 0; i < 4; i++) Tick(ref h.Cooldowns[i]);
        h.SinceHurt += Dt;
        if (h.ComboLeft <= 0) h.Combo = 0;
        if (h.HealLeft > 0) { h.HealLeft -= Dt; if (ctx.Tick % 30 == 0) Heal(ctx, h, h.MaxHealth / 25, "rally"); }
        else if (h.SinceHurt > 7 && h.Health > 0 && h.Health < h.MaxHealth && ctx.Tick % 30 == 0) h.Health = Math.Min(h.MaxHealth, h.Health + Math.Max(1, h.MaxHealth / 40));

        FlyShots(ctx, h); if (h.RainLeft > 0 && ctx.Tick % 30 == 0) Rain(ctx, h);
        if (!h.Alive) { Defeated(ctx, h); return; }
        const Buttons acts = Buttons.Jump | Buttons.Attack | Buttons.Skill1 | Buttons.Skill2 | Buttons.Skill3 | Buttons.Skill4 | Buttons.Dodge | Buttons.AltSkill;
        if ((pressed & acts) != 0) { h.Buffered = pressed & acts; h.BufferLeft = _t.BufferSeconds; }
        if (h.BufferLeft <= 0) h.Buffered = 0;
        if ((pressed & Buttons.Whistle) != 0) Whistle(ctx, h);
        if ((pressed & Buttons.Potion) != 0) Drink(ctx, h);

        if (h.Riding is null) OnFoot(ctx, h, held); else Mounted(ctx, h);
        RunAction(ctx, h, held);
        if (h.Feet.Y < -20 || !float.IsFinite(h.Feet.X + h.Feet.Y + h.Feet.Z)) Rescue(ctx, h, "fell out of the world", h.LastSafe);
        else if (!World.FarLand.InWorld(h.Feet)) Rescue(ctx, h, "went beyond the sea", World.FarLand.InWorld(h.LastSafe) ? h.LastSafe : h.Campfire);
    }

    static void Tick(ref float t) { if (t > 0) t = MathF.Max(0, t - Dt); }
    bool Take(Hero h, Buttons b) { if ((h.Buffered & b) == 0) return false; h.Buffered = 0; h.BufferLeft = 0; return true; }

    // ---- on foot ----

    void OnFoot(SimContext ctx, Hero h, Buttons held)
    {
        var wish = new Vector3(h.Input.Move.X, 0, h.Input.Move.Y); if (wish.LengthSquared() > 1) wish = Vector3.Normalize(wish);
        if (Travel(ctx, h, wish)) return;
        bool busy = h.Action.Running, free = h.StaggerLeft <= 0;
        if (free && h.DodgeWait <= 0 && h.DodgeLeft <= 0 && !h.Leaping && Take(h, Buttons.Dodge))
        {
            h.Action = default; h.RushLeft = 0; h.DodgeLeft = _t.DodgeSeconds; h.DodgeWait = _t.DodgeSeconds + _t.DodgeCooldown; h.SafeLeft = _t.DodgeSafeSeconds;
            h.DodgeDirection = Angles.FlatUnit(wish, -h.Forward); if (wish.LengthSquared() > 0.01f) h.Yaw = Angles.Of(h.DodgeDirection);
            ctx.Events.Add(new Dodged(ctx.Tick, h.Id)); busy = false;
        }
        if (free && h.DodgeLeft <= 0 && !h.Leaping) StartActions(ctx, h);
        busy = h.Action.Running;

        var flat = Angles.Flat(h.Velocity);
        if (h.DodgeLeft > 0)
        {
            h.DodgeLeft -= Dt; float k = h.DodgeLeft / _t.DodgeSeconds;
            flat = h.DodgeDirection * (3.5f + (_t.DodgeSpeed - 3.5f) * k);
        }
        else if (h.RushLeft > 0) flat = h.Rush;
        else if (h.StaggerLeft > 0) flat = Angles.Approach(flat, Vector3.Zero, 22 * Dt);
        else
        {
            float run = h.InWater ? _t.SwimSpeed * (1 + Path(h, "adventure.swimming").Power) : MountRules.OnFootSpeed;
            if ((held & Buttons.Walk) != 0) run *= 0.4f;
            if (busy) run *= MathF.Min(1, h.Action.Def!.Move * (1 + h.Gear.Handling));
            flat = Angles.Approach(flat, wish * run, (h.Grounded || h.InWater ? _t.Acceleration : _t.AirAcceleration * (h.Leaping ? 0.7f : 1)) * Dt);
            // The lunge replaces walking during the wind-up, then stops short, so it can never add up.
            if (busy && h.Action.Def!.Lunge > 0) flat = h.Action.Phase == ActionPhase.Windup ? LungeStep(h) : Angles.Approach(Angles.Flat(h.Velocity), wish * run, 130 * Dt);
            if (h.Bracing && Nearest(ctx, h, 9, h.Yaw, 1.8f) is { } threat) h.Yaw = Angles.Towards(h.Yaw, Angles.Of(threat.Feet - h.Feet), 6 * Dt);
            if (!busy && wish.LengthSquared() > 0.01f) h.Yaw = Angles.Wrap(h.Yaw + Angles.Wrap(Angles.Of(wish) - h.Yaw) * (1 - MathF.Exp(-_t.TurnRate * Dt)));
        }

        h.Coyote = h.Grounded ? _t.CoyoteSeconds : h.Coyote - Dt;
        float vy = h.Velocity.Y;
        bool canJump = (h.Coyote > 0 || h.InWater) && free && h.DodgeLeft <= 0 && !h.Leaping && (!busy || h.Action.Phase == ActionPhase.Recovery);
        bool jumped = false;
        if (canJump && Take(h, Buttons.Jump)) { vy = _t.JumpSpeed; h.Coyote = 0; h.Action = default; h.JumpHeld = jumped = true; ctx.Events.Add(new Jumped(ctx.Tick, h.Id)); }
        if (h.JumpHeld && (held & Buttons.Jump) == 0) { h.JumpHeld = false; if (vy > 3.5f) vy = 3.5f; }
        MoveBody(ctx, h, flat, vy, _t.Gravity, _t.FallScale, jumped || h.Leaping && vy > 0, StepUp);          // a leap ends in the water it falls into
        PushOut(ctx, h);
        if (h.Leaping)
        {
            if ((h.Buffered & Buttons.Attack) != 0 && h.Velocity.Y < 5) { h.Velocity.Y = MathF.Min(h.Velocity.Y, -14); }
            if (Nearest(ctx, h, 7, h.Yaw, 1.2f) is { } mark && h.Velocity.Y < 4)
            {   // bend the fall a little towards a target already in front
                var to = Angles.Flat(mark.Feet - h.Feet); var v = Angles.Flat(h.Velocity); float speed = v.Length();
                if (to.Length() > 0.5f && speed > 1) { v = Angles.Approach(v, Vector3.Normalize(to) * speed, 22 * Dt); h.Velocity = v with { Y = h.Velocity.Y }; }
            }
            if (h.Grounded || h.InWater) LeapLands(ctx, h);
        }
        if (h.Grounded && !h.InWater && ctx.Tick % 30 == 0) h.LastSafe = h.Feet;
    }

    /// <summary>Shared by heroes and mounts: gravity, floating, stairs up and down, landing.</summary>
    internal static void MoveBody(SimContext ctx, Actor a, Vector3 flat, float vy, float gravity, float fallScale, bool leaving, float stepUp)
    {
        var world = ctx.World; bool was = a.Grounded;
        float floatLine = world.WaterLevel - (a is Mount { Kind.Draught: > 0 and var sits } ? sits : a.Height * 0.62f);
        bool swim = a.Feet.Y < floatLine + 0.05f && !leaving;
        if (swim) { vy = Math.Clamp((floatLine - a.Feet.Y) * 6, -3, 3); }
        else vy = MathF.Max(-38, vy - gravity * (vy < 0 ? fallScale : 1) * Dt);
        var move = world.Move(a.Feet, a.HalfWidth, a.Height, new Vector3(flat.X, vy, flat.Z) * Dt, was || swim ? stepUp : 0.3f);
        bool grounded = move.Grounded;
        if (was && !grounded && !leaving && vy <= 0 && !swim)
        {   // keep to the ground when walking down steps
            var down = world.Move(move.Feet, a.HalfWidth, a.Height, new(0, -stepUp - 0.05f, 0), 0);
            if (down.Grounded) { move = move with { Feet = down.Feet }; grounded = true; }
        }
        float landing = -vy;
        a.Feet = move.Feet;
        if (move.HitWall && flat.LengthSquared() > 1 && a.Grounded && SlipPast(world, a, ref flat)) { }
        else if (move.HitWall)
        {
            if (move.WallNormal.X != 0) flat.X = 0; else flat.Z = 0;
        }
        if (move.HitCeiling && vy > 0) vy = 0;
        a.InWater = swim; a.Grounded = grounded; if (grounded) vy = 0;
        a.Velocity = new(flat.X, vy, flat.Z);
        if (grounded && !was && landing > 4) ctx.Events.Add(new Landed(ctx.Tick, a.Id, landing));
    }

    /// <summary>Nobody stands inside a creature wider than a metre.</summary>
    internal static void PushOut(SimContext ctx, Actor a)
    {
        foreach (var o in ctx.Actors)
        {
            if (o is not Enemy { Alive: true, Buried: false, HalfWidth: > 1 } big || a.Feet.Y > big.Feet.Y + big.Height || a.Feet.Y + a.Height < big.Feet.Y) continue;
            var d = Angles.Flat(a.Feet - big.Feet); d -= big.Forward * Math.Clamp(Vector3.Dot(d, big.Forward), -big.Kind.HalfLength, big.Kind.HalfLength); float deep = big.HalfWidth + a.HalfWidth * 0.8f - d.Length(); if (deep <= 0) continue;
            a.Feet = ctx.World.Move(a.Feet, a.HalfWidth, a.Height, Angles.FlatUnit(d, -big.Forward) * MathF.Min(deep, 9 * Dt), StepUp).Feet;
        }
    }

    /// <summary>A tree trunk or post in the way should be brushed past, not run into. If there is room just to one side, slides there.</summary>
    static bool SlipPast(World.IVoxelWorld land, Actor a, ref Vector3 flat)
    {
        if (land is not World.VoxelWorld w) return false;
        float speed = flat.Length(); var ahead = flat / speed; var side = new Vector3(-ahead.Z, 0, ahead.X);
        for (float off = 0.2f; off < a.HalfWidth + 0.95f; off += 0.2f)
            for (int s = -1; s <= 1; s += 2)
            {
                var to = a.Feet + side * (off * s) + new Vector3(0, 0.02f, 0);
                if (w.Overlaps(to, a.HalfWidth, a.Height) || w.Overlaps(to + ahead * 0.6f, a.HalfWidth, a.Height)) continue;
                float step = MathF.Min(off, MathF.Max(3, speed * 0.75f) * Dt);
                a.Feet = w.Move(a.Feet, a.HalfWidth, a.Height, side * (step * s), 0.55f).Feet; flat *= 0.96f; return true;
            }
        return false;
    }

    /// <summary>The length is settled when the attack starts, so it does not matter what becomes of the target meanwhile.</summary>
    static Vector3 LungeStep(Hero h)
    {
        var def = h.Action.Def!; float reach = def.Lunge / def.Windup;
        if (h.LungeGap >= 0) { reach = Math.Clamp(h.LungeGap / def.Windup, 0, reach * 2.1f); h.LungeGap -= reach * Dt; }
        return h.Forward * reach;
    }

    // ---- riding ----

    void Mounted(SimContext ctx, Hero h)
    {
        var m = h.Riding!; h.Climbing = h.Gliding = false; h.Arms = 1;
        h.Grounded = m.Grounded; h.Velocity = m.Velocity; h.InWater = false; h.DodgeLeft = 0; if (h.Seat == 1) h.Feet = m.Feet;
        if (h.StaggerLeft <= 0) StartActions(ctx, h);
        if (h.Riding is null) return;
        if (Take(h, Buttons.Dodge) && h.Seat == 0) _mounts.Of(m).Skill(ctx, m, h);
    }

    void LeapOff(SimContext ctx, Hero h)
    {
        var m = h.Riding!; bool deep = PondbackKit.Under(ctx, m); if (h.Seat == 0) { _mounts.Of(m).Stop(m); m.RunOn = deep ? 0 : 0.8f; }
        var v = Angles.Flat(m.Velocity); SecondSeat.GetOff(h);
        if (deep) { h.Place(m.Feet + new Vector3(0, 0.6f, 0), m.Yaw); h.Velocity = new(v.X * 0.5f, 3, v.Z * 0.5f); h.Grounded = false; h.Action = default; h.WantsMount = h.RushLeft = 0; return; }          // under water you just let go, and float up
        h.Feet = m.Feet + new Vector3(0, 1.0f, 0);
        if (Overlaps(ctx, h)) h.Feet = m.Feet;
        float speed = v.Length(); h.Yaw = m.Yaw; h.LeapPower = speed;
        var push = speed < 2 ? h.Forward * 3.5f : v * 0.72f;
        h.Velocity = new(push.X, 9.2f, push.Z); h.Grounded = false; h.Leaping = true; h.Action = default; h.SafeLeft = 0.3f; h.WantsMount = 0; h.RushLeft = 0;
        ctx.Events.Add(new LeaptOff(ctx.Tick, h.Id, h.Velocity));
    }
    static bool Overlaps(SimContext ctx, Actor a) => ctx.World is World.VoxelWorld w && w.Overlaps(a.Feet, a.HalfWidth, a.Height);

    void LeapLands(SimContext ctx, Hero h)
    {
        h.Leaping = false; h.JumpHeld = false;
        float scale = 1 + MathF.Min(1.3f, h.LeapPower / 23f * 1.3f); int practised = MountCare.Rank(h, "riding.leap_off"); scale *= 1 + MountCare.LeapMore * practised;
        Begin(ctx, h, _leap); h.Buffered = 0;
        h.Velocity = Angles.Flat(h.Velocity) * 0.25f;
        float radius = _leap.Range + h.LeapPower * 0.05f + MountCare.LeapWider * practised;
        ctx.Events.Add(new Shockwave(ctx.Tick, h.Feet, radius, "skill.leap_off"));
        Strike(ctx, h, _leap, h.Feet, h.Yaw, radius, scale, DamageSource.LeapOff);
        h.Action.Struck = 99;
    }

    void Whistle(SimContext ctx, Hero h)
    {
        if (h.Riding is not null) { StepDown(ctx, h); return; }
        var m = h.Companion;
        ctx.Events.Add(new MountCalled(ctx.Tick, h.Id, m is not null));
        if (m is null) return;
        if (m.State == MountState.Retreated) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "your mount is resting")); return; }
        h.WantsMount = 6; m.State = MountState.Returning; m.RunOn = 0;
        var gap = Angles.Flat(m.Feet - h.Feet);
        if (gap.Length() > 45 && !MountSystem.BringClose(ctx, m, h, 24 - 2 * MountCare.Rank(h, "riding.whistle"))) { h.WantsMount = 0; ctx.Events.Add(new Refused(ctx.Tick, h.Id, "no room for your mount here")); }
    }

    /// <summary>A plain step down when standing still; at speed the player leaps with the leap button instead.</summary>
    static void StepDown(SimContext ctx, Hero h)
    {
        var m = h.Riding!; if (m.Doing == MountDoing.Climbing) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "find a ledge first")); return; }
        if (m.Doing is MountDoing.Gliding or MountDoing.Dropping) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "land first, or leap off")); return; }
        if (Angles.Flat(m.Velocity).Length() > 4) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "slow down to step off")); return; }
        SecondSeat.SetDown(ctx, h);
    }

    // ---- actions ----

    void StartActions(SimContext ctx, Hero h)
    {
        bool riding = h.Riding is not null, busy = h.Action.Running;
        if (riding && Take(h, Buttons.Skill2)) { LeapOff(ctx, h); return; }
        if (busy && h.Action.Phase != ActionPhase.Recovery) return;
        if (h.Buffered == 0) return;
        var kit = Kit(h);
        for (int s = 0; s < 4; s++)
        {
            var button = s switch { 0 => Buttons.Skill1, 1 => riding ? Buttons.AltSkill : Buttons.Skill2, 2 => Buttons.Skill3, _ => Buttons.Skill4 };
            if ((h.Buffered & button) == 0) continue;
            var def = kit.Skills[s];
            string? no = h.Level < def.UnlockLevel ? "not learned yet" : riding && s >= MountRules.MountedClassSkills(h.SaddleStrike) ? "needs Saddle Strike" : h.Cooldowns[s] > 0 ? "not ready" : !h.Grounded && !riding && def.Id.Value == "skill.quake" ? "needs solid ground" : null;
            if (no is not null) { if (h.Cooldowns[s] is 0 or > 0.16f) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, no)); h.Buffered = 0; } return; }
            Take(h, button); h.Cooldowns[s] = def.Cooldown / (1 + h.Gear.Handling + Gain(h, def).Cooldown + (riding ? MountCare.StrikeSooner * Math.Max(0, h.SaddleStrike - 3) : 0)); Aim(ctx, h, def); Begin(ctx, h, def); return;
        }
        if (!Take(h, Buttons.Attack)) return;
        var swing = riding ? kit.Mounted : kit.Combo[h.Combo];
        Aim(ctx, h, swing); Begin(ctx, h, swing);
        h.Combo = (h.Combo + 1) % 3; h.ComboLeft = ClassKit.ComboSeconds;
    }

    /// <summary>Face the enemy the player most likely means: near, and close to where they push the stick or look.</summary>
    void Aim(SimContext ctx, Hero h, ActionDef def)
    {
        if (def.Far)
        {
            var seen = InSight(ctx, h, def.Range * (h.HawkLeft > 0 ? 1.3f : 1)); h.LungeGap = -1; h.Focus = seen?.Id ?? EntityId.None; h.Yaw = seen is null ? h.AimYaw : Angles.Of(seen.Feet - h.Feet); return;
        }
        if (h.Riding is null) { h.Focus = Nearest(ctx, h, _t.AimReach, Want(h), _t.AimCone)?.Id ?? EntityId.None; var f = h.Input.Facing ?? Face(ctx, h); (h.Yaw, h.LungeGap) = (f.Yaw, f.Gap); return; }
        var mark = Nearest(ctx, h, def.Range + 1.5f, Want(h), 1.9f); h.Focus = mark?.Id ?? EntityId.None; h.Yaw = mark is null ? h.Riding.Yaw : Angles.Of(mark.Feet - h.Feet);
    }
    Facing Face(SimContext ctx, Hero h)
    {
        float want = Want(h); if (Nearest(ctx, h, _t.AimReach, want, _t.AimCone) is not { } mark) return new(want, -1);
        var to = Angles.Flat(mark.Feet - h.Feet); return new(Angles.Of(to), MathF.Max(0, to.Length() - mark.HalfWidth - h.HalfWidth - 0.55f));      // close the gap, but never run through the target
    }
    static float Want(Hero h) { var wish = new Vector3(h.Input.Move.X, 0, h.Input.Move.Y); return wish.LengthSquared() > 0.1f ? Angles.Of(wish) : h.Riding is null ? h.AimYaw : h.Riding.Yaw; }

    /// <summary>Where an attack now would go, for a distant player to tell the host. By the time the host hears of it the creature may be dead or knocked away,
    /// and a lunge of another length would drag the player about. It gives nothing away: the rules still limit how far a lunge goes.</summary>
    internal Facing? Facing(SimContext ctx, Hero h, in InputFrame input)
    {
        if (h.Riding is not null) return null;
        (h.Input, h.AimYaw) = (input, input.AimYaw); return Face(ctx, h);
    }

    static Enemy? Nearest(SimContext ctx, Hero h, float reach, float yaw, float cone)
    {
        Enemy? best = null; float score = float.MaxValue;
        foreach (var a in ctx.Actors)
        {
            if (a is not Enemy { Alive: true, Buried: false } e || MathF.Abs(e.Feet.Y - h.Feet.Y) > 3) continue;
            var to = Angles.Flat(e.Feet - h.Feet); float gap = to.Length() - e.HalfWidth; if (gap > reach) continue;
            float off = MathF.Abs(Angles.Wrap(Angles.Of(to) - yaw)); if (off > cone && gap > 1.2f) continue;
            float s = gap + off * 1.8f; if (s < score) { score = s; best = e; }
        }
        return best;
    }

    /// <summary>What this hero's ranks add to an action. Nothing for plain attacks.</summary>
    static SkillGain Gain(Hero h, ActionDef def) => h.Skills?.Gain(def.Id.Value) ?? SkillGain.None;

    /// <summary>What a node outside the class's four skills adds: a rank bought, or the specialisation of the weapon in hand.</summary>
    static SkillGain Path(Hero h, string id) => id.StartsWith("path.", StringComparison.Ordinal) ? h.PathGain(id) : h.Skills?.Gain(id) ?? SkillGain.None;
    /// <summary>How fast an action runs: weapon cubes, and a Harrier on the move.</summary>
    public static float PaceOf(Hero h, ActionDef def) => h.Pace * (def.Shot is not null && (h.Input.Move.LengthSquared() > 0.1f || h.Riding is { } m && Angles.Flat(m.Velocity).LengthSquared() > 4) ? 1 + Path(h, "path.harrier").Cooldown : 1);

    static void Begin(SimContext ctx, Hero h, ActionDef def)
    {
        var ids = h.Action.HitIds ?? []; ids.Clear();
        h.Action = new() { Def = def, StartTick = ctx.Tick, HitIds = ids };
        ctx.Events.Add(new ActionStarted(ctx.Tick, h.Id, def.Id, def.Windup / PaceOf(h, def)));
    }

    void RunAction(SimContext ctx, Hero h, Buttons held)
    {
        if (h.Action.Def is not { } def) return;
        // Skysteel hurries whole attacks, but only the wind-up and recovery of a skill, whose active part may carry a dash.
        h.Action.Time += h.Action.Phase == ActionPhase.Active && def.Id.Value.StartsWith("skill.", StringComparison.Ordinal) ? Dt : Dt * PaceOf(h, def);
        if (def.Id.Value == "skill.brace" && h.Action.Phase == ActionPhase.Active && (held & Buttons.Skill1) == 0 && h.Action.Time > 0.35f) h.Action.Time = def.Windup + def.Active;
        if (h.Action.Phase == ActionPhase.None) { h.Action = new() { HitIds = h.Action.HitIds }; return; }
        if (def.Far && h.Action.Phase == ActionPhase.Windup && ctx.Find(h.Focus) is { Alive: true } mark) h.Yaw = Angles.Of(mark.Feet - h.Feet);      // keep the bow on a moving target
        if (h.Action.Phase != ActionPhase.Active || def.Id.Value == "skill.brace") return;
        if (def.Id.Value == "skill.slipcut") { if (h.Action.Struck == 0) { h.Action.Struck = 1; SlipThrough(ctx, h, def); } SlipCut(ctx, h, def); return; }
        int due = def.Hits == 1 ? 1 : 1 + (int)((h.Action.Time - def.Windup) / def.Active * def.Hits); due = Math.Min(due, def.Hits);
        if (h.Action.Struck >= due) return;
        h.Action.Struck = due;
        Perform(ctx, h, def);
    }

    /// <returns>How many fell.</returns>
    int Strike(SimContext ctx, Hero h, ActionDef def, Vector3 from, float yaw, float range, float scale, DamageSource source)
    {
        if (def.Power <= 0) return 0;
        int fell = 0; bool any = false; float ambush = Ambush(h, false); if (ambush > 1) source = DamageSource.Ambush;
        float power = h.HitPower(source) * def.Power * scale * ambush * (1 + Gain(h, def).Power);
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Enemy { Alive: true } e || !CombatResolver.InArc(from, yaw, h.Height, e, range, def.ArcDegrees)) continue;
            var away = Angles.FlatUnit(e.Feet - from, h.Forward);
            float more = 1; any = true;
            if (def.Id.Value == "skill.finish") more += 1.5f * (1 - (float)e.Health / e.MaxHealth);                          // the weaker it is, the harder this lands
            if (h.Class == HeroClass.Slipknife && source != DamageSource.LeapOff && Vector3.Dot(e.Forward, away) > 0.4f) more *= BehindBonus;
            if (_combat.Resolve(ctx, new(h.Id, e.Id, ctx.NewHit(), ctx.Tick, power * more, source, away, def.Knock, def.Launch, def.Stagger)).Killed) fell++; Danced(h);
        }
        if (any && ambush > 1) { h.HiddenLeft = 0; if (fell > 0) Vanish(h); }
        return fell;
    }

    // ---- care ----

    static void Heal(SimContext ctx, Hero h, int amount, string why)
    {
        if (!h.Alive || h.Health >= h.MaxHealth) return;
        amount = Math.Min(Math.Max(1, amount), h.MaxHealth - h.Health); h.Health += amount; ctx.Events.Add(new Healed(ctx.Tick, h.Id, amount, why));
    }
    static void Drink(SimContext ctx, Hero h)
    {
        if (h.Potions <= 0 || h.Health >= h.MaxHealth) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, h.Potions <= 0 ? "no potions left" : "already healthy")); return; }
        h.Potions--; Heal(ctx, h, (int)(h.MaxHealth * 0.4f * (1 + h.Gear.Mending)), "potion");
    }

    static void Defeated(SimContext ctx, Hero h)
    {
        if (h.DefeatedLeft <= 0) { h.DefeatedLeft = 3; h.Action = default; h.Leaping = h.Climbing = h.Gliding = false; h.RushLeft = h.HiddenLeft = h.HawkLeft = h.RainLeft = 0; SecondSeat.GetOff(h); }
        MoveBody(ctx, h, Angles.Approach(Angles.Flat(h.Velocity), Vector3.Zero, 20 * Dt), h.Velocity.Y, 25, 1, false, StepUp);
        if (h.DownLeft > 0) { h.DefeatedLeft = 1; return; }          // a friend may yet come: see FriendSystem
        h.DefeatedLeft -= Dt; if (h.DefeatedLeft > 0) return;
        h.Health = h.MaxHealth; h.Potions = 3; h.DefeatedLeft = 0; h.SafeLeft = 2; Rescue(ctx, h, "defeated", h.Campfire);
    }

    /// <summary>Back to safe ground with nothing lost.</summary>
    public static void Rescue(SimContext ctx, Hero h, string why, Vector3 to)
    {
        SecondSeat.GetOff(h);
        h.Place(to, float.IsFinite(h.Yaw) ? h.Yaw : 0); h.Action = default; h.Leaping = h.Climbing = h.Gliding = false; h.Arms = 1; h.StaggerLeft = 0; h.WantsMount = 0; h.RushLeft = 0;
        if (h.Companion is { } c) MountSystem.BringClose(ctx, c, h, 4);
        ctx.Events.Add(new HeroReturned(ctx.Tick, h.Id, why));
    }
}
