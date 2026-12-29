using System;
using Godot;
using Saddlewild.Sim.Actors;

namespace Saddlewild.Game.Ui;

/// <summary>One boss's name and health across the top of the screen, notched where its phases change. The thin gold line fills as it nears toppling.</summary>
public sealed partial class BossBar : Control
{
    static readonly Color Indigo = new("2a2350"), Dark = new("1a1535"), Gold = new("ffce4a"), Red = new("ff6b6b"), White = new("ffffff");
    const float Wide = 640, Tall = 20;
    public Func<float> TextScale = () => 1;
    readonly StyleBoxFlat _panel = new(); Font _bold = null!; Enemy? _boss; string _name = ""; float _seen, _trail = 1, _pulse, _down; bool _on;

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _bold = Hud.Weight(650); _panel.SetCornerRadiusAll(14); }

    public void Show(Enemy boss, string name) { if (_boss != boss || !_on) { if (_seen <= 0) _trail = 1; _boss = boss; _name = name; _on = true; _down = 0; } }
    public void Leave() => _on = false;
    public void Fallen() { _on = false; _down = 2.2f; }
    public void Pulse() => _pulse = 1;

    public void Refresh(float delta)
    {
        _down = MathF.Max(0, _down - delta); _seen = Mathf.MoveToward(_seen, _on || _down > 0 ? 1 : 0, delta * 3); _pulse = MathF.Max(0, _pulse - delta * 1.2f);
        if (_boss is { } b) { float now = (float)b.Health / b.MaxHealth; _trail = now > _trail ? now : Mathf.MoveToward(_trail, now, delta * .16f); }
        if (_seen > 0) QueueRedraw(); else if (Visible && _boss is not null) { _boss = null; QueueRedraw(); }
    }

    /// <summary>Large text leaves no room beside the hero's own panel, so the bar goes below it.</summary>
    bool Under => Size.X / 2 - (Wide / 2 + 22) * TextScale() < 40 + 402 * TextScale() + 14;
    float Top => (Under ? 56 + 120 * TextScale() : 46) - 90 * (1 - _seen);
    /// <summary>How far down the left of the screen the bar reaches, or 0 when it is not there.</summary>
    /// <summary>Whether there is a boss to watch.</summary>
    public bool Showing => _boss is not null && _seen > 0;
    public float LeftTaken => _boss is not null && _seen > 0 && Under ? Top + 70 * TextScale() : 0;

    public override void _Draw()
    {
        if (_boss is not { } b || _seen <= 0) return;
        float k = TextScale(), w = Wide, share = (float)b.Health / b.MaxHealth;
        DrawSetTransform(new(Size.X / 2 - w / 2 * k, Top), 0, Vector2.One * k);
        _panel.BgColor = new(Indigo, .94f * _seen); _panel.SetBorderWidthAll(_pulse > 0 ? 5 : 0); _panel.BorderColor = new(Gold, _pulse); DrawStyleBox(_panel, new(-22, -14, w + 44, 84));
        DrawString(_bold, new(0, 20), _name, HorizontalAlignment.Left, -1, 27, new(White, _seen)); DrawString(_bold, new(0, 20), $"Level {b.Level}", HorizontalAlignment.Right, w, 20, new(Gold, _seen));
        DrawRect(new(0, 34, w, Tall), Dark); DrawRect(new(0, 34, w * _trail, Tall), new("ffd9c9")); DrawRect(new(0, 34, w * share, Tall), Red);
        if (b.Kind.Phases is { } phases) foreach (float p in phases) DrawRect(new(w * p - 2, 30, 4, Tall + 8), share > p ? White : new Color(White, .3f));
        if (b.Kind.Poise > 0 && b.Alive) { float full = b.StaggerLeft > .35f ? 1 : Mathf.Clamp(b.Poise / b.Kind.Poise, 0, 1); DrawRect(new(0, 58, w * full, 5), Gold); }
        DrawSetTransform(Vector2.Zero);
    }
}
