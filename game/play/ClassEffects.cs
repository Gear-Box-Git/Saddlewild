using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game.Play;

/// <summary>How the four classes' shots, spells and tricks look and sound. FieldGame hands it events; it keeps its own arrows, bolts and clouds.</summary>
public sealed partial class ClassEffects : Node3D
{
    public SimWorld World = null!; public CubeEffects Cubes = null!; public Audio.SoundBank Sound = null!; public ChaseCamera Camera = null!; public Func<EntityId, ActorView?> View = null!;
    readonly Dictionary<EntityId, (Node3D Node, string Kind)> _shots = []; readonly List<(Node3D Node, float Left)> _stuck = []; readonly List<EntityId> _gone = []; readonly Dictionary<EntityId, Cloud> _rain = []; readonly List<Cloud> _bursts = [];
    sealed class Cloud { public required Node3D Node; public float Left, Age, Size = 1; }
    float _pulse; bool _beat;

    static readonly Color[] Spark = [new("ffffff"), new("bfe6ff"), new("8f9be8"), new("7fd4ff")], Violet = [new("8f7be8"), new("c9bcff"), new("ffffff")], Smoke = [new("5b5470"), new("7a728f"), new("443c5c"), new("9a93ad")], Steel = [new("eef3f5"), new("c3cdd4"), new("ff6b6b")],
        Leaf = [new("6cc04a"), new("b9cf4e"), new("fff0a0")], Drops = [new("7fd4ff"), new("bfe6ff"), new("8fe39a")], Gold = [new("ffce4a"), new("fff0a0"), new("ffffff")], Grass = [new("b9cf4e"), new("a0c148"), new("9c6f3f"), new("7f5630")];
    static BoxMesh? _cube; static BoxMesh CubeMesh => _cube ??= new() { Size = Vector3.One };
    static readonly Dictionary<string, StandardMaterial3D> Paint = [];
    static StandardMaterial3D Painted(string c, float glow) => Paint.TryGetValue(c + glow, out var m) ? m : Paint[c + glow] = new() { AlbedoColor = new(c), Roughness = 1, EmissionEnabled = glow > 0, Emission = new(c), EmissionEnergyMultiplier = glow };

    // ---- each tick ----

    /// <summary>Gives every projectile a body, and takes it away when it has gone.</summary>
    public void Ticked()
    {
        foreach (var p in World.Context.Projectiles) if (!_shots.ContainsKey(p.Id)) { var n = Body(p.Kind); if (World.Context.Find(p.From) is Enemy { Boss: true }) n.Scale = Vector3.One * 2.1f; AddChild(n); _shots[p.Id] = (n, p.Kind); n.Position = Conv.View(p.At); }
        _gone.Clear(); foreach (var id in _shots.Keys) if (!World.Context.Projectiles.Exists(p => p.Id == id)) _gone.Add(id);
        foreach (var id in _gone) { _shots[id].Node.QueueFree(); _shots.Remove(id); }
    }

    static Node3D Body(string kind)
    {
        var n = new Node3D(); void Box(float size, string c, float glow, Vector3 at, float turn) => n.AddChild(new MeshInstance3D { Mesh = CubeMesh, MaterialOverride = Painted(c, glow), Position = at, Scale = Vector3.One * size, Rotation = new(turn, turn, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        switch (kind)
        {
            case "spit": n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .26f, Height = .52f, RadialSegments = 6, Rings = 3 }, MaterialOverride = Painted("9ad13c", .6f) }); break;
            case "stone": Box(.34f, "b5603a", 0, Vector3.Zero, .5f); Box(.24f, "e3b780", 0, new(.09f, .1f, .04f), 1.1f); Box(.22f, "86422a", 0, new(-.1f, -.08f, .1f), .2f); break;
            case "bolt": Box(.26f, "e8f6ff", 2.2f, Vector3.Zero, .6f); Box(.16f, "8f9be8", 1.8f, new(0, 0, .26f), .2f); Box(.1f, "7fd4ff", 1.8f, new(0, 0, .46f), .9f); break;
            case "bolt.great": Box(.46f, "e8f6ff", 2.4f, Vector3.Zero, .6f); Box(.3f, "8f9be8", 2, new(.1f, .1f, .42f), .2f); Box(.2f, "7fd4ff", 2, new(-.1f, 0, .74f), .9f); break;
            case "bolt.rain": Box(.28f, "dff6ff", 1.6f, Vector3.Zero, .6f); Box(.2f, "4fb4ff", 1.6f, new(0, 0, .2f), .3f); Box(.12f, "2f8fe0", 1.4f, new(0, 0, .38f), .8f); break;
            case "bolt.rain.great": Box(.56f, "dff6ff", 1.6f, Vector3.Zero, .6f); Box(.42f, "4fb4ff", 1.6f, new(.12f, .1f, .34f), .3f); Box(.32f, "4fb4ff", 1.6f, new(-.14f, -.06f, .36f), 1.1f); Box(.2f, "2f8fe0", 1.4f, new(0, 0, .7f), .8f); break;
            case "quarrel": { var q = BoxModel.Create("weapon.quarrel"); q.Scale = Vector3.One * 1.3f; n.AddChild(q); break; }
            case "burr": Box(.3f, "7a5a86", .3f, Vector3.Zero, .6f); Box(.24f, "e8b04a", .8f, Vector3.Zero, .1f); break;
            case "knife": { var k = BoxModel.Create("weapon.twinblade"); k.Rotation = new(-Mathf.Pi / 2, 0, 0); k.Scale = Vector3.One * .8f; n.AddChild(k); break; }
            default: { var a = BoxModel.Create("weapon.arrow"); a.Scale = Vector3.One * (kind == "arrow" ? 1.1f : 1.5f); n.AddChild(a); break; }
        }
        return n;
    }

    // ---- each frame ----

    public void Draw(float alpha, float delta)
    {
        foreach (var p in World.Context.Projectiles)
        {
            if (!_shots.TryGetValue(p.Id, out var s)) continue; var at = Conv.View(p.Previous).Lerp(Conv.View(p.At), alpha); s.Node.Position = at; if (p.Kind == "stone") s.Node.Rotation = new(World.Context.Tick * .21f, World.Context.Tick * .13f, 0); if (p.Kind is "spit" or "stone") continue;
            var way = Conv.View(p.Velocity); if (way.LengthSquared() > 1 && MathF.Abs(way.Normalized().Y) < .99f) s.Node.LookAt(at + way); if (p.Kind.StartsWith("bolt", StringComparison.Ordinal)) s.Node.RotateObjectLocal(Vector3.Forward, World.Context.Tick * .3f + alpha * .3f);
            if (_beat || p.Kind is "bolt.great" or "arrow.pin") Cubes.Trail(at, p.Kind switch { "bolt" or "bolt.great" => Spark, "bolt.rain" or "bolt.rain.great" => Drops, "quarrel" => Steel, "arrow.pin" => Leaf, "arrow.heavy" => Gold, "knife" => Steel, _ => Gold }, p.Kind is "bolt.great" or "bolt.rain.great" ? .2f : p.Kind is "arrow" or "quarrel" ? .06f : .1f);
        }
        _pulse += delta; _beat = _pulse > .033f; if (_beat) _pulse = 0;
        for (int i = _stuck.Count - 1; i >= 0; i--) { var (n, left) = _stuck[i]; left -= delta; if (left <= 0) { n.QueueFree(); _stuck.RemoveAt(i); } else { if (left < .3f) n.Scale = Vector3.One * (left / .3f); _stuck[i] = (n, left); } }
        foreach (var a in World.Context.Actors) if (a is Hero h && View(h.Id) is { } v) Around(h, v, delta);
        _gone.Clear(); foreach (var (id, c) in _rain) if (World.Context.Find(id) is not Hero { RainLeft: > 0 }) { c.Size -= delta * 2.5f; if (c.Size <= 0) { c.Node.QueueFree(); _gone.Add(id); } else c.Node.Scale = Vector3.One * c.Size; }
        foreach (var id in _gone) _rain.Remove(id);
        for (int i = _bursts.Count - 1; i >= 0; i--) { var c = _bursts[i]; c.Age += delta; c.Left -= delta; if (c.Left <= 0) { c.Node.QueueFree(); _bursts.RemoveAt(i); } else c.Node.Scale = Vector3.One * MathF.Min(1, MathF.Min(c.Age * 5, c.Left * 5)); }
    }

    void Around(Hero h, ActorView v, float delta)
    {
        v.Fade(h.HiddenLeft > 0 ? .62f : 0); if (v.Actor is Hero && h.Riding is { } m) View(m.Id)?.Fade(h.HiddenLeft > 0 ? .62f : 0); else if (h.Companion is { } pal) View(pal.Id)?.Fade(0);
        var at = v.Feet; float lift = h.Riding is null ? 0 : 1.1f;
        if (h.HiddenLeft > 0 && _beat) Cubes.Drift(at + Vector3.Up * (.5f + lift), .5f, 1, Smoke, .2f);
        if (h.HawkLeft > 0 && _beat && h.HawkLeft % .2f < .04f) Cubes.Sparkle(at + Vector3.Up * (1.2f + lift), 1, Gold);
        if (h.RainLeft <= 0) return;
        if (!_rain.TryGetValue(h.Id, out var c)) { _rain[h.Id] = c = new() { Node = Heap("cfd6ee", 2.2f), Size = .05f }; AddChild(c.Node); c.Node.Position = at + Vector3.Up * 6.2f; }
        c.Size = MathF.Min(1, c.Size + delta * 3); c.Node.Scale = Vector3.One * c.Size; c.Node.Position = c.Node.Position.Lerp(at + Vector3.Up * 6.2f, 1 - MathF.Exp(-5 * delta));
        if (_beat) Cubes.Shower(c.Node.Position, at.Y, HeroSystem.RainReachOf(h) * .8f, 7, Drops);
    }

    static Node3D Heap(string colour, float size)
    {
        var n = new Node3D(); foreach (var (x, y, z, s) in new[] { (0f, 0f, 0f, 1.1f), (1f, -.1f, .2f, .8f), (-1.1f, -.05f, -.1f, .85f), (.3f, .1f, .9f, .75f), (-.4f, 0f, -.9f, .8f), (.6f, .35f, -.3f, .7f), (-.5f, .3f, .4f, .6f), (1.7f, -.2f, -.4f, .5f), (-1.8f, -.2f, .4f, .5f) })
            n.AddChild(new MeshInstance3D { Mesh = CubeMesh, MaterialOverride = Painted(colour, .25f), Position = new Vector3(x, y, z) * size * .6f, Scale = new Vector3(s, s * .6f, s) * size * .8f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return n;
    }

    // ---- events ----

    /// <summary>The sound of an action starting, and anything that shows before it lands. Returns false for actions that are not a class's own.</summary>
    public bool Began(ActionStarted a, ActorView v)
    {
        string id = a.Action.Value; string? swing = id.StartsWith("attack.bow", StringComparison.Ordinal) ? "swing.bow" : id.StartsWith("attack.staff", StringComparison.Ordinal) || id.StartsWith("attack.lantern", StringComparison.Ordinal) ? "swing.staff" : id.StartsWith("attack.blades", StringComparison.Ordinal) || id.StartsWith("attack.sickle", StringComparison.Ordinal) ? "swing.blades" : null;
        if (id.StartsWith("attack.crossbow", StringComparison.Ordinal)) return true;          // there is no string to draw: only the shot is heard
        if (swing is not null) { Sound.PlayAt(swing, v.Feet, 1, a.Windup); return true; }
        if (id is "skill.downburst" && v.Actor is Hero h)
        {
            var at = World.Context.Find(h.Focus) is { } foe ? Conv.View(foe.Feet) : v.Feet + Conv.View(h.Forward) * 7; var c = new Cloud { Node = Heap("4a4468", 2.4f), Left = a.Windup + .5f }; AddChild(c.Node); c.Node.Position = at + Vector3.Up * 6; _bursts.Add(c);
        }
        return false;
    }

    public void See(ISimEvent e, bool mine)
    {
        switch (e)
        {
            case ShotLoosed s:
                {
                    var at = Conv.View(s.At); Sound.PlayAt(s.Kind switch { "bolt" or "bolt.great" or "bolt.rain" or "bolt.rain.great" => "shot.bolt", "knife" => "shot.knife", "arrow" or "quarrel" => "shot.arrow", _ => "shot.heavy" }, at);
                    if (s.Kind.StartsWith("bolt", StringComparison.Ordinal)) Cubes.Burst(at, Conv.View(s.Way) * 4, 6, 2.5f, .1f, s.Kind.StartsWith("bolt.rain", StringComparison.Ordinal) ? Drops : Spark, 1.4f, .3f); else if (s.Kind is not ("arrow" or "quarrel" or "knife")) Cubes.Burst(at, Conv.View(s.Way) * 5, 8, 2, .1f, Gold, .9f, .3f);
                    if (mine) Camera.Kick(s.Kind is "arrow" or "quarrel" or "bolt" or "bolt.rain" ? .8f : 2.2f); break;
                }
            case ShotEnded s: Ended(s); break;
            case Arced a: { var from = Conv.View(a.A); var to = Conv.View(a.B); Cubes.Lightning(from, to, Spark, .15f); Cubes.Burst(to, Vector3.Zero, 10, 5, .13f, Spark, 1.6f, .35f); break; }
            case Blinked b:
                {
                    var from = Conv.View(b.A) + Vector3.Up; var to = Conv.View(b.B) + Vector3.Up; Cubes.Lightning(from, to, Spark, .2f); Cubes.Lightning(from + Vector3.Up * 7, from, Spark, .22f);
                    Cubes.Burst(to, Vector3.Up, 18, 5, .16f, Violet, 1.2f, .45f); break;
                }
        }
    }

    void Ended(ShotEnded s)
    {
        var at = Conv.View(s.At); bool flesh = s.Struck != EntityId.None;
        switch (s.Kind)
        {
            case "bolt": Cubes.Burst(at, Vector3.Up, 9, 4, .13f, Spark, 1.5f, .35f); Sound.PlayAt("hit.bolt", at); return;
            case "bolt.great": Cubes.Burst(at, Vector3.Up * 2, 22, 7, .2f, Spark, 1.6f, .5f); Cubes.Ring(at, 2.4f, 18, Violet, 1.2f, .14f); Sound.PlayAt("hit.bolt", at, 1.4f); return;
            case "bolt.rain": Cubes.Burst(at, Vector3.Up * 1.5f, 11, 3.5f, .12f, Drops, .9f, .45f); Sound.PlayAt("hit.bolt", at, .8f); return;
            case "bolt.rain.great": Cubes.Burst(at, Vector3.Up * 3, 30, 6, .18f, Drops, 1, .6f); Cubes.Ring(at, 3.4f, 28, Drops, .8f, .14f); Sound.PlayAt("hit.bolt", at, 1.2f); return;
            case "arrow.pin" when flesh:
                Cubes.Burst(at, Vector3.Up, 12, 4, .14f, Leaf, .6f, .5f); if (World.Context.Find(s.Struck) is { } foe) for (int i = 0; i < 4; i++) { float t = i * Mathf.Tau / 4 + .4f; Stick(Conv.View(foe.Feet) + new Vector3(MathF.Cos(t), .35f, MathF.Sin(t)) * (foe.HalfWidth + .25f), new(-MathF.Cos(t) * .5f, -1, -MathF.Sin(t) * .5f), 1.2f, 2.6f, "arrow.pin"); } return;
        }
        if (flesh) return;
        if (_shots.TryGetValue(s.Shot, out var shot)) Stick(at, -shot.Node.GlobalTransform.Basis.Z, 1, 2.5f, s.Kind); Sound.PlayAt("hit.arrow", at, .7f); Cubes.Puff(at, Vector3.Zero, 3, .08f);
    }
    void Stick(Vector3 at, Vector3 way, float size, float seconds, string kind) { if (_stuck.Count > 40) { _stuck[0].Node.QueueFree(); _stuck.RemoveAt(0); } var n = Body(kind); AddChild(n); n.Position = at; if (MathF.Abs(way.Normalized().Y) < .99f) n.LookAt(at + way); foreach (var c in n.GetChildren()) if (c is Node3D m) m.Scale *= size; _stuck.Add((n, seconds)); }

    /// <summary>Rings, claps and clouds. Returns false for waves that are not a class's own.</summary>
    public bool Wave(Shockwave s, float near)
    {
        var at = Conv.View(s.At);
        switch (s.Kind)
        {
            case "skill.hawkeye": Cubes.Ring(at, s.Radius, 26, Gold, 1.1f, .14f); Cubes.Sparkle(at + Vector3.Up, 26, Gold); return true;
            case "skill.thunderstep": Cubes.Ring(at, s.Radius, 34, Spark, 1.4f, .18f); Camera.Jolt(.3f * near); Camera.Kick(5 * near); return true;
            case "skill.downburst":
                for (int i = 0; i < 3; i++) Cubes.Lightning(at + new Vector3(i * 1.1f - 1.1f, 6, (i % 2) * 1.2f - .6f), at + new Vector3(i * 1.4f - 1.4f, 0, 1.2f - (i % 2) * 2), Spark, .24f);
                Cubes.Ring(at, s.Radius, 60, Grass, 0, .32f); Cubes.Ring(at, s.Radius * .7f, 34, Spark, 1.4f, .2f); Camera.Jolt(.45f * near); Camera.Kick(5 * near); return true;
            case "skill.mending_rain": Cubes.Ring(at, s.Radius, 40, Drops, .8f, .14f); return true;
            case "skill.smoke_fold": Cubes.Drift(at + Vector3.Up * .7f, 1.1f, 46, Smoke, .42f); return true;
        }
        return false;
    }
}
