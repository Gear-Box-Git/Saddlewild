using System.Collections.Generic;
using System.Linq;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>The campfire and the smith's yard offer what can be made there.</summary>
public sealed partial class FieldGame
{
    List<SpotDef>? _makers; bool _offered, _held, _wants;

    /// <summary>What the Interact button would open here, when nothing nearer wants it.</summary>
    string? Maker()
    {
        _makers ??= [.. _world.Context.Content.All<SpotDef>().Where(s => s.Kind is SpotKind.Campfire or SpotKind.Smith)]; if (_hero.Riding is not null || _fight > .1f) return null;
        foreach (var s in _makers) if (System.Numerics.Vector2.Distance(s.Centre, new(_hero.Feet.X, _hero.Feet.Z)) < (s.Kind == SpotKind.Smith ? 6 : 3.2f)) return s.Kind == SpotKind.Smith ? "See what the smith can make" : "Cook";
        return null;
    }
    /// <summary>Notices the press in the tick it happens, however slow the picture is.</summary>
    void Pressing(in InputFrame input) { bool down = (input.Held & Buttons.Interact) != 0; if (down && !_held && _offered) _wants = true; _held = down; }
    /// <summary>Once a frame, after the prompts: opens the crafting page if it was asked for.</summary>
    void Craft(bool offered) { _offered = offered && _bot is null && _reader is null; if (_wants && !_paused) _menu.Open("Craft"); _wants = false; }
}
