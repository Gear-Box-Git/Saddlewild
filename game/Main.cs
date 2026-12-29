using System;
using Godot;
using Saddlewild.Game.World;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game;

/// <summary>Starts the game. "-- --smoke" runs the rules for a moment without graphics and quits; the build checks use it.</summary>
public partial class Main : Node3D
{
    public override void _Ready()
    {
        if (OS.GetCmdlineUserArgs() is ["--view" or "--ride", ..]) { AddChild(new World.Tour()); return; }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--smoke") < 0) { AddChild(new Play.FieldGame()); return; }
        var (world, hero, _) = FirstField.Create();
        for (int i = 0; i < 600; i++) { hero.Input = new((uint)i, i == 5 ? Buttons.Whistle : i % 90 == 0 ? Buttons.Attack : 0, new(0, -1), 0, 0); world.Step(); }
        bool moved = hero.Feet.Z < -10 && hero.Riding is not null;
        GD.Print(moved ? $"SMOKE OK after {world.Context.Tick} ticks" : $"SMOKE FAILED: hero at {hero.Feet}");
        GetTree().Quit(moved ? 0 : 1);
    }
}
