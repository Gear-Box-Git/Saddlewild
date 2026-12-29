using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Play;

namespace Saddlewild.Game.Ui;

/// <summary>Sound, view, reading aids, and every control. Choices take effect and are saved at once.</summary>
public sealed partial class SettingsScreen : Screen
{
    static readonly string[] Pages = ["Controls", "Looking around", "Sound", "Reading and seeing", "Motion and flashes", "Difficulty"]; static int _page;
    /// <summary>Which page opens next time, for pictures.</summary>
    public static void StartAt(int page) => _page = page;
    readonly List<Card> _tabs = []; PanelContainer _panel = null!; VBoxContainer _list = null!; Card? _first; float _wide;
    // Set while waiting for a new button.
    (string Id, bool Pad)? _waiting; Label? _waitingLabel; float _waitLeft; bool _sure; Card? _waitingCard;

    public override void Build()
    {
        AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Settings").At(44, 36));
        var left = UiKit.Column(12); AddChild(UiKit.Panel(18).With(left).At(44, 130, 340)); for (int i = 0; i < Pages.Length; i++) { int page = i; var c = Card.Line(Pages[i], 304, () => _first?.GrabFocus()); c.Chosen += () => Fill(page); left.AddChild(c); _tabs.Add(c); }
        _wide = MathF.Min(1000, Size.X - 410 - 44); _panel = UiKit.Panel(18).At(410, 130, _wide, Size.Y - 130 - 130); AddChild(_panel);
        var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; _panel.AddChild(scroll); var inset = new MarginContainer(); inset.AddThemeConstantOverride("margin_right", 24); scroll.AddChild(inset.Wide()); inset.AddChild((_list = UiKit.Column(10)).Wide()); _tabs[_page].GrabFocus(); if (_again) { _again = false; _first?.GrabFocus(); }
    }
    void Fill(int page)
    {
        foreach (var t in _tabs) t.Marked = false; _tabs[page].Marked = true; if (_first is not null && page == _page) return; _page = page; _sure = false; _first = null;
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        switch (page)
        {
            case 0: Controls(); break;
            case 1: Slide("Mouse speed", "look", .3f, 2.5f); Slide("Stick speed", "stick", .3f, 2.5f); Switch("Look up is down", "invert"); Switch("Swap the sticks", "sticks"); Switch("Signs over places", "signs"); Switch("Full screen", "full"); Switch("Smooth out tearing", "vsync"); break;
            case 2: Slide("Everything", "volume", 0, 1); Slide("Music", "music", 0, 1); Slide("Effects", "effects", 0, 1); break;
            case 3: Slide("Text size", "text", .85f, 1.4f); Switch("Captions for sounds", "captions"); Switch("Bolder warning signs", "marks"); Slide("Brighter nights", "nights", 0, 1); Slide("Rain, mist and dust", "haze", .2f, 1); break;
            case 4: Switch("Less camera motion", "calm"); Slide("Camera shake", "shake", 0, 1); Switch("Softer flashes", "soft"); break;
            default: Levels(); break;
        }
    }
    Card Row(string name, float height = 58) { var c = new Card(new(_wide - 60, height * MathF.Max(1, UiKit.Scale)), null, 10); c.Body.AddThemeConstantOverride("margin_left", 20); c.Body.AddThemeConstantOverride("margin_right", 20); _list.AddChild(c); _first ??= c; return c; }

    static readonly (string Name, string About)[] Difficulties = [("Story", "You take a quarter of the damage and hit half as hard again"), ("Gentle", "You take about half the damage and hit a little harder"), ("Normal", "The game as it is meant to be"), ("Fierce", "You take half as much damage again and hit a little softer")];
    void Levels()
    {
        var cards = new List<Card>(); void Mark() { int at = (int)MathF.Round(Host.Options.Get("difficulty")); for (int i = 0; i < cards.Count; i++) cards[i].Marked = i == at; }
        for (int i = 0; i < Difficulties.Length; i++)
        {
            int level = i; var c = Row(Difficulties[i].Name, 92); var words = UiKit.Column(2); words.AddChild(UiKit.Say(Difficulties[i].Name, 26)); words.AddChild(UiKit.Say(Difficulties[i].About, 20, UiKit.Soft, true, true)); var row = UiKit.Row(18); row.AddChild(words.Wide()); var tick = UiKit.Say("", 21, UiKit.Gold); row.AddChild(tick); c.Body.AddChild(row); cards.Add(c);
            void Draw(string k, float v) { if (IsInstanceValid(tick) && k == "difficulty") { tick.Text = (int)MathF.Round(v) == level ? "Chosen" : ""; Mark(); } } Host.Options.Changed += Draw; tick.TreeExiting += () => Host.Options.Changed -= Draw; Draw("difficulty", Host.Options.Get("difficulty"));
            c.Pressed += () => { Host.Options.Set("difficulty", level); Sound("ui.accept"); };
        }
        _list.AddChild(UiKit.Say("Change this whenever you like. Creatures, experience and loot stay the same, and friends in one world can each play at their own.", 20, UiKit.Soft, true, true));
    }

    /// <summary>Shows the new text size on this very screen, with the same row still chosen.</summary>
    void Resize() { if (IsInsideTree() && UiKit.Scale != _scale) { _again = true; Host.Rebuild(); } }
    static bool _again; readonly float _scale = UiKit.Scale;

    void Slide(string name, string key, float low, float high)
    {
        var c = Row(name); var row = UiKit.Row(18); var bar = new Meter { CustomMinimumSize = new(360, 16), SizeFlagsVertical = SizeFlags.ShrinkCenter }; var value = UiKit.Say("", 22, UiKit.Soft); value.CustomMinimumSize = new(70, 0); value.HorizontalAlignment = HorizontalAlignment.Right; row.AddChild(UiKit.Say(name, 24).Wide()); row.AddChild(bar); row.AddChild(value); c.Body.AddChild(row);
        void Draw() { float v = Host.Options.Get(key); bar.Share = (v - low) / (high - low); value.Text = $"{v * 100:0}%"; }
        void Set(float v) { v = Mathf.Clamp(MathF.Round(v * 20) / 20, low, high); if (MathF.Abs(v - Host.Options.Get(key)) < .001f) return; Host.Options.Set(key, v); Draw(); Sound("ui.move"); }
        c.GuiInput += e =>
        {
            if (e.IsActionPressed("ui_left", true)) { Set(Host.Options.Get(key) - .05f); c.AcceptEvent(); if (key == "text") CallDeferred(nameof(Resize)); } else if (e.IsActionPressed("ui_right", true)) { Set(Host.Options.Get(key) + .05f); c.AcceptEvent(); if (key == "text") CallDeferred(nameof(Resize)); }
            else if (e is InputEventMouseButton { Pressed: false } && key == "text") CallDeferred(nameof(Resize));
            else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }) { float x = bar.GetLocalMousePosition().X; if (x > -30 && x < bar.Size.X + 30) Set(low + (high - low) * x / bar.Size.X); }
        };
        Draw();
    }
    void Switch(string name, string key)
    {
        var c = Row(name); var row = UiKit.Row(18); var state = UiKit.Say("", 22); state.HorizontalAlignment = HorizontalAlignment.Center; var pill = UiKit.Panel(4, UiKit.Dark, 14); pill.CustomMinimumSize = new(84, 0); pill.AddChild(state); row.AddChild(UiKit.Say(name, 24).Wide()); row.AddChild(pill); c.Body.AddChild(row);
        void Draw() { bool on = Host.Options.On(key); state.Text = on ? "On" : "Off"; state.AddThemeColorOverride("font_color", on ? UiKit.Indigo : UiKit.Soft); pill.AddThemeStyleboxOverride("panel", UiKit.Box(on ? UiKit.Gold : UiKit.Dark, 14, 4)); }
        c.Pressed += () => { Host.Options.Set(key, Host.Options.On(key) ? 0 : 1); Draw(); Sound("ui.accept"); }; Draw();
    }

    void Controls()
    {
        string group = ""; float cell = 190 * MathF.Max(1, .85f * UiKit.Scale);
        var head = UiKit.Row(12); head.AddChild(UiKit.Say("", 20).Wide()); foreach (string h in new[] { "Key or mouse", "Pad" }) { var l = UiKit.Say(h, 20, UiKit.Soft); l.HorizontalAlignment = HorizontalAlignment.Center; l.CustomMinimumSize = new(cell, 0); head.AddChild(l); } _list.AddChild(head);
        foreach (var control in ControlMap.All)
        {
            if (control.Group != group) _list.AddChild(UiKit.Say(group = control.Group, 24, UiKit.Gold));
            var row = UiKit.Row(12); _list.AddChild(row); row.AddChild(UiKit.Say(control.Name, 23).Wide());
            foreach (bool pad in new[] { false, true })
            {
                if (pad && control.Group == "Moving" && control.Button == 0) { var stick = UiKit.Say(Host.Options.On("sticks") ? "Right stick" : "Left stick", 20, UiKit.Soft); stick.HorizontalAlignment = HorizontalAlignment.Center; stick.CustomMinimumSize = new(cell, 0); row.AddChild(stick); continue; }
                var c = new Card(new(cell, 48 * MathF.Max(1, UiKit.Scale)), null, 6, 12); var l = UiKit.Say("", 21); l.HorizontalAlignment = HorizontalAlignment.Center; c.Body.AddChild(l); row.AddChild(c); _first ??= c; Write(l, control.Id, pad);
                c.Pressed += () => { _waiting = (control.Id, pad); (_waitingLabel, _waitingCard, _waitLeft) = (l, c, 6); l.Text = pad ? "Press a button" : "Press a key"; Sound("ui.accept"); };
            }
        }
        _list.AddChild(UiKit.Say("On a pad, one button can both interact, with a tap, and drink a potion, held down.", 20, UiKit.Soft, true, true));
    }
    void Write(Label l, string id, bool pad)
    {
        string code = Host.Input.Map.Code(id, pad); l.Text = code == "" ? "None" : Written(code, pad); l.AddThemeColorOverride("font_color", code == "" ? UiKit.Soft : UiKit.White);
    }
    static string Written(string code, bool pad) => (code, pad) switch { ("Mouse1", _) => "Left mouse", ("Mouse2", _) => "Right mouse", ("Mouse3", _) => "Middle mouse", ("L3", _) => "Left stick in", ("R3", _) => "Right stick in", ("UP", true) => "D-pad up", ("DOWN", true) => "D-pad down", ("LEFT", true) => "D-pad left", ("RIGHT", true) => "D-pad right", _ => PlayerInput.Face(code, pad) };

    public override bool Grab(InputEvent e)
    {
        if (_waiting is not { } w) return false;
        if (e is InputEventMouseMotion or InputEventJoypadMotion { AxisValue: < .5f } || !e.IsPressed() && e is not InputEventJoypadMotion || e.IsEcho()) return true;
        string code = PlayerInput.CodeOf(e, out bool pad); if (code == "") return true;
        if (pad != w.Pad) { if (code is "Escape" or "B" or "MENU") Done(null); return true; }
        if (!pad && code == "Escape") { Done(null); return true; }
        string? why = Host.Input.Map.Bind(w.Id, code, w.Pad, out string? swapped); Done(why, true); if (why is null) { Host.Input.Save(); if (swapped is not null) Host.Say($"Swapped with {swapped}"); } return true;
    }
    void Done(string? why, bool tell = false)
    {
        var card = _waitingCard; bool pad = _waiting?.Pad ?? false; _waiting = null; if (tell) Tell(why); else Sound("ui.back");
        int at = 0, n = 0; foreach (var c in Cells()) { if (c == card) at = n; n++; } _first = null; Fill(0); n = 0; foreach (var c in Cells()) if (n++ == at) { Card.Quiet = true; c.GrabFocus(); Card.Quiet = false; }
    }
    IEnumerable<Card> Cells() { foreach (var r in _list.GetChildren()) foreach (var c in r.GetChildren()) if (c is Card k) yield return k; }
    public override void _Process(double step) { if (_waiting is not null && (_waitLeft -= (float)step) < 0) Done(null); }

    bool InPanel => GetViewport().GuiGetFocusOwner() is { } f && _list.IsAncestorOf(f);
    public override bool Do(Act act)
    {
        if (act == Act.Back && InPanel) { _tabs[_page].GrabFocus(); return true; }
        if (act != Act.Other || _page != 0) return false;
        if (!_sure) { _sure = true; Host.Say("Press again to put every control back to normal"); return true; }
        Host.Input.Map.Reset(); Host.Input.Save(); _sure = false; _first = null; Fill(0); _tabs[0].GrabFocus(); Tell(null); return true;
    }
    public override (Act, string)[] Prompts() => _waiting is { } w ? [(Act.Back, "Leave as it is")] : InPanel ? _page == 0 ? [(Act.Accept, "Change"), (Act.Other, "Usual controls"), (Act.Back, "Back")] : [(Act.Accept, "Change"), (Act.Back, "Back")] : _page == 0 ? [(Act.Accept, "Choose"), (Act.Other, "Usual controls"), (Act.Back, "Close")] : [(Act.Accept, "Choose"), (Act.Back, "Close")];
}

/// <summary>A plain level bar.</summary>
public sealed partial class Meter : Control
{
    public float Share { get => _share; set { _share = Mathf.Clamp(value, 0, 1); QueueRedraw(); } } float _share; public Color Colour = UiKit.Teal; public float Was = -1;
    public Meter() => MouseFilter = MouseFilterEnum.Ignore;
    public override void _Draw() { DrawRect(new(Vector2.Zero, Size), UiKit.Dark); DrawRect(new(0, 0, Size.X * _share, Size.Y), Colour); if (Was >= 0) DrawRect(new(Size.X * Was - 1.5f, -4, 3, Size.Y + 8), UiKit.White); }
}
