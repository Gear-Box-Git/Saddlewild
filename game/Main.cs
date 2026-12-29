using System;
using System.Linq;
using Godot;
using Saddlewild.Game.World;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game;

/// <summary>Starts the game. "-- --smoke" runs the rules for a moment without graphics and quits; the build checks use it.</summary>
public partial class Main : Node3D
{
    /// <summary>A person chooses a class first. Recordings and measurements go straight to the field.</summary>
    void Begin()
    {
        var a = OS.GetCmdlineUserArgs(); if (a is ["--screens", ..]) { AddChild(new Ui.ScreenShots()); return; }
        var options = new Ui.Options(); if (a.Length > 0 || Play.Online.Kind is not null) { AddChild(new Play.FieldGame { Options = options }); return; }
        var saved = new System.Collections.Generic.Dictionary<Sim.Combat.HeroClass, int>(); Sim.Combat.HeroClass first = default; var newest = DateTime.MinValue;
        using (var store = new Sim.Save.SaveStore(ProjectSettings.GlobalizePath("user://saves")))
            foreach (var (_, found) in store.Characters.List().OrderBy(f => f.Found.Save?.SavedAt)) if (found.Save is { } s) { saved[s.Class] = s.Level; if (s.SavedAt > newest) (newest, first) = (s.SavedAt, s.Class); }
        var start = new Ui.ClassStart { Options = options, Saved = saved, First = first }; AddChild(start);
        start.Picked += kind => { RemoveChild(start); start.QueueFree(); Play.Online.Kind = kind; AddChild(new Play.FieldGame { Options = options }); };
    }

    public override void _Ready()
    {
        if (OS.GetCmdlineUserArgs() is ["--view" or "--ride", ..]) { AddChild(new World.Tour()); return; }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--smoke") < 0) { Begin(); return; }
        var (world, hero, _) = FirstField.Create();
        for (int i = 0; i < 600; i++) { hero.Input = new((uint)i, i == 5 ? Buttons.Whistle : i % 90 == 0 ? Buttons.Attack : 0, new(0, -1), 0, 0); world.Step(); }
        bool moved = hero.Feet.Z < -10 && hero.Riding is not null;
        GD.Print(moved ? $"SMOKE OK after {world.Context.Tick} ticks" : $"SMOKE FAILED: hero at {hero.Feet}");
        GetTree().Quit(moved ? 0 : 1);
    }
}
