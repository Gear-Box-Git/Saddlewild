using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.Core;

/// <summary>Plays the beach by itself: takes a friend aboard, swims out, dives, leaps from the water, and comes home to hold the Shell Wall against the snappers.</summary>
public sealed class ShoreBot
{
    readonly SimWorld _world; readonly Hero _hero, _friend; uint _t, _since; int _stage; bool _done;
    public float CameraYaw { get; private set; } = MathF.PI; public float CameraPitch { get; private set; } = -0.19f;
    /// <summary>What it is doing: "call", "board", "out", "dive", "cruise", "leap", "home", "wall" or "fight".</summary>
    public string Doing => Stages[_stage];
    static readonly string[] Stages = ["call", "board", "out", "dive", "cruise", "leap", "home", "wall", "fight"];
    /// <summary>It has got through everything at least once.</summary>
    public bool Done => _done;

    public ShoreBot(SimWorld world, Hero hero)
    {
        (_world, _hero) = (world, hero); _friend = world.AddHero(HeroClass.Fletcher, 11, world.OnGround(hero.Feet.X - 3, hero.Feet.Z + 3), 0); _friend.Name = "Mara";
    }

    public InputFrame Next()
    {
        _t++; float t = (_t - _since) / 60f; var h = _hero; var m = h.Companion; Buttons b = 0; var move = Vector2.Zero; var mate = new InputFrame(0, 0, default, CameraYaw, CameraPitch); void To(int s) { _stage = s; _since = _t; }
        if (h.Riding is null && _stage > 1) To(0);
        switch (Doing)
        {
            case "call": if (h.Riding is not null) To(1); else if (_t % 120 == 30) b = Buttons.Whistle; break;
            case "board": if (_friend.Seat == 1 && t > 1.5f) To(2); else { var to = Angles.FlatUnit(h.Feet - _friend.Feet, _friend.Forward); mate = mate with { Held = _t % 20 < 3 ? Buttons.Interact : 0, Move = new(to.X, to.Z) }; } if (t > 8) To(2); break;
            case "out": Look(MathF.PI, -0.3f); move = new(MathF.Sin(t * 0.8f) * 0.35f, 1); if (m!.InWater && _world.Terrain.GroundAt(m.Feet.X, m.Feet.Z) < 5.5f && m.Feet.Z > 572) To(3); break;
            case "dive": Look(MathF.PI, t < 1.4f ? -0.42f : -0.19f); move = new(0, 1); if (t < 0.1f) b = Buttons.Jump; if (t > 2.2f) To(4); break;
            case "cruise": Look(MathF.PI - t * 0.5f, -0.16f); move = Along(0.9f); if (t > 3.4f) To(5); break;
            case "leap": Look(CameraYaw, 0.55f); move = Along(1); if (m!.Doing != MountDoing.Diving && t > 1 || t > 5) To(6); break;
            case "home":
                {
                    var to = Angles.Flat(new Vector3(ShoreField.X - 25, 0, ShoreField.Shore - 6) - h.Feet); Look(Angles.Of(to), -0.25f); var way = Angles.FlatUnit(to, h.Forward); move = new(way.X, way.Z); if (to.Length() < 7 || Foe() is { } f && Vector3.Distance(f.Feet, h.Feet) < 7) To(7); break;
                }
            case "wall": if (Foe() is { } near) Look(Angles.Of(near.Feet - h.Feet), -0.2f); b = Buttons.Dodge; mate = Shoot(mate); if (m!.Doing != MountDoing.Shelled && t > 1 || t > 3.5f) To(8); break;
            case "fight":
                if (Foe() is { } e) { var d = Angles.Flat(e.Feet - h.Feet); Look(Angles.Of(d), -0.22f); if (d.Length() > 2.6f) { d = Vector3.Normalize(d); move = new(d.X, d.Z); } if (_t % 24 < 3) b = Buttons.Attack; mate = Shoot(mate); if (t > 5 && m!.Meter > 0.6f) To(7); } else { _done = true; if (t > 3) To(2); } break;
        }
        _friend.Input = mate with { Tick = _world.Context.Tick };
        return new(_world.Context.Tick, b, move, CameraYaw, CameraPitch);
    }
    InputFrame Shoot(InputFrame f) => _t % 30 < 3 ? f with { Held = Buttons.Attack, AimYaw = CameraYaw } : f with { AimYaw = CameraYaw };
    Vector2 Along(float push) { var f = Angles.Forward(CameraYaw); return new Vector2(f.X, f.Z) * push; }
    void Look(float yaw, float pitch) { CameraYaw = Angles.Towards(CameraYaw, yaw, 1.8f / 60); CameraPitch = Angles.Approach(CameraPitch, pitch, 1.6f / 60); }
    Enemy? Foe() { Enemy? best = null; float near = 40; foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, _hero.Feet) is var d && d < near) { near = d; best = e; } return best; }
}
