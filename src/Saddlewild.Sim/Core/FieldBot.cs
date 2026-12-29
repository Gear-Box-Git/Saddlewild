using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.Core;

/// <summary>A scripted player for tests, balance runs and recordings: whistle, ride at a pack, charge, leap off, fight on foot, repeat.
/// Skill 0 is slow and careless, 1 reacts to every warning.</summary>
public sealed class FieldBot(SimWorld world, Hero hero, float skill = 0.7f, uint seed = 1)
{
    readonly bool _shoots = hero.Class is HeroClass.Fletcher or HeroClass.Stormhand; SimRandom _r = new(seed); Buttons _last; float _think, _camera, _wander; int _style; EntityId _judged; bool _willReact;
    public bool OnFootOnly { get; set; }
    /// <summary>How far off the bot points the stick, in radians, to stand in for a hurried thumb.</summary>
    public float AimError { get; set; }
    /// <summary>Head for this pack only; 0 means the nearest.</summary>
    public int Pack { get; set; }
    public float CameraYaw => _camera;

    /// <summary>Whether to have the Shell Wall up: just before a blow or a rush from ahead, held until it has landed.</summary>
    bool Walls(Mount m, Enemy? danger)
    {
        if (m.Doing != MountDoing.Shelled && m.Meter < 0.25f) return false;
        if (danger is not null && _willReact && danger.Attack!.Windup - danger.AttackTime < 0.35f && Ahead(danger)) return true;
        foreach (var a in world.Context.Actors)
            if (a is Enemy { Alive: true, Attack: { } atk } e && Ahead(e) && (atk.Style == Content.AttackStyle.Rush && e.AttackTime > atk.Windup * 0.7f && e.AttackTime < atk.Windup + atk.Active && Vector3.Distance(e.Feet, m.Feet) < 10
                || m.Doing == MountDoing.Shelled && e.Target == hero && e.AttackTime < atk.Windup + atk.Active && Vector3.Distance(e.Feet, m.Feet) < e.HalfWidth + atk.Range + atk.Lunge + 1.5f)) return true;
        return false;
        bool Ahead(Enemy e) => MathF.Abs(Angles.Wrap(Angles.Of(e.Feet - m.Feet) - m.Yaw)) < 1.1f;
    }

    public InputFrame Next()
    {
        const float dt = SimConst.Dt; _think -= dt; Buttons b = 0; var move = Vector3.Zero; var h = hero;
        Enemy? foe = null; float gap = float.MaxValue;
        foreach (var a in world.Context.Actors)
            if (a is Enemy { Alive: true } e && (Pack == 0 || e.Pack == Pack)) { float d = Vector3.Distance(e.Feet, h.Feet) - MathF.Max(0, e.HalfWidth - 0.75f + e.Kind.HalfLength * 0.5f); if (d < gap) { gap = d; foe = e; } }
        if (!h.Alive || foe is null) return Frame(0, Vector3.Zero);
        var to = Angles.FlatUnit(foe.Feet - h.Feet, h.Forward);
        float turn = h.Riding is null ? 2.2f : 3f; _camera = Angles.Wrap(_camera + Angles.Wrap(Angles.Of(to) - _camera) * MathF.Min(1, turn * dt));

        Enemy? danger = null;
        foreach (var a in world.Context.Actors) if (a is Enemy { Attack: { } atk } e && e.Target == h && atk.Style == Content.AttackStyle.Strike && e.AttackTime < atk.Windup && Vector3.Distance(e.Feet, h.Feet) < e.HalfWidth + atk.Range + atk.Lunge + 1.5f) danger = e;
        if (danger is null) _judged = EntityId.None; else if (_judged != danger.Id) { _judged = danger.Id; _willReact = _r.NextFloat() < skill; }

        if (h.Riding is { } m)
        {
            // A Cragram stops at the first thing it meets, so it needs no run-up, but must be near enough to get there.
            bool butts = m.Kind.Kind == Mounts.MountKind.Cragram; float reach = butts ? m.Tuning.ChargeSpeed * m.Tuning.ChargeSeconds + 1.5f : 15;
            move = to; float off = MathF.Abs(Angles.Wrap(Angles.Of(to) - m.Yaw));
            if (foe.Mood == EnemyMood.Idle && gap > 24) { }
            else if (m.Kind.Kind == MountKind.Pondback && Walls(m, danger)) { b |= Buttons.Dodge; if (gap < 4) move = Vector3.Zero; }       // turn to it and take it on the shell
            else if (m.Kind.Wingbeats > 0 && (m.Charging || m.ChargeWindup > 0 || gap < 28 && m.Meter >= m.Tuning.ChargeCost)) { b |= Wings(m, foe); return Frame(b, to); }
            else if (m.Kind.Kind != MountKind.Pondback && gap < reach && gap > (butts ? 2.5f : 6) && off < 0.25f && m.Meter >= m.Tuning.ChargeCost && _style != 2) b |= Buttons.Dodge;
            else if (m.Charging && gap > 3) { }
            else if (_shoots && gap < 22 && (_style == 1 || m.Kind.Kind == MountKind.Pondback && m.Meter >= 0.6f))
            {   // circle and shoot
                if (gap < 12) move = Vector3.Normalize(new Vector3(-to.Z, 0, to.X) - to * (gap < 7 ? 0.8f : 0)); if (_think <= 0) { _think = 0.12f; b |= Ready(h, 1) && h.SaddleStrike > 0 ? Buttons.AltSkill : Buttons.Attack; }
            }
            else if (gap < 9 && off < 0.6f && (h.Health > h.MaxHealth * 0.4f) && !m.Charging && _style != 1 && (m.Kind.Kind != MountKind.Pondback || m.Meter < (foe.Boss ? 0.75f : 0.6f))) { b |= Buttons.Skill2; }     // a turtle is worth staying on while its wall can go up
            else if (gap < 4 && m.Kind.Kind == MountKind.Pondback) { if (_think <= 0) { _think = 0.12f + (1 - skill) * (h.Class == HeroClass.Slipknife ? 0.25f : 0.35f); b |= Buttons.Attack; } }     // it stays put, so it swings no faster than on foot
            else if (gap < 4) b |= Buttons.Attack;
            if (gap < 5 && off > 1.2f) move = m.Forward;                       // ride through, then come round
        }
        else
        {
            bool far = gap > 16 || h.Health < h.MaxHealth * 0.35f && gap > 4;
            if (!OnFootOnly && far && h.Companion is not null && h.WantsMount <= 0) { b |= Buttons.Whistle; _style = _r.Range(0, 3); }
            if (h.Health < h.MaxHealth * 0.35f && h.Potions > 0) b |= Buttons.Potion;
            if (danger is not null && _willReact && danger.Attack!.Windup - danger.AttackTime < (danger.Boss ? 0.1f : 0.24f))
            {
                if (h.Class != HeroClass.Warden) { b |= h.Cooldowns[0] <= 0 && Vector3.Distance(danger.Feet, h.Feet) < 7 ? Buttons.Skill1 : Buttons.Dodge; var back = Angles.FlatUnit(h.Feet - danger.Feet, h.Forward); move = Vector3.Normalize(new Vector3(-back.Z, 0, back.X) + back * 0.6f); }
                else if (danger.Attack.Blockable && h.Cooldowns[0] <= 0 && !h.Action.Running) b |= Buttons.Skill1; else { b |= Buttons.Dodge; move = -Angles.FlatUnit(danger.Feet - h.Feet, h.Forward) + h.Forward * 0.2f; }
            }
            else if (danger is not null && _willReact && h.Bracing) b |= Buttons.Skill1;
            else if (_shoots)
            {
                var side = new Vector3(-to.Z, 0, to.X); move = gap > 15 ? to : gap < 6 ? Vector3.Normalize(side - to) : side * 0.4f;
                                if (_think <= 0 && gap < 19) { _think = 0.1f + (1 - skill) * 0.3f; b |= Cast(h, foe, gap); }
            }
            else if (h.Class == HeroClass.Slipknife && gap is > 2.3f and < 6 && Ready(h, 1) && !h.Action.Running) { b |= Buttons.Skill2; move = to; }
            else if (gap > 2.3f) move = to;
            else if (_think <= 0)
            {
                _think = 0.12f + (1 - skill) * (h.Class == HeroClass.Slipknife ? 0.25f : 0.35f); if (h.Class == HeroClass.Slipknife) { b |= Cast(h, foe, gap); return Frame(b, to * 0.3f); }
                int close = world.Context.Actors.Count(a => a is Enemy { Alive: true } && Vector3.Distance(a.Feet, h.Feet) < 4.5f);
                bool worth = close >= 2 || foe.Health > foe.MaxHealth * 0.5f || foe.Kind.Rank != Content.EnemyRank.Normal; b |= worth && Ready(h, 1) ? Buttons.Skill2 : worth && Ready(h, 2) ? Buttons.Skill3 : Ready(h, 3) && h.Health < h.MaxHealth * 0.7f ? Buttons.Skill4 : Buttons.Attack; move = to * 0.3f;
            }
            else move = to * 0.3f;
        }
        if (h.Riding is null && Round(h, foe) is { } way) { move = way; if (_shoots) b &= ~(Buttons.Attack | Buttons.Skill2 | Buttons.Skill3); }
        else if (foe.Boss && _shoots && Angles.Flat(h.Feet - foe.Home).Length() > foe.Kind.Leash - 8) move = Vector3.Normalize(Angles.FlatUnit(foe.Home - h.Feet, h.Forward) + move * 0.5f);      // do not back out of the arena
        if (Avoid(out var away, out var act)) { if (away != Vector3.Zero) move = away; if (act != 0) b = act; else if (h.Riding is null) b &= Buttons.Attack | Buttons.Potion | Buttons.Whistle; }
        bool edge = foe.Boss && Angles.Flat(h.Feet - foe.Home).Length() > foe.Kind.Leash - 4; if (edge) { move = Angles.FlatUnit(foe.Home - h.Feet, h.Forward); b &= ~(Buttons.Dodge | Buttons.Skill1); }      // outside, a boss gives up and heals
        return Frame(b | Wedged(h, ref move, edge), move);
    }
    Vector3 _was; float _still, _off; int _side = 1;
    /// <summary>What anyone does who is caught on something: hops off to one side.</summary>
    Buttons Wedged(Hero h, ref Vector3 move, bool onward)
    {
        _still = h.Riding is null && move.Length() > 0.5f && Angles.Flat(h.Feet - _was).Length() < 0.01f ? _still + SimConst.Dt : 0; _was = h.Feet;
        if (_still > 1) { _still = 0; _off = 0.8f; _side = -_side; }
        if ((_off -= SimConst.Dt) <= 0 || move == Vector3.Zero) return 0;
        move = Vector3.Normalize(new Vector3(-move.Z, 0, move.X) * _side + move * (onward ? 0.6f : -0.4f)); return Buttons.Jump;
    }
    /// <summary>On an owl: up a few beats, then a Talon Drop.</summary>
    static Buttons Wings(Mount m, Enemy foe)
    {
        if (m.Charging || m.ChargeWindup > 0) return 0;
        float far = Angles.Flat(foe.Feet - m.Feet).Length(), over = m.Feet.Y - foe.Feet.Y; bool up = !m.Grounded && !m.InWater;
        if (up && far < 14 && (over > 9 || m.Wingbeats == 0)) return Buttons.Dodge;
        return m.Wingbeats > 0 && m.Velocity.Y < 1 && over < 12 ? Buttons.Jump : !up && far < 14 ? Buttons.Dodge : 0;
    }
    List<Vector3> _path = []; int _on; float _hidden;
    /// <summary>The way to a foe that has been out of sight for a second, round whatever hides it. Null while it can be seen.</summary>
    Vector3? Round(Hero h, Enemy foe)
    {
        if (!world.Terrain.Raycast(h.Centre, foe.Centre - h.Centre, MathF.Max(0.1f, Vector3.Distance(foe.Centre, h.Centre) - foe.HalfWidth - 0.3f), out _)) { _hidden = 0; _path.Clear(); return null; }
        if ((_hidden += SimConst.Dt) < 1) return null;
        if (_on >= _path.Count || _hidden > 6) { _path = World.Footpath.Find(world.Context.World, h.Feet, foe.Feet, most: 4000); _on = 0; _hidden = 1; }
        while (_on < _path.Count - 1 && Angles.Flat(_path[_on] - h.Feet).Length() < 1.2f) _on++;
        return _on < _path.Count - 1 ? Angles.FlatUnit(_path[_on] - h.Feet, h.Forward) : null;
    }
    bool Ready(Hero h, int skill) => h.Cooldowns[skill] <= 0 && h.Level >= world.SkillsOf(h.Class)[skill].UnlockLevel;
    /// <summary>The best skill for the moment, or a plain attack.</summary>
    Buttons Cast(Hero h, Enemy foe, float gap)
    {
        int near = 0, crowd = 0; foreach (var a in world.Context.Actors) if (a is Enemy { Alive: true } e) { if (Vector3.Distance(e.Feet, h.Feet) < 5) near++; if (Vector3.Distance(e.Feet, foe.Feet) < 5) crowd++; }
        bool tough = foe.Kind.Rank != Content.EnemyRank.Normal, B = Ready(h, 1), C = Ready(h, 2), D = Ready(h, 3);
        return h.Class switch
        {
            HeroClass.Fletcher => D && (crowd > 1 || tough) ? Buttons.Skill4 : C && crowd > 1 ? Buttons.Skill3 : B && (gap < 9 || tough) ? Buttons.Skill2 : Buttons.Attack,
            HeroClass.Stormhand => D && h.Health < h.MaxHealth * 0.75f ? Buttons.Skill4 : C && crowd > 1 ? Buttons.Skill3 : B ? Buttons.Skill2 : Buttons.Attack,
            _ => D && (foe.Health < foe.MaxHealth * 0.5f || tough) ? Buttons.Skill4 : C && near > 1 ? Buttons.Skill3 : Buttons.Attack,
        };
    }

    readonly Dictionary<object, bool> _noticed = [];
    /// <summary>Rolled once for each danger, so a careless player misses some altogether.</summary>
    bool Notices(object what) { if (!_noticed.TryGetValue(what, out bool yes)) { if (_noticed.Count > 200) _noticed.Clear(); _noticed[what] = yes = _r.NextFloat() < 0.35f + skill * 0.65f; } return yes; }

    /// <summary>What a boss asks for: jump the ring, step off marked ground, get out of the way of a rush.</summary>
    bool Avoid(out Vector3 move, out Buttons act)
    {
        move = Vector3.Zero; act = 0; var h = hero; bool ground = h.Riding?.Grounded ?? h.Grounded;
        foreach (var r in world.Context.Rings)
        {
            float left = (Angles.Flat(h.Feet - r.At).Length() - r.Reach) / r.Speed; if (left is < 0 or > 0.22f || !ground || !Notices(r)) continue;
            act = Buttons.Jump; return true;
        }
        foreach (var p in world.Context.Projectiles)
        {
            if (p.Blast <= 0 || !Notices(p)) continue;
            float fall = (p.Velocity.Y + MathF.Sqrt(MathF.Max(0, p.Velocity.Y * p.Velocity.Y + 24 * (p.At.Y - h.Feet.Y)))) / 12; var spot = p.At + p.Velocity * fall; var off = Angles.Flat(h.Feet - spot);
            if (off.Length() > p.Blast + 0.9f || fall > 0.95f) continue;
            move = Angles.FlatUnit(off, h.Forward); if (h.Riding is null && fall < 0.22f) act = Buttons.Dodge; return true;
        }
        foreach (var p in world.Context.Pools)
        {
            var off = Angles.Flat(h.Feet - p.At); if (off.Length() > p.Radius + 0.5f || !Notices(p)) continue;
            move = Angles.FlatUnit(off, h.Forward); return true;
        }
        foreach (var a in world.Context.Actors)
        {
            if (a is not Enemy { Alive: true, Aimed: true, Struck: false, Attack: { } mark } e || mark.Style is not (Content.AttackStyle.Line or Content.AttackStyle.Leap or Content.AttackStyle.Burrow) || !Notices((e.Id, mark.Name, (uint)(world.Context.Tick - e.AttackTime * 60 + 2) / 8))) continue;
            var off = Angles.Flat(h.Feet - e.Spot);
            if (mark.Style != Content.AttackStyle.Line) { if (off.Length() > mark.Radius + 0.9f) continue; move = Angles.FlatUnit(off, h.Forward); return true; }
            float along = Vector3.Dot(off, e.Forward); var beside = off - e.Forward * along; if (along < -1 || along > mark.Range + 1.5f || beside.Length() > mark.Width / 2 + 0.9f) continue;
            move = Angles.FlatUnit(beside, new(-e.Forward.Z, 0, e.Forward.X)); return true;
        }
        foreach (var a in world.Context.Actors)
        {
            if (a is not Enemy { Alive: true, Attack: { Style: Content.AttackStyle.Rush } rush } e || e.AttackTime < rush.Windup * 0.6f || e.AttackTime > rush.Windup + rush.Active || e.Struck || !Notices((e.Id, e.AttackTime < 0 ? 0u : (uint)(world.Context.Tick - e.AttackTime * 60 + 2) / 8))) continue;
            var to = Angles.Flat(h.Feet - e.Feet); float ahead = Vector3.Dot(to, e.AttackDirection); if (ahead < 0) continue; var side = to - e.AttackDirection * ahead; if (side.Length() > 4) continue;
            move = Angles.FlatUnit(side, new(-e.AttackDirection.Z, 0, e.AttackDirection.X)); if (h.Riding is null && e.AttackTime > rush.Windup && ahead < 6) act = Buttons.Dodge; return true;
        }
        return false;
    }

    InputFrame Frame(Buttons b, Vector3 move)
    {
        if (b != Buttons.Skill1 || hero.Class != HeroClass.Warden) { var again = b & _last; b &= ~again; }        // let go between presses, as a person must
        if (AimError > 0 && move != Vector3.Zero) { if (world.Context.Tick % 20 == 0) _wander = (_r.NextFloat() * 2 - 1) * AimError; move = Vector3.Transform(move, Quaternion.CreateFromAxisAngle(Vector3.UnitY, _wander)); }
        _last = b; return new(world.Context.Tick, b, new(move.X, move.Z), _camera, 0);
    }
}
