using System;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Quests;

namespace Saddlewild.Game.Ui;

/// <summary>Top right: the pinned quest, its present step, how many are done, and how far away the place is.</summary>
public sealed partial class QuestCard : Control
{
    public Hero Hero = null!; public IContentDb Content = null!; public Camera3D Camera = null!; public float TextScale = 1, Down;
    /// <summary>How far down the right of the screen the card reaches, so that nothing else is put there.</summary>
    public float Bottom { get; private set; }
    QuestView? _view; System.Numerics.Vector2? _to; float _look, _glow; Font _font = null!, _bold = null!; readonly StyleBoxFlat _panel = new();
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; (_font, _bold) = (Hud.Weight(500), Hud.Weight(650)); _panel.SetCornerRadiusAll(16); }
    public void Glow() { _glow = 1; _look = 0; }
    public void Refresh(float delta)
    {
        _glow = MathF.Max(0, _glow - delta * .7f); if ((_look -= delta) <= 0) { _look = .2f; _view = QuestLog.Tracked(Content, Hero.Facts, Hero.Tracked); _to = _view is null ? null : QuestLog.Where(Content, _view); }
        QueueRedraw();
    }
    public override void _Draw()
    {
        Bottom = 0; if (_view is not { Now: { } step } v) return;
        const float w = 400, pad = 22; string text = Words.Of(Content, step.TextKey); float k = TextScale;
        float high = _font.GetMultilineStringSize(text, HorizontalAlignment.Left, w - pad * 2, 22).Y; int counts = 0; foreach (var g in v.Goals) if (g.Goal.Count > 1) counts++; if (step.AnyGoal) counts = 0; bool many = v.Goals.Count > 1 && !step.AnyGoal;   // when either will do, a row of squares would say that both are needed
        string? way = null; float turn = 0;
        if (_to is { } place) { var d = place - new System.Numerics.Vector2(Hero.Feet.X, Hero.Feet.Z); if (d.Length() > 25) { way = $"{MathF.Round(d.Length() / 10) * 10:0} m"; turn = Sim.Actors.Angles.Wrap(MathF.Atan2(-d.X, -d.Y) - Camera.GlobalRotation.Y); } }
        float h = 66 + high + (counts > 0 || many ? 30 : 0) + (way is null ? 0 : 34);
        Bottom = 36 + Down + h * k; DrawSetTransform(new(Size.X - 40 - w * k, 36 + Down), 0, Vector2.One * k); _panel.BgColor = new("2a2350"); _panel.SetBorderWidthAll(_glow > 0 ? 5 : 0); _panel.BorderColor = new(new Color("ffce4a"), _glow); DrawStyleBox(_panel, new(0, 0, w, h));
        DrawString(_bold, new(pad, 38), Words.Of(Content, v.Def.NameKey), HorizontalAlignment.Left, w - pad * 2, 25, new("ffce4a"));
        DrawMultilineString(_font, new(pad, 70), text, HorizontalAlignment.Left, w - pad * 2, 22, -1, new("ffffff")); float y = 56 + high + 22;
        if (counts > 0 || many)
        {   // a filled square for each one done, so progress can be read without reading
            float x = pad; if (many) { foreach (var g in v.Goals) { DrawRect(new(x, y - 14, 16, 16), new("80e5da"), g.Met); if (!g.Met) DrawRect(new(x, y - 14, 16, 16), new("80e5da"), false, 2); x += 26; } }
            else { var g = v.Goals[0]; for (int i = 0; i < Math.Min(g.Goal.Count, 12); i++) { DrawRect(new(x, y - 14, 16, 16), new("80e5da"), i < g.Have, i < g.Have ? -1 : 2); x += 24; } DrawString(_bold, new(x + 6, y + 1), $"{g.Have} of {g.Goal.Count}", HorizontalAlignment.Left, -1, 20, new("ffffff")); }
            y += 30;
        }
        if (way is null) return;
        var c = new Vector2(pad + 9, y - 6); Vector2 P(float a, float r) => c + new Vector2(-MathF.Sin(turn + a), -MathF.Cos(turn + a)) * r;
        DrawColoredPolygon([P(0, 12), P(2.5f, 11), P(MathF.PI, 4), P(-2.5f, 11)], new("ffce4a")); DrawString(_bold, new(pad + 30, y + 1), way, HorizontalAlignment.Left, -1, 20, new("ffffff"));
    }
}
