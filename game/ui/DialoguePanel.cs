using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Quests;

namespace Saddlewild.Game.Ui;

/// <summary>A conversation: who speaks, one line at a time, then up to four answers. Works with pad, keys and mouse.</summary>
public sealed partial class DialoguePanel : Control
{
    public Hero Hero = null!; public IContentDb Content = null!; public float TextScale = 1;
    /// <summary>Node name, and place in its list of choices or -1.</summary>
    public event Action<string, int>? Answered;
    PanelContainer _box = null!; Label _who = null!, _line = null!, _more = null!; VBoxContainer _choices = null!; TalkNode? _node; int _at; float _shown, _wait;
    public bool Open => Visible;
    /// <summary>Out of sight and deaf while the pause menu is up.</summary>
    public bool Paused { get; set { field = value; Modulate = new(1, 1, 1, value ? 0 : 1); foreach (var c in _choices.GetChildren()) if (c is Button b) b.Disabled = value; if (!value && _choices.GetChildCount() > 0) ((Button)_choices.GetChild(0)).GrabFocus(); } }

    static StyleBoxFlat Card(string c, int margin, string? edge = null) { var s = new StyleBoxFlat { BgColor = new(c) }; s.SetCornerRadiusAll(18); s.SetContentMarginAll(margin); if (edge is not null) { s.SetBorderWidthAll(4); s.BorderColor = new(edge); } return s; }

    public override void _Ready()
    {
        Visible = false; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore;
        _box = new() { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = 1, AnchorBottom = 1, GrowHorizontal = GrowDirection.Both, GrowVertical = GrowDirection.Begin, OffsetBottom = -48, CustomMinimumSize = new(980, 0) };
        _box.AddThemeStyleboxOverride("panel", Card("2a2350", 30)); AddChild(_box); var rows = new VBoxContainer(); rows.AddThemeConstantOverride("separation", 14); _box.AddChild(rows);
        rows.AddChild(_who = new()); rows.AddChild(_line = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new(920, 84) }); rows.AddChild(_choices = new()); _choices.AddThemeConstantOverride("separation", 8);
        rows.AddChild(_more = new() { HorizontalAlignment = HorizontalAlignment.Right });
        foreach (var (l, w, c) in new[] { (_who, 650, "ffce4a"), (_line, 500, "ffffff"), (_more, 550, "b7aee0") }) { l.AddThemeFontOverride("font", Hud.Weight(w)); l.AddThemeColorOverride("font_color", new(c)); }
    }

    public void Show(NpcDef who, TalkNode node)
    {
        _node = node; _at = 0; Visible = true; _who.Text = Words.Of(Content, who.NameKey); Line();
    }
    public void Close() { Visible = false; _node = null; }

    void Line()
    {
        _who.AddThemeFontSizeOverride("font_size", (int)(28 * TextScale)); _line.AddThemeFontSizeOverride("font_size", (int)(28 * TextScale)); _more.AddThemeFontSizeOverride("font_size", (int)(20 * TextScale));
        foreach (var c in _choices.GetChildren()) { _choices.RemoveChild(c); c.QueueFree(); }
        _line.Text = Words.Of(Content, _node!.Lines[_at]); _line.VisibleCharacters = 0; _line.CustomMinimumSize = new(920, 84); _shown = 0; _wait = .15f; _more.Text = " ";
    }
    void Finished()
    {
        _line.VisibleCharacters = -1; bool last = _at == _node!.Lines.Count - 1; int n = 0;
        if (last && _node.Choices is { } all)
            for (int i = 0; i < all.Count; i++)
            {
                if (!When.All(all[i].When, Hero.Facts)) continue; int pick = i; string name = _node.Name;
                var b = new Button { Text = Words.Of(Content, all[i].TextKey), Alignment = HorizontalAlignment.Left }; b.AddThemeFontOverride("font", Hud.Weight(600)); b.AddThemeFontSizeOverride("font_size", (int)(25 * TextScale));
                b.AddThemeStyleboxOverride("normal", Card("443c69", 12)); b.AddThemeStyleboxOverride("hover", Card("544b7d", 12)); b.AddThemeStyleboxOverride("pressed", Card("5e558a", 12)); var f = Card("00000000", 12, "ffce4a"); f.DrawCenter = false; b.AddThemeStyleboxOverride("focus", f);
                b.Pressed += () => Answered?.Invoke(name, pick); _choices.AddChild(b); if (n++ == 0) b.GrabFocus();
            }
        if (n > 0) _line.CustomMinimumSize = new(920, 0);        // answers need the room, and the speaker should stay in sight
        _more.Text = n > 0 ? "Choose an answer" : last ? _node.Then is null ? "Press to finish" : "Press to go on" : "Press to go on";
    }
    bool Typing => _line.VisibleCharacters >= 0;

    public override void _Process(double delta)
    {
        if (!Visible || Paused || _node is null) return;
        _wait -= (float)delta; if (!Typing) return;
        _shown += (float)delta * 55; _line.VisibleCharacters = (int)_shown; if (_shown >= _line.Text.Length) Finished();
    }

    /// <summary>One press: finish the line, go to the next, or leave.</summary>
    public void Press()
    {
        if (_node is null || _wait > 0) return;
        if (Typing) { Finished(); _wait = .1f; return; }
        if (_at < _node.Lines.Count - 1) { _at++; Line(); return; }
        if (_choices.GetChildCount() == 0) Answered?.Invoke(_node.Name, -1);
    }
    public override void _Input(InputEvent e)
    {
        if (!Visible || Paused || _choices.GetChildCount() > 0 && !Typing) return;
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept")) { Press(); GetViewport().SetInputAsHandled(); }
    }
}
