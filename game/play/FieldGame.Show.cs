using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game.Play;

public sealed partial class FieldGame
{
    /// <summary>The "skills" and "saddle" recordings: three sturdy snappers, and each of the class's five moves in turn. Pictures are taken as each lands and a moment after.</summary>
    List<int>? _show; const int ShowEvery = 110, ShowFrom = 40;
    void StartShow(bool riding)
    {
        _show = []; _world.Context.Actors.RemoveAll(a => a is Enemy); while (_hero.Skills!.Raise(new("riding.saddle_strike"), _hero.Level) is null) { } var skills = _world.SkillsOf(_hero.Class); if (riding) MountSystem.Climb(_world.Context, _hero.Companion!, _hero); else { _world.Context.Actors.Remove(_hero.Companion!); _hero.Companion = null; }
        for (int i = 0; i < 3; i++) { var e = _world.AddEnemy("enemy.snapper", 9, _world.OnGround(_hero.Feet.X - 2.4f + i * 2.4f, _hero.Feet.Z - (skills[1].Far ? 9 : 4.5f)), 1); e.MaxHealth = e.Health = 9999; }
        for (int i = 0; i < 5; i++) { float land = i == 0 ? .3f : skills[i - 1].Windup; int at = ShowFrom + i * ShowEvery + (int)(land * 60); _show.Add(at + 3); _show.Add(at + 15); }
    }
    /// <summary>The "calm" and "foes" recordings. "calm" tires a hare and a boar and hums to the hare. "foes" lends the toolkit's moves to creatures there are models for, so that they can be looked at before a region needs them.</summary>
    void StartFoes(bool calm)
    {
        var w = _world; w.Context.Actors.RemoveAll(a => a is Enemy); w.Context.Actors.Remove(_hero.Companion!); _hero.Companion = null; _foes = calm ? 1 : 2; _bot!.Pack = -1; _hero.Yaw = 0; _camera.Yaw = 0;
        Enemy Add(string id, float x, float z, Func<EnemyDef, EnemyDef>? change = null) { var e = w.AddEnemy(id, 6, w.OnGround(_hero.Feet.X + x, _hero.Feet.Z + z), 1); e.Kind = change?.Invoke(e.Kind) ?? e.Kind; e.Yaw = MathF.PI; e.Mood = EnemyMood.Fight; e.Target = _hero; return e; }
        if (calm) { var hare = Add("enemy.fraught_hare", 0, -3.2f); hare.Health = hare.MaxHealth / 3; var boar = Add("enemy.fraught_boar", 4.5f, -5); boar.Health = boar.MaxHealth / 3; boar.AttackWait = 99; return; }
        AttackDef Of(EnemyDef k, string name, AttackStyle style, float range) => k.Attacks[0] with { Name = name, Style = style, Range = range, Lunge = 0, MinRange = 0, Cooldown = 1.5f, Radius = 2.4f, Windup = 1 };
        Add("enemy.snapper_bruiser", -4.5f, -9, k => k with { Attacks = [Of(k, "crack", AttackStyle.Line, 12) with { Linger = 4, Width = 2.4f }], Leash = 90 });
        Add("enemy.fraught_boar", 4.5f, -9, k => k with { Attacks = [Of(k, "dig", AttackStyle.Burrow, 16) with { Active = 2.2f, Speed = 8 }] });
        Add("enemy.reed_bandit", 0, -7, k => k with { Attacks = [Of(k, "leap", AttackStyle.Leap, 12) with { Active = .7f, PoseKey = "vault" }], Guard = new() });
    }
    int _foes;
    InputFrame ShowingFoes()
    {
        _hero.Health = _hero.MaxHealth; int t = _frame; return new(_world.Context.Tick, _foes == 1 && t is > 60 and < 64 ? Buttons.Interact : _foes == 2 && t % 40 < 3 ? Buttons.Attack : 0, default, _camera.Yaw, 0);
    }
    /// <summary>The "travel" recording: up the nearest cliff by hand, then off it with the glider.</summary>
    bool _travel;
    void StartTravel()
    {
        _travel = true; _show = [75, 110, 150, 190, 250, 330, 450, 560]; _hero.Level = 12; _world.Context.Actors.RemoveAll(a => a is Enemy or Mount); _hero.Companion = null; while (_hero.Skills!.Raise(new("adventure.climbing"), 12) is null) { }
        for (int ring = 10; ring < 900; ring += 6) for (int i = 0; i < 48; i++)
        {
            float x = MathF.Round(ring * MathF.Cos(i * .131f)), z = MathF.Round(ring * MathF.Sin(i * .131f)), low = _world.Terrain.GroundAt(x, z), up = _world.Terrain.GroundAt(x, z - 3) - low;
            if (low < _world.Terrain.WaterLevel || up is < 5 or > 9 || MathF.Abs(_world.Terrain.GroundAt(x, z - 6) - low - up) > 1 || MathF.Abs(_world.Terrain.GroundAt(x, z + 3) - low) > .6f) continue;
            GD.Print($"cliff of {up} m at {x}, {z}"); _hero.Place(_world.OnGround(x, z + 1), 0); _camera.Yaw = .5f; return;
        }
    }
    InputFrame Travelling()
    {
        int t = _frame; _hero.Health = _hero.MaxHealth; if (t == 400) { _hero.Place(_hero.Feet + new System.Numerics.Vector3(0, 30, 0), 0); _hero.Grounded = false; }
        Buttons b = t is > 45 and < 55 or > 415 and < 419 ? Buttons.Jump : 0; return new(_world.Context.Tick, b, t < 400 ? new(0, -1) : new(t > 520 ? .7f : 0, -.7f), _camera.Yaw, 0);
    }
    InputFrame Showing()
    {
        int t = _frame - ShowFrom, i = t / ShowEvery, into = t % ShowEvery; Buttons b = t < 0 ? 0 : i switch { 0 when into % 34 < 3 => Buttons.Attack, 1 when into < 3 => Buttons.Skill1, 2 when into < 3 => _hero.Riding is null ? Buttons.Skill2 : Buttons.AltSkill, 3 when into < 3 => Buttons.Skill3, 4 when into < 3 => Buttons.Skill4, _ => 0 };
        _hero.Health = _hero.MaxHealth; foreach (var a in _world.Context.Actors) if (a is Enemy e) { e.Health = e.MaxHealth; e.AttackWait = 1; }
        return new(_world.Context.Tick, b, default, _camera.Yaw, 0);
    }
}
