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
    InputFrame Showing()
    {
        int t = _frame - ShowFrom, i = t / ShowEvery, into = t % ShowEvery; Buttons b = t < 0 ? 0 : i switch { 0 when into % 34 < 3 => Buttons.Attack, 1 when into < 3 => Buttons.Skill1, 2 when into < 3 => _hero.Riding is null ? Buttons.Skill2 : Buttons.AltSkill, 3 when into < 3 => Buttons.Skill3, 4 when into < 3 => Buttons.Skill4, _ => 0 };
        _hero.Health = _hero.MaxHealth; foreach (var a in _world.Context.Actors) if (a is Enemy e) { e.Health = e.MaxHealth; e.AttackWait = 1; }
        return new(_world.Context.Tick, b, default, _camera.Yaw, 0);
    }
}
