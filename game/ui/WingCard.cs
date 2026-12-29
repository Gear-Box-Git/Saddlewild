using System;
using Godot;
using Saddlewild.Sim.Actors;

namespace Saddlewild.Game.Ui;

/// <summary>Under the level card while riding a Hushwing: a pill for each wingbeat, and what to do about them.</summary>
public sealed partial class WingCard : Control
{
    static readonly Color Indigo = new("2a2350"), Dark = new("1a1535"), Gold = new("ffce4a"), Teal = new("80e5da"), Red = new("ff6b6b");
    public Hero Hero = null!; public Hud Hud = null!;
    Font _bold = null!; readonly StyleBoxFlat _box = new() { AntiAliasing = true }; float _shown, _pulse, _no; int _left = 5;

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _bold = Hud.Weight(650); }
    public void Refuse() => _no = 1;

    public void Refresh(float delta)
    {
        bool fly = Hero.Riding is { Kind.Wingbeats: > 0 }; _shown = Mathf.MoveToward(_shown, fly ? 1 : 0, delta * 5); _no = MathF.Max(0, _no - delta * 2);
        if (fly) { if (Hero.Riding!.Wingbeats != _left) { _pulse = 1; _left = Hero.Riding.Wingbeats; } } _pulse = MathF.Max(0, _pulse - delta * 4); Visible = _shown > 0; if (Visible) QueueRedraw();
    }

    public override void _Draw()
    {
        float k = Hud.TextScale; var m = Hero.Riding; int most = m?.Kind.Wingbeats is > 0 and var n ? n : 5; bool up = m is { Grounded: false, InWater: false };
        Color C(Color c) => new(c, c.A * _shown);
        void Panel(Rect2 r, Color c, int radius, Color? edge = null) { _box.BgColor = C(c); _box.SetCornerRadiusAll(radius); _box.SetBorderWidthAll(edge is null ? 0 : 4); if (edge is { } e) _box.BorderColor = C(e); DrawStyleBox(_box, r); }
        // The words change with the number left, so colour is never the only sign.
        string say = _left == 0 ? up ? "None left. Glide down and land" : "Land to get them back" : _left == 1 ? "One beat left" : up ? "Each beat gains height" : "Beat your wings to take off";
        DrawSetTransform(new(40, MathF.Max(36 + 122 * k, Hud.LeftTaken + 8)), 0, Vector2.One * k); Panel(new(0, 0, 402, 116), Indigo, 14, _no > 0 ? Red : _left <= 1 ? Gold : null);
        DrawString(_bold, new(24, 36), "Wingbeats", HorizontalAlignment.Left, -1, 25, C(Gold));
        for (int i = 0; i < most; i++) { float grow = i == _left || i == _left - 1 ? _pulse * 3 : 0; Panel(new(24 + i * 56 - grow, 50 - grow, 46 + grow * 2, 20 + grow * 2), i < _left ? _left == 1 ? Gold : Teal : Dark, 10); }
        DrawString(_bold, new(24, 98), say, HorizontalAlignment.Left, -1, 21, C(Colors.White)); DrawSetTransform(Vector2.Zero);
    }
}
