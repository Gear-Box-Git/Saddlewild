using System;
using Godot;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--smoke") < 0) return;
        GD.Print($"SMOKE OK {SimConst.TicksPerSecond} ticks a second");
        GetTree().Quit();
    }
}
