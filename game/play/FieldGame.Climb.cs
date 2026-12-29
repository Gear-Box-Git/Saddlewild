using System;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>What is seen and heard of a mount on a cliff: hooves biting, chips falling away, the scrape of a slide.</summary>
public sealed partial class FieldGame
{
    static readonly Color[] Rock = [new("a7a29a"), new("8b867f"), new("c4beb2"), new("6f6b68")], Clods = [new("9c6f3f"), new("7f5630"), new("b98a55")], Powder = [new("ffffff"), new("e4eef7"), new("cfdfee")];
    float _scraping; static readonly float[] CliffSpot = [700.7f, -948.6f, .98f, .17f];

    (string Sound, Color[] Chips) Wall(Vector3 p, Actor m)
    {
        var way = Conv.View(m.Forward); for (float d = .1f; d < 1; d += .3f) { var q = p + way * d; if (_world.Terrain.At(Mathf.FloorToInt(q.X * 2), Mathf.FloorToInt(q.Y * 2), Mathf.FloorToInt(q.Z * 2)) is var c and not Cube.Air) return c switch { Cube.Snow => ("grass", Powder), Cube.Meadow or Cube.Soil or Cube.Sand or Cube.Autumn or Cube.Rust or Cube.Path or Cube.Moss => ("grass", Clods), _ => ("stone", Rock) }; }
        return ("stone", Rock);
    }

    /// <summary>A hoof comes down on the wall.</summary>
    void Hoof(ActorView v, Vector3 p)
    {
        var (sound, chips) = Wall(p, v.Actor); _sound.PlayAt("step." + ActorView.Call(v.Actor, sound), p); _cubes.Burst(p, -Conv.View(v.Actor.Forward) * 1.6f, 3, 1.6f, .1f, chips, 0, .9f);
    }

    /// <summary>Every frame: mounts that have lost their grip scrape down in a shower of chips.</summary>
    void Climbers(float delta)
    {
        _meter.Down = _taming.Card.Covers; _meter.Refresh(delta); float loud = 0; bool chip = (_scraping += delta) > .05f; if (chip) _scraping = 0;
        foreach (var v in _views.Values)
        {
            if (v.Actor is not Mount { Doing: MountDoing.Climbing, Meter: <= 0 } m) continue; loud = MathF.Max(loud, Near(m.Id, v.Feet));
            if (!chip) continue; var way = Conv.View(m.Forward); var side = way.Cross(Vector3.Up); foreach (float s in new[] { -.25f, .25f }) { var p = v.Feet + way * .5f + side * s + Vector3.Up * .4f; _cubes.Burst(p, -way * 2, 2, 2, .13f, Wall(p, m).Chips, 0, .8f); }
        }
        if (_scrape is not null) _scrape.Volume = loud;
    }

    void SeeClimb(ISimEvent e)
    {
        switch (e)
        {
            case ClimbBegan c when _views.TryGetValue(c.Mount, out var v): { if (Mine(c.Mount)) _climbs++; var p = v.Feet + Conv.View(v.Actor.Forward) * .6f + Vector3.Up; _sound.PlayAt("cragram.cling", p); _cubes.Burst(p, -Conv.View(v.Actor.Forward) * 2, 10, 3, .14f, Wall(p, v.Actor).Chips); break; }
            case ClimbEnded { Why: "top" } c when _views.TryGetValue(c.Mount, out var v): _cubes.Puff(v.Feet, Vector3.Zero, 8, .15f); break;
            case GripLost g when _views.TryGetValue(g.Mount, out var v): _sound.PlayAt(ActorView.Call(v.Actor, "tired"), v.Feet); if (Mine(g.Mount)) _hud.Refuse("out of grip"); break;
        }
    }

    /// <summary>Teaches the climb where there is a cliff ahead to try it on.</summary>
    bool CliffAhead()
    {
        if (_hero.Riding is not { Kind.Kind: MountKind.Cragram, Doing: MountDoing.None, Grounded: true, Meter: >= Cliffs.Enough } m) return false; var way = m.Forward * 7;
        return _world.Terrain.Raycast(m.Feet + new System.Numerics.Vector3(0, 1.2f, 0), m.Forward, 7, out var hit) && Cliffs.Holds(hit.Cube) && _world.Terrain.GroundAt(m.Feet.X + way.X, m.Feet.Z + way.Z) > m.Feet.Y + 3;
    }

    // ---- the "cliff" recording ----

    System.Numerics.Vector2 _wallWay;
    void StartClimb()
    {
        var a = _tour.Split(':'); var n = a.Length > 1 ? Array.ConvertAll(a[1].Split(','), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)) : CliffSpot; _wallWay = System.Numerics.Vector2.Normalize(new(n[2], n[3])); float yaw = Angles.Of(new System.Numerics.Vector3(_wallWay.X, 0, _wallWay.Y));
        _hero.Stable.Clear(); _world.Context.Actors.Remove(_hero.Companion!); var m = _world.AddMount("mount.cragram", _hero, _world.OnGround(n[0], n[1])); m.Place(m.Feet, yaw); _hero.Place(m.Feet, yaw); MountSystem.Climb(_world.Context, m, _hero); _bot!.Pack = -1; _camera.Yaw = yaw + (_tour.StartsWith("cliff.side", StringComparison.Ordinal) ? 1.35f : .35f); _camera.Trail = 0;
    }
    /// <summary>"cliff.moss": a wild ram takes moss from the hand. "cliff.butt": three snappers meet the horns. "cliff.slide": no grip left. Otherwise up and over.</summary>
    void StartRam()
    {
        if (_tour == "cliff.moss")
        {
            _hero.Stable.Clear(); _world.Context.Actors.Remove(_hero.Companion!); _hero.Companion = null; _bot!.Pack = -1; _hero.Place(_world.OnGround(874, -761), 0); _world.AddWildFromData(); _hero.Items!.Add(new("food.frost_moss"), 8); _camera.Yaw = .5f; return;
        }
        StartClimb(); if (_tour != "cliff.butt") return;
        _world.Context.Actors.RemoveAll(a => a is Enemy); var m = _hero.Riding!; m.Place(_world.OnGround(0, 4), 0); _hero.Place(m.Feet, 0); _camera.Yaw = .9f; for (int i = 0; i < 3; i++) { var e = _world.AddEnemy("enemy.snapper", 9, _world.OnGround(-1.2f + i * 1.2f, -5.5f), 1); e.MaxHealth = e.Health = 9999; }
    }
    InputFrame Climbing()
    {
        if (_tour == "cliff.slide" && _frame == 200) _hero.Riding!.Meter = .02f; Buttons b = 0; var go = _frame < 20 || _tour is "cliff.moss" or "cliff.butt" ? default : _wallWay;
        if (_tour == "cliff.moss" && _frame % 60 is > 40 and < 44) b = Buttons.Interact; if (_tour == "cliff.butt" && _frame is >= 40 and < 43) b = Buttons.Dodge;
        return new(_world.Context.Tick, b, go, _camera.Yaw, 0);
    }
}
