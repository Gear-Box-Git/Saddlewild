using System;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Ui;

/// <summary>Top right, only while it matters: how much of its special strength a mount has left, and how it gets it back. For the Cragram that is grip.</summary>
public sealed partial class MeterCard : Control
{
    static readonly Color Indigo = new("2a2350"), Dark = new("1a1535"), Gold = new("ffce4a"), Teal = new("80e5da"), Red = new("ff6b6b"), White = new("ffffff");
    public Hero Hero = null!; public float TextScale = 1, Down;
    readonly StyleBoxFlat _box = new() { AntiAliasing = true }; Font _bold = null!; float _alpha, _time, _linger, _empty; string _name = "", _hint = "";

    /// <summary>What the meter is called for each kind and how it refills. A kind without a line shows no card.</summary>
    static (string Name, string Hint)? About(MountKind k) => k switch { MountKind.Cragram => ("Grip", "Rest on a ledge to refill"), _ => null };
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _bold = Hud.Weight(650); }

    /// <summary>How much of the corner it takes up, for whatever stands below.</summary>
    public float Covers => Visible ? 132 * TextScale * _alpha : 0;

    public void Refresh(float delta)
    {
        _time += delta; var m = Hero.Riding; var about = m is null ? null : About(m.Kind.Kind); bool busy = m is { Doing: not MountDoing.None };
        _linger = busy ? 1.5f : about is null ? 0 : _linger - delta; bool on = Hero.Alive && about is not null && (busy || _linger > 0);          // it stays a moment, to be seen filling up again
        if (about is { } a) (_name, _hint) = a; _alpha = Mathf.MoveToward(_alpha, on ? 1 : 0, delta * 6);
        _empty = Mathf.MoveToward(_empty, m is { Meter: <= 0 } && busy ? 1 : 0, delta * 5); QueueRedraw();
    }

    public override void _Draw()
    {
        if (_alpha <= 0 || Hero.Riding is not { } m) return;
        float k = TextScale; Color C(Color c) => new(c, c.A * _alpha); bool low = m.Meter <= Cliffs.LowGrip, beat = low && (UiKit.Calm || _time * 3 % 1 < .6f);
        DrawSetTransform(new(Size.X - 40 - 400 * k, 36 + Down), 0, Vector2.One * k); _box.SetCornerRadiusAll(16); _box.BgColor = C(Indigo); _box.SetBorderWidthAll(beat ? 5 : 0); _box.BorderColor = C(_empty > 0 ? Red : Gold); DrawStyleBox(_box, new(0, 0, 400, 118));
        DrawString(_bold, new(22, 38), _name, HorizontalAlignment.Left, -1, 25, C(low ? Gold : White));
        DrawRect(new(22, 50, 356, 22), C(Dark)); DrawRect(new(22, 50, 356 * Mathf.Clamp(m.Meter, 0, 1), 22), C(low ? Gold : Teal));
        DrawString(_bold, new(22, 101), _hint, HorizontalAlignment.Left, 356, 21, C(White)); DrawSetTransform(Vector2.Zero);
    }
}
