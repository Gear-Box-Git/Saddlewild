using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
namespace Saddlewild.Sim.Core;

/// <summary>A scripted player for tests, balance runs and recordings: whistle, ride at a pack, charge, leap off, fight on foot, repeat.
/// Skill 0 is slow and careless, 1 reacts to every warning.</summary>
public sealed class FieldBot(SimWorld world, Hero hero, float skill = 0.7f, uint seed = 1)
{
    SimRandom _r = new(seed); Buttons _last; float _think, _camera, _wander; int _style; EntityId _judged; bool _willReact;
    public bool OnFootOnly { get; set; }
    /// <summary>How far off the bot points the stick, in radians, to stand in for a hurried thumb.</summary>
    public float AimError { get; set; }
    /// <summary>Head for this pack only; 0 means the nearest.</summary>
    public int Pack { get; set; }
    public float CameraYaw => _camera;

    public InputFrame Next()
    {
        const float dt = SimConst.Dt; _think -= dt; Buttons b = 0; var move = Vector3.Zero; var h = hero;
        Enemy? foe = null; float gap = float.MaxValue;
        foreach (var a in world.Context.Actors)
            if (a is Enemy { Alive: true } e && (Pack == 0 || e.Pack == Pack)) { float d = Vector3.Distance(e.Feet, h.Feet); if (d < gap) { gap = d; foe = e; } }
        if (!h.Alive || foe is null) return Frame(0, Vector3.Zero);
        var to = Angles.FlatUnit(foe.Feet - h.Feet, h.Forward);
        float turn = h.Riding is null ? 2.2f : 3f; _camera = Angles.Wrap(_camera + Angles.Wrap(Angles.Of(to) - _camera) * MathF.Min(1, turn * dt));

        Enemy? danger = null;
        foreach (var a in world.Context.Actors) if (a is Enemy { Attack: { } atk } e && e.Target == h && e.AttackTime < atk.Windup && Vector3.Distance(e.Feet, h.Feet) < atk.Range + atk.Lunge + 1.5f) danger = e;
        if (danger is null) _judged = EntityId.None; else if (_judged != danger.Id) { _judged = danger.Id; _willReact = _r.NextFloat() < skill; }

        if (h.Riding is { } m)
        {
            move = to; float off = MathF.Abs(Angles.Wrap(Angles.Of(to) - m.Yaw));
            if (foe.Mood == EnemyMood.Idle && gap > 24) { }
            else if (gap is < 15 and > 6 && off < 0.25f && m.Meter >= m.Tuning.ChargeCost && _style != 2) b |= Buttons.Dodge;
            else if (m.Charging && gap > 3) { }
            else if (gap < 9 && off < 0.6f && (h.Health > h.MaxHealth * 0.4f) && !m.Charging && _style != 1) { b |= Buttons.Skill2; }
            else if (gap < 4) b |= Buttons.Attack;
            if (gap < 5 && off > 1.2f) move = m.Forward;                       // ride through, then come round
        }
        else
        {
            bool far = gap > 16 || h.Health < h.MaxHealth * 0.35f && gap > 4;
            if (!OnFootOnly && far && h.Companion is not null && h.WantsMount <= 0) { b |= Buttons.Whistle; _style = _r.Range(0, 3); }
            if (h.Health < h.MaxHealth * 0.35f && h.Potions > 0) b |= Buttons.Potion;
            if (danger is not null && _willReact && danger.Attack!.Windup - danger.AttackTime < 0.24f)
            {
                if (danger.Attack.Blockable && h.Cooldowns[0] <= 0 && !h.Action.Running) b |= Buttons.Skill1; else { b |= Buttons.Dodge; move = -Angles.FlatUnit(danger.Feet - h.Feet, h.Forward) + h.Forward * 0.2f; }
            }
            else if (danger is not null && _willReact && h.Bracing) b |= Buttons.Skill1;
            else if (gap > 2.3f) move = to;
            else if (_think <= 0)
            {
                _think = 0.12f + (1 - skill) * 0.35f; int close = world.Context.Actors.Count(a => a is Enemy { Alive: true } && Vector3.Distance(a.Feet, h.Feet) < 4.5f);
                b |= close >= 2 && h.Cooldowns[1] <= 0 ? Buttons.Skill2 : close >= 2 && h.Cooldowns[2] <= 0 ? Buttons.Skill3 : h.Cooldowns[3] <= 0 && h.Health < h.MaxHealth * 0.7f ? Buttons.Skill4 : Buttons.Attack; move = to * 0.3f;
            }
            else move = to * 0.3f;
        }
        return Frame(b, move);
    }
    InputFrame Frame(Buttons b, Vector3 move)
    {
        if (b != Buttons.Skill1) { var again = b & _last; b &= ~again; }        // let go between presses, as a person must
        if (AimError > 0 && move != Vector3.Zero) { if (world.Context.Tick % 20 == 0) _wander = (_r.NextFloat() * 2 - 1) * AimError; move = Vector3.Transform(move, Quaternion.CreateFromAxisAngle(Vector3.UnitY, _wander)); }
        _last = b; return new(world.Context.Tick, b, new(move.X, move.Z), _camera, 0);
    }
}
