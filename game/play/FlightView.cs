using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Play;

/// <summary>What is seen and heard of flying: wingbeats, the dive and its landing, wind off the wingtips, and the wingbeat card.</summary>
public sealed partial class FlightView : Node3D
{
    static readonly Color[] Air = [new("ffffff"), new("dff0fb"), new("bfe0f2")], Feathers = [new("3d55b8"), new("f4e6c6"), new("2a3a8c")], Grass = [new("b9cf4e"), new("a0c148"), new("9c6f3f"), new("f4e6c6")];
    public SimContext World = null!; public Hero Hero = null!; public WingCard Card = null!; public SoundBank Sound = null!; public CubeEffects Cubes = null!; public ChaseCamera Camera = null!; public Dictionary<EntityId, ActorView> Views = null!;
    float _streak;
    /// <summary>How often this player has beaten their wings.</summary>
    public int Beats { get; private set; }
    public int Drops { get; private set; }

    /// <summary>For someone who looks for owls by day.</summary>
    public string? Hint()
    {
        if (Sim.World.WorldSky.IsNight(World.Now) || Angles.Flat(Hero.Feet - new System.Numerics.Vector3(FlightField.RoostX, 0, FlightField.RoostZ)).Length() > 26) return null;
        foreach (var a in World.Actors) if (a is Mount { Wild: not null, Kind.Wingbeats: > 0 }) return null; return "The owls come here at night";
    }

    public void Refresh(float delta)
    {
        Card.Refresh(delta); Camera.Aloft = Hero.Riding is { Kind.Wingbeats: > 0, Grounded: false, InWater: false };
        if ((_streak -= delta) > 0) return; _streak = .05f;
        foreach (var a in World.Actors)
        {
            if (a is not Mount { Kind.Wingbeats: > 0, Grounded: false, InWater: false } m || !Views.TryGetValue(m.Id, out var v) || v.SpeedNow < 9 && !m.Charging) continue;
            var side = Conv.View(Angles.Forward(m.Yaw - MathF.PI / 2)) * 1.9f; var at = v.Feet + Vector3.Up * 1.05f; Cubes.Trail(at + side, Air, .06f); Cubes.Trail(at - side, Air, .06f); if (m.Charging) Cubes.Trail(at, Feathers, .16f);
        }
    }

    public void See(ISimEvent e)
    {
        switch (e)
        {
            case WingBeat b when Views.TryGetValue(b.Mount, out var v): if (Hero.Riding?.Id == b.Mount) Beats++; v.Anim.PlayAction("flap"); Sound.PlayAt("hushwing.beat", v.Feet); Cubes.Puff(v.Feet, Vector3.Down * 4, 10, .12f); break;
            case DropBegan d when Views.TryGetValue(d.Mount, out var v): if (Hero.Riding?.Id == d.Mount) Drops++; v.Anim.PlayAction("dive_windup"); Sound.PlayAt("hushwing.charge", v.Feet); Sound.PlayAt("skill.talon_drop", v.Feet); Cubes.Burst(v.Feet + Vector3.Up, Vector3.Up, 8, 3, .11f, Feathers); break;
            case Refused { Why: var why } r when r.Hero == Hero.Id && why.StartsWith("no wingbeats", StringComparison.Ordinal): Card.Refuse(); break;
            case Shockwave { Kind: "skill.talon_drop" } s:
                {
                    var at = Conv.View(s.At); float near = Mathf.Clamp(1.3f - at.DistanceTo(Conv.View(Hero.Feet)) / 14, 0, 1);
                    Cubes.Ring(at, s.Radius, 46, Grass, 0, .3f); Cubes.Burst(at + Vector3.Up * .5f, Vector3.Up * 3, 20, 5, .2f, Feathers); Sound.PlayAt("skill.talon_drop.hit", at); Camera.Jolt(.5f * near); Camera.Kick(6 * near); break;
                }
        }
    }
}
