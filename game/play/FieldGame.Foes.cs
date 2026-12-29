using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game.Play;

/// <summary>What the enemy toolkit looks and sounds like, whatever creature uses it: marked strips, ground that goes on hurting, digging, shields, rousing, lost limbs, and calming.</summary>
public sealed partial class FieldGame
{
    sealed class Strip { public Decal Drawn = null!; public float Age, Whole; }
    sealed class Sore { public Decal Drawn = null!; public float Left, Whole, Radius; }
    readonly List<Strip> _strips = []; readonly List<Sore> _sores = []; readonly HashSet<EntityId> _under = []; readonly List<EntityId> _hummers = []; ImageTexture? _stripArt, _soreArt; float _foeBeat, _hummed;
    static readonly Color[] Plum = [new("7a4390"), new("57306a"), new("a45fc0")], Angry = [new("ff6b6b"), new("ff9a56"), new("ffce4a")], Shield = [new("cfd6ee"), new("8f9be8"), new("ffffff")];
    static readonly Color Danger = new("ff5742");

    static ImageTexture StripArt()
    {   // chevrons that point the way it will go, so it does not rest on colour alone
        var im = Image.CreateEmpty(64, 256, false, Image.Format.Rgba8);
        for (int y = 0; y < 256; y++) for (int x = 0; x < 64; x++) { bool edge = x < 4 || x > 59 || y < 4 || y > 251; im.SetPixel(x, y, new(1, .34f, .26f, edge ? 1 : (y + Math.Abs(x - 32)) % 40 < 14 ? .62f : .3f)); }
        return ImageTexture.CreateFromImage(im);
    }

    static ImageTexture SoreArt()
    {   // plum cubes with a ragged edge: a warning is a red ring, and this is not one
        var im = Image.CreateEmpty(128, 128, false, Image.Format.Rgba8); var r = new SimRandom(5); var cells = new float[256]; for (int i = 0; i < 256; i++) cells[i] = r.NextFloat();
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { int cx = x / 8, cy = y / 8; float c = cells[cy * 16 + cx], d = new Vector2(cx - 7.5f, cy - 7.5f).Length() / 7.5f; if (d > .84f + c * .2f) continue; var p = c < .33f ? Plum[1] : c < .8f ? Plum[0] : Plum[2]; im.SetPixel(x, y, p with { A = .82f }); }
        return ImageTexture.CreateFromImage(im);
    }

    EntityId _settled; float _settledUntil;
    /// <summary>While a beast listens, and for a moment after it settles, the camera drifts to one side so that the hero does not hide it.</summary>
    float? CalmBeside() => (Listener(_hero) ?? (_time < _settledUntil ? _world.Context.Find(_settled) : null)) is { } beast ? Angles.Of(beast.Feet - _hero.Feet) + .75f : null;

    /// <summary>True if the event was one of these, and nothing else needs to see it.</summary>
    bool SeeFoes(ISimEvent e)
    {
        switch (e)
        {
            case LineMarked l:
                {
                    var way = Conv.View(Angles.Forward(l.Yaw)); var d = new Decal { TextureAlbedo = _stripArt ??= StripArt(), Size = new(l.Width, 4, l.Length), Position = Conv.View(l.At) + way * (l.Length / 2) + Vector3.Up * .4f, Rotation = new(0, l.Yaw, 0), AlbedoMix = 1, UpperFade = .1f, LowerFade = .1f, CullMask = 1 };
                    AddChild(d); _strips.Add(new() { Drawn = d, Whole = l.Seconds }); break;
                }
            case LineStruck l:
                {
                    var way = Conv.View(Angles.Forward(l.Yaw)); var from = Conv.View(l.At); for (float at = 1; at <= l.Length; at += 1.4f) _cubes.Burst(from + way * at + Vector3.Up * .2f, Vector3.Up * 4, 6, 4, .24f, Earth);
                    float near = Near(from + way * Mathf.Clamp((Conv.View(_hero.Feet) - from).Dot(way), 0, l.Length), 10); _sound.PlayAt("foe.erupt", from + way * (l.Length / 2)); _camera.Jolt(.3f * near); break;
                }
            case PoolLaid p:
                {
                    var d = new Decal { TextureAlbedo = _soreArt ??= SoreArt(), Size = new(p.Radius * 2, 2.4f, p.Radius * 2), Position = Conv.View(p.At) + Vector3.Up * .3f, AlbedoMix = .9f, UpperFade = .1f, LowerFade = .1f, CullMask = 1 };
                    AddChild(d); _sores.Add(new() { Drawn = d, Left = p.Seconds, Whole = p.Seconds, Radius = p.Radius }); break;
                }
            case Burst { Kind: not "goo" } b: { var at = Conv.View(b.At); _cubes.Burst(at + Vector3.Up * .2f, Vector3.Up * 4, 34, 7, .28f, Earth); _cubes.Ring(at, b.Radius, 26, Earth, 0, .26f); _sound.PlayAt("foe.erupt", at); _camera.Jolt(.4f * Near(at, 14)); _camera.Kick(3 * Near(at, 8)); break; }
            case GuardBroken g when _views.TryGetValue(g.Enemy, out var v): if (v.Actor is Enemy { Kind.Guard: { } lost }) v.Bare = lost.Down; _cubes.Burst(v.Feet + Vector3.Up * (v.Actor.Height * .6f), Vector3.Up * 3, 26, 7, .2f, Shield, .5f); _sound.PlayAt("foe.guard_break", v.Feet); _camera.Jolt(.3f * Near(v.Feet, 14)); _hud.Pop(v.Feet + Vector3.Up * (v.Actor.Height + .6f), "Guard broken!", "strike now", Golden[0], 42); break;
            case FoesRoused r when _views.TryGetValue(r.Enemy, out var v): _cubes.Ring(v.Feet, 3, 36, Angry, .8f, .2f); break;
            case PartBroken p when _views.TryGetValue(p.Enemy, out var v) && v.Actor is Enemy big:
                if (p.Part < 0) break;
                _cubes.Burst(v.Feet + Vector3.Up * (big.Height * .6f), Vector3.Up * 4, 60, 8, .36f, Skin(big)); if (_sound.Has(Voice(big, "limb"))) _sound.PlayAt(Voice(big, "limb"), v.Feet); else { _sound.PlayAt("foe.guard_break", v.Feet); _sound.PlayAt(Voice(big, "hurt"), v.Feet); } _camera.Jolt(.5f * Near(v.Feet, 24)); _camera.Kick(5 * Near(v.Feet, 20));
                _hud.Pop(v.Feet + Vector3.Up * (big.Height + .5f), "Broken off!", "", Golden[0], 46); break;
            case CalmingBegan c when _views.TryGetValue(c.Beast, out var v): _sound.PlayAt("calm.hum", v.Feet); v.Anim.StopAction(); break;
            case CalmingBroke c: if (Mine(c.Hero)) { _hud.Refuse(c.Why); _sound.Play("ui.back", .7f); } if (_views.TryGetValue(c.Beast, out var b2)) b2.Anim.PlayAction("alert"); break;
            case BeastCalmed c when _views.TryGetValue(c.Beast, out var v):
                if (c.By == _hero.Id) { _settled = c.Beast; _settledUntil = _time + 2.5f; }
                _sound.PlayAt("calm.done", v.Feet); _cubes.Burst(v.Feet + Vector3.Up * (v.Actor.Height * .8f), Vector3.Up * 2, 18, 4, .14f, Plum); _cubes.Ring(v.Feet, 2.2f, 30, Mending, .9f); _cubes.Sparkle(v.Feet, 26, Mending); _hud.Pop(v.Feet + Vector3.Up * (v.Actor.Height + 1.5f), "Calmed", "", Mending[0], 46); break;
            default: return false;
        }
        return true;
    }

    /// <summary>What Interact would do for a fraught beast here, if anything.</summary>
    string? CalmPrompt() => _hero.Riding is null && !Humming(_hero) && CalmSystem.Near(_world.Context, _hero) is { } beast ? $"Hum to calm the {_world.Context.Content.Get<TextDef>(new(beast.Kind.NameKey)).Text.ToLowerInvariant()}" : null;
    /// <summary>On a joined machine nobody says who hums, so whoever faces a listening beast close by does.</summary>
    Enemy? Listener(Hero h) { foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true, Calm: > 0 } e && (e.Soother == h || e.Hummed && e.Soother is null && e.Target == h)) return e; return null; }
    bool Humming(Hero h) => Listener(h) is not null;

    void DrawFoes(float delta)
    {
        for (int i = _strips.Count - 1; i >= 0; i--) { var s = _strips[i]; s.Age += delta; if (s.Age >= s.Whole) { s.Drawn.QueueFree(); _strips.RemoveAt(i); } else s.Drawn.Modulate = new(1, 1, 1, .4f + .6f * s.Age / s.Whole); }
        bool beat = (_foeBeat += delta) > .06f; if (beat) _foeBeat = 0;
        for (int i = _sores.Count - 1; i >= 0; i--)
        {
            var s = _sores[i]; s.Left -= delta; if (s.Left <= 0) { s.Drawn.QueueFree(); _sores.RemoveAt(i); continue; }
            float t = MathF.Min(1, s.Left * 2); s.Drawn.Size = new(s.Radius * 2 * t, 2.4f, s.Radius * 2 * t); if (beat) { float a = GD.Randf() * Mathf.Tau, r = MathF.Sqrt(GD.Randf()) * s.Radius * t; _cubes.Sparkle(s.Drawn.Position + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r, 1, Plum); }
        }
        foreach (var a in _world.Context.Actors)
        {
            if (a is not Enemy e || !_views.TryGetValue(e.Id, out var v)) continue;
            bool under = e.Buried; v.Visible = !under;
            if (under) { if (_under.Add(e.Id)) { _sound.PlayAt("foe.dig", v.Feet); _cubes.Burst(v.Feet + Vector3.Up * .2f, Vector3.Up * 3, 24, 5, .26f, Earth); } if (beat) { _cubes.Puff(v.Feet, Vector3.Zero, 3, .3f); _cubes.Burst(v.Feet, Vector3.Up * 2, 2, 2, .3f, Earth); } } else _under.Remove(e.Id);
            if (!beat || under) continue;
            if (e.Guarding) { float w = (e.Kind.Guard?.Arc ?? 150) * MathF.PI / 360, off = Mathf.Lerp(-w, w, GD.Randf()); _cubes.Trail(v.Feet + Conv.View(Angles.Forward(e.Yaw + off)) * (e.HalfWidth + .5f) + Vector3.Up * (e.Height * (.25f + .6f * GD.Randf())), Shield, .12f); }
            if (e.Roused > 0) _cubes.Trail(v.Feet + Vector3.Up * (e.Height + .2f), Angry, .13f);
            if (e.Hummed && e.Alive) _cubes.Drift(v.Feet + Vector3.Up * e.Height, .4f, 1, Mending, .13f);
        }
        _hummers.Clear();
        foreach (var a in _world.Context.Actors) if (a is Hero h && _views.TryGetValue(h.Id, out var v)) { bool hums = Humming(h); if (hums) { _hummers.Add(h.Id); v.Offering = true; if (beat) _cubes.Drift(v.Feet + Vector3.Up * 1.6f, .3f, 1, Golden, .1f); } else if (v.Offering && _hummingViews.Contains(h.Id)) v.Offering = false; }
        _hummingViews.Clear(); _hummingViews.UnionWith(_hummers);
        if (_hummers.Count > 0 && (_hummed += delta) > 2.4f) { _hummed = 0; _sound.PlayAt("calm.hum", Conv.View(_world.Context.Find(_hummers[0])!.Feet)); } else if (_hummers.Count == 0) _hummed = 0;
    }
    readonly HashSet<EntityId> _hummingViews = [];
}
