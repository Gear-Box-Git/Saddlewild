using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.World;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Play;

/// <summary>What the water does about whoever is in it: rings, splashes, bubbles and their sounds, and the change of light when the camera goes under.</summary>
public sealed partial class SeaView : Node3D
{
    public required SimContext World; public required SkyView Sky; public required TerrainView Land; public required CubeEffects Cubes; public required SoundBank Sound; public required Dictionary<EntityId, ActorView> Views;
    const int Most = 24; const float RingLife = 2.4f;
    struct Ring { public Vector2 At; public float Age, From, Grow, White; }
    sealed class Wet { public bool In; public float Next, Bubble; public int Seen; }
    readonly Ring[] _rings = new Ring[Most]; int _next, _turn; readonly Dictionary<EntityId, Wet> _wet = []; readonly List<EntityId> _gone = []; readonly Godot.Collections.Array _sent = [];
    SoundBank.LoopHandle? _hum; SimRandom _r = new(31); float _motes;
    static readonly Color[] Foam = [new("ffffff"), new("e6fbf7"), new("9fe3dd")], Bubble = [new("d8fff6"), new("ffffff"), new("a6ece4")];

    /// <summary>The lens is under water.</summary>
    public bool Under { get; private set; }
    float Level => World.World.WaterLevel;
    float R(float a, float b) => a + (b - a) * _r.NextFloat();

    public override void _Ready() { _hum = Sound.StartLoop("amb.underwater"); for (int i = 0; i < Most; i++) { _rings[i].Age = 99; _sent.Add(Vector4.Zero); } }

    void Spread(Vector3 at, float from, float grow, float white) { _rings[_next] = new() { At = new(at.X, at.Z), From = from, Grow = grow, White = white }; _next = (_next + 1) % Most; }

    public void Draw(Vector3 lens, float delta)
    {
        bool under = lens.Y < Level + .02f;
        if (under != Under) { Under = under; Sky.SetUnder(under); Land.UnderWater(under ? Level : -1000); }
        if (_hum is not null) _hum.Volume = under ? 1 : 0;

        _turn++;
        foreach (var (id, v) in Views) if (v.Actor is Hero { Riding: null } or Mount or Enemy) Swimmer(id, v, delta);
        _gone.Clear(); foreach (var (id, w) in _wet) if (w.Seen != _turn) _gone.Add(id); foreach (var id in _gone) _wet.Remove(id);

        int n = 0;
        for (int i = 0; i < Most; i++)
        {
            ref var r = ref _rings[i]; if (r.Age > RingLife) continue; r.Age += delta; float t = r.Age / RingLife;
            if (t < 1) _sent[n++] = new Vector4(r.At.X, r.At.Y, r.From + r.Grow * (1 - (1 - t) * (1 - t)), r.White * (1 - t));
        }
        Sky.Water.SetShaderParameter("ring_count", n); if (n > 0) Sky.Water.SetShaderParameter("rings", _sent);

        if (under && (_motes -= delta) < 0)
        {   // specks hanging in the water, which give a sense of moving through it
            _motes = .09f; var at = lens + new Vector3(R(-7, 7), R(-3, 3), R(-7, 7)); if (at.Y < Level - .3f) Cubes.Rise(at, 1, .25f, R(.03f, .07f), Level, Bubble);
        }
    }

    void Swimmer(EntityId id, ActorView v, float delta)
    {
        var a = v.Actor; float deep = Level - v.Feet.Y, tall = a.Height; bool wet = deep > .12f, top = wet && deep < tall * .8f;
        if (!_wet.TryGetValue(id, out var w)) _wet[id] = w = new() { In = wet }; w.Seen = _turn;
        bool big = a.HalfWidth > .7f; float wide = big ? 1.3f : .55f; var surface = v.Feet with { Y = Level };
        if (wet != w.In)
        {
            w.In = wet; float fall = MathF.Abs(a.Velocity.Y);
            if (wet && fall > 2.5f || !wet && fall > 5) { Splash(surface, big, Mathf.Clamp(fall / 10, .35f, 1.2f)); if (wet) Sound.PlayAt("water.splash", surface, big ? 1 : .7f); }
        }
        if (top && (w.Next -= delta) < 0)
        {
            float speed = v.SpeedNow; bool moving = speed > 1.2f; w.Next = moving ? Mathf.Clamp(1.9f / speed, .2f, .6f) : 1.5f + R(0, .4f);
            Spread(surface + (moving ? Conv.View(a.Forward) * wide * .9f : Vector3.Zero), wide, moving ? 1.5f + speed * .16f : 2.2f, moving ? .95f : .5f);
            if (speed > 5) { var back = -Conv.View(a.Velocity) * .22f; var side = Conv.View(new(-a.Forward.Z, 0, a.Forward.X)) * wide * .8f; for (int s = -1; s <= 1; s += 2) Cubes.Burst(surface + side * s, back + Vector3.Up * 2 + side * s * 1.2f, big ? 4 : 2, 1.6f, big ? .15f : .1f, Foam, .25f, .6f); }
        }
        if (deep > tall && a is Mount && (w.Bubble -= delta) < 0) { w.Bubble = R(.1f, .5f); Cubes.Rise(v.Feet + Conv.View(a.Forward) * 1.4f + Vector3.Up * .9f, 2, .2f, .1f, Level, Bubble); }
    }

    void Splash(Vector3 at, bool big, float hard)
    {
        Spread(at, big ? 1.2f : .4f, (big ? 5 : 3) * hard, 1); Spread(at, big ? .7f : .2f, (big ? 3.4f : 2) * hard, .8f);
        Cubes.Burst(at, Vector3.Up * 4 * hard, big ? 34 : 14, (big ? 6 : 4) * hard, big ? .22f : .14f, Foam, .25f, .9f);
    }

    public void See(ISimEvent e)
    {
        switch (e)
        {
            case Dived d when Views.TryGetValue(d.Mount, out var v):
                Sound.PlayAt("water.dive", v.Feet); Splash(v.Feet with { Y = Level }, true, .9f); Cubes.Rise(v.Feet, 22, 1.2f, .14f, Level, Bubble); break;
            case Surfaced s when Views.TryGetValue(s.Mount, out var v):
                Sound.PlayAt(s.Leapt ? "water.splash" : "water.surface", v.Feet); Splash(v.Feet with { Y = Level }, true, s.Leapt ? 1.2f : .5f); break;
            case ShellRaised s when Views.TryGetValue(s.Mount, out var v):
                v.Anim.PlayAction("shell_up", .06f, .12f, .1f); Sound.PlayAt("skill.shell_wall", v.Feet); Cubes.Sparkle(v.Feet + Conv.View(v.Actor.Forward) * 1.6f + Vector3.Up * .6f, 22, Shell); if (v.Feet.Y < Level) Spread(v.Feet, 1.3f, 3, .9f); break;
            case ShellDropped s when Views.TryGetValue(s.Mount, out var v): v.Anim.StopAction(); Sound.PlayAt("shell.down", v.Feet); break;
            case ShellStruck s when Views.TryGetValue(s.Mount, out var v):
                v.Anim.PlayAction("shell_block"); Sound.PlayAt("shell.block", v.Feet); Cubes.Burst(Conv.View(s.At), Conv.View(v.Actor.Forward) * 3 + Vector3.Up, s.Perfect ? 26 : 12, s.Perfect ? 7 : 5, .13f, Shell, .9f, .5f); break;
        }
    }
    static readonly Color[] Shell = [new("4fc792"), new("d8fff6"), new("9ff0cc")];
}
