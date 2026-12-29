using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>What a boss fight adds to the field: waves along the ground, marked landing spots, its bar, its music. Also the campfires.</summary>
public sealed partial class FieldGame
{
    const int WaveCubes = 84;
    sealed class Wave_ { public MultiMeshInstance3D Drawn = null!; public Vector3 At; public float Reach, Speed, Most; }
    sealed class Mark { public Decal Drawn = null!; public float Age, Whole, Radius; }
    readonly List<Wave_> _waves = []; readonly List<Mark> _marks = []; readonly List<Vector3> _campfires = []; BoxMesh? _waveCube; BossBar _bossBar = null!; Enemy? _boss; string _theme = "marrow_ford";
    static readonly Color[] Rubble = [new("b5603a"), new("cf8354"), new("e3b780"), new("86422a")], Earth = [new("9c6f3f"), new("7f5630"), new("b9cf4e"), new("8b7560")];

    /// <summary>Every kind of creature has its own voice: snapper.hurt, mother.hurt.</summary>
    static string Voice(Enemy e, string call) => e.Kind.Voice + "." + call;
    /// <summary>What flies off a creature is made of its own colours.</summary>
    Color[] Skin(Enemy e) => _views.TryGetValue(e.Id, out var v) ? v.Model.Chips : Earth;
    /// <summary>A sound of the boss's own, such as tidemaw.roar, or Mother Snapper's where it has none.</summary>
    string Boss(Enemy? e, string call) => e is not null && _sound.Has(Voice(e, call)) ? Voice(e, call) : "mother." + call;
    /// <summary>What a splash or a lobbed shot is made of.</summary>
    Color[] Splash => _boss is { } b && b.Kind.Voice != "mother" ? Skin(b) : Goo;
    /// <summary>Region and boss themes go by name: the region's, and the enemy's without "enemy.".</summary>
    string Theme(Enemy? boss)
    {
        if (boss is not null) { string own = boss.Def.Value["enemy.".Length..]; return _sound.HasTheme(own) ? own : "mother_snapper"; }
        if (--_heardIn < 0) { _heardIn = 60; if (_world.Terrain.Generator is ReachGenerator g) _region = g.RegionAt(_world.Terrain.Seed, _hero.Feet.X, _hero.Feet.Z); }
        string here = _region switch { Region.Fernreach => "fernreach", Region.Rustlands => "rustlands", Region.BelltideSea => "belltide", Region.Whitehorn => "whitehorn", Region.CopperholdKeep => "copperhold", Region.FarReach => "far_reach", _ => "marrow_ford" };
        return _sound.HasTheme(here) ? here : "marrow_ford";
    }
    int _heardIn; Region _region;

    void Watch(ActorView v)
    {
        if (v.Actor is not Enemy { Boss: true } e) return;
        v.Anim.Footfall += p => { if (v.SpeedNow < .5f) return; float near = Near(p, 22); _sound.PlayAt("bruiser.slam", p, .14f + .2f * near); _cubes.Puff(p, Vector3.Zero, 5, .2f); _camera.Jolt(.07f * near); };
        v.Anim.Cue += cue =>
        {
            if (cue != "hit" || !e.Alive || e.Attack is not { Style: AttackStyle.Strike } a) return;
            _sound.PlayAt(a.ArcDegrees >= 359 ? "bruiser.slam" : Boss(e, "bite"), v.Feet); _camera.Jolt(.22f * Near(v.Feet, 14));
            if (a.ArcDegrees >= 359) _cubes.Ring(v.Feet, a.Range, 50, Earth, 0, .3f); else _cubes.Burst(v.Feet - v.Basis.Z * 2.6f + Vector3.Up * .3f, Vector3.Up, 14, 5, .2f, Earth);
        };
    }
    float Near(Vector3 at, float within) => Mathf.Clamp(1 - at.DistanceTo(Conv.View(_hero.Feet)) / within, 0, 1);

    /// <summary>True if the event was one of these.</summary>
    bool SeeBoss(ISimEvent e)
    {
        switch (e)
        {
            case RingLaid r: LayWave(r); break;
            case PassageTaken p: TakePassage(p); break;
            case GroundMarked g: MarkGround(g); break;
            case Burst b: { var at = Conv.View(b.At); _cubes.Burst(at + Vector3.Up * .2f, Vector3.Up * 3, 26, 6, .24f, Splash); _cubes.Ring(at, b.Radius, 18, Splash, .3f, .2f); _sound.PlayAt(Boss(_boss, "splat"), at); _camera.Jolt(.16f * Near(at, 9)); break; }
            case PhaseBegan p when _views.TryGetValue(p.Enemy, out var v): v.Anim.PlayAction("alert"); _sound.PlayAt(Boss(v.Actor as Enemy, "roar"), v.Feet); _camera.Jolt(.45f * Near(v.Feet, 40)); _cubes.Ring(v.Feet, 5, 50, Earth, 0, .3f); _bossBar.Pulse(); break;
            case Toppled t when _views.TryGetValue(t.Enemy, out var v) && v.Actor is Enemy { Boss: false } dizzy: v.Anim.StopAction(); _sound.PlayAt(Voice(dizzy, "hurt"), v.Feet); _sound.PlayAt("hit.heavy", v.Feet); _camera.Jolt(.2f * Near(v.Feet, 14)); _cubes.Burst(v.Feet + Vector3.Up * .6f, Vector3.Up * 2, 16, 5, .22f, Earth); _hud.Pop(v.Feet + Vector3.Up * 1.9f, "Dazed!", "", Golden[0], 36); break;
            case Toppled t when _views.TryGetValue(t.Enemy, out var v): v.Anim.StopAction(); _sound.PlayAt(Boss(v.Actor as Enemy, "topple"), v.Feet); _camera.Jolt(.4f * Near(v.Feet, 30)); _camera.Kick(4); _cubes.Burst(v.Feet + Vector3.Up, Vector3.Up * 2, 30, 6, .28f, Earth); _hud.Pop(v.Feet + Vector3.Up * 3.4f, "Toppled!", "strike now", Golden[0], 46); break;
            case CampfireLit c when c.Hero == _hero.Id: _hud.Banner(_world.Context.Content.Get<TextDef>(_world.Context.Content.Get<SpotDef>(c.Spot).Location).Text, "You will wake at this fire"); _cubes.Sparkle(Conv.View(_hero.Feet), 26, Golden); _sound.Play("ui.accept"); break;
            default: return false;
        }
        return true;
    }

    void LayWave(RingLaid r)
    {
        _waveCube ??= new BoxMesh { Size = Vector3.One, Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1 } };
        var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = _waveCube, InstanceCount = WaveCubes }; var tint = _boss is { } b && b.Kind.Voice != "mother" ? Skin(b) : [new("c98a4a"), new("b9cf4e"), new("e6c98a")]; for (int i = 0; i < WaveCubes; i++) m.SetInstanceColor(i, _hud.Marks ? i % 4 < 2 ? Colors.White : new("1a1535") : tint[i % Math.Min(3, tint.Length)]);
        var w = new Wave_ { Drawn = new() { Multimesh = m, CustomAabb = new(new(-60, -10, -60), new(120, 20, 120)) }, At = Conv.View(r.At), Reach = r.Reach, Speed = r.Speed, Most = r.Speed < 0 ? 1 : r.Range }; w.Drawn.Position = w.At; AddChild(w.Drawn); _waves.Add(w);
        _sound.PlayAt(Boss(_boss, "ring"), w.At); _camera.Jolt(.5f * Near(w.At, 26)); _camera.Kick(5 * Near(w.At, 20)); if (r.Speed > 0) _cubes.Burst(w.At + Vector3.Up * .2f, Vector3.Up * 3, 24, 6, .3f, Earth);
    }

    /// <summary>What an order says stands over whoever gives it, for as long as the warning lasts.</summary>
    void SayAloud(Enemy e, AttackDef a, ActorView v)
    {
        if (a.Says is { } key) _hud.Pop(v.Feet + Vector3.Up * (e.Height + .7f), _world.Context.Content.Get<TextDef>(new(key)).Text, "", Golden[0], e.Boss ? 58 : 34);
    }

    string? PassagePrompt() => _world.Passages.Near(_world.Context, _hero) is { AskKey: { } key } ? _world.Context.Content.Get<TextDef>(new(key)).Text : null;
    void TakePassage(PassageTaken p)
    {
        if (_views.TryGetValue(p.Hero, out var v)) v.Anim.StopAction();
        if (!Mine(p.Hero)) return;
        _hud.Blink(); _camera.Snap(); _sound.PlayAt("hit.block", Conv.View(_hero.Feet), .5f);
    }

    void MarkGround(GroundMarked g)
    {
        var d = new Decal { TextureAlbedo = Ring, Size = new(g.Radius * 2, 3, g.Radius * 2), Position = Conv.View(g.At) + Vector3.Up * .4f, AlbedoMix = 1, UpperFade = .1f, LowerFade = .1f, CullMask = 1 }; AddChild(d); _marks.Add(new() { Drawn = d, Whole = g.Seconds, Radius = g.Radius });
    }

    void DrawBoss(float delta)
    {
        for (int k = _waves.Count - 1; k >= 0; k--)
        {
            var w = _waves[k]; w.Reach += w.Speed * delta; float left = (w.Most - w.Reach) * MathF.Sign(w.Speed); if (left <= 0) { w.Drawn.QueueFree(); _waves.RemoveAt(k); continue; }
            float high = .62f * Mathf.Clamp(left / 2.5f, 0, 1), wide = Mathf.Tau * w.Reach / WaveCubes * .82f;          // as high as a jump clears easily
            for (int i = 0; i < WaveCubes; i++)
            {
                float a = Mathf.Tau * i / WaveCubes, h = high * (.75f + .25f * MathF.Sin(i * 2.4f)); var at = new Vector3(MathF.Cos(a) * w.Reach, 0, MathF.Sin(a) * w.Reach);
                at.Y = Mathf.Clamp(_world.Terrain.GroundAt(w.At.X + at.X, w.At.Z + at.Z) - w.At.Y, -1.5f, 1.5f) + h / 2; w.Drawn.Multimesh.SetInstanceTransform(i, new(new Basis(Vector3.Up, -a) * Basis.FromScale(new(.55f, h, wide)), at));
            }
            if (_flicker % 2 == 0) { float a = GD.Randf() * Mathf.Tau; var at = w.At + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * w.Reach; _cubes.Puff(at, Vector3.Zero, 2, .16f); }
        }
        for (int k = _marks.Count - 1; k >= 0; k--)
        {
            var m = _marks[k]; m.Age += delta; float t = m.Age / m.Whole; if (t >= 1) { m.Drawn.QueueFree(); _marks.RemoveAt(k); continue; }
            m.Drawn.Modulate = new(1, 1, 1, .4f + .6f * t); float s = m.Radius * 2 * (.45f + .55f * MathF.Min(1, t * 2.2f)); m.Drawn.Size = new(s, 3, s);
        }
        Enemy? boss = null; foreach (var a in _world.Context.Actors) if (a is Enemy { Boss: true, Alive: true, Mood: EnemyMood.Alert or EnemyMood.Fight } b && (b.Feet - _hero.Feet).Length() < 60) boss = b;
        if (boss is not null) { _boss = boss; _bossBar.Show(boss, _world.Context.Content.Get<TextDef>(new(boss.Kind.NameKey)).Text); } else { if (_boss is { Alive: false }) _bossBar.Fallen(); else _bossBar.Leave(); _boss = null; }
        string theme = Theme(boss); if (theme != _theme) { _theme = theme; _sound.FadeTo(theme); }
        _bossBar.Refresh(delta); _hud.LeftTaken = _bossBar.LeftTaken;
    }
    /// <summary>In a boss fight the music's fight layer follows its phases.</summary>
    float BossMusic(float otherwise) => _boss is { Alive: true } b ? .25f + .375f * (b.Kind.PhaseAt(b.Health, b.MaxHealth) - 1) : otherwise;

    void Campfires()
    {
        foreach (var s in _world.Context.Content.All<SpotDef>()) if (s.Kind == SpotKind.Campfire) Campfire(new(s.Centre.X, 0, s.Centre.Y));
    }
}
