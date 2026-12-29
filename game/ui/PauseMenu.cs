using System;
using Godot;
using Saddlewild.Game.Play;

namespace Saddlewild.Game.Ui;

/// <summary>Pause, the main comfort options and the list of controls. Works with a pad, keys or a mouse. Choices are kept in user://options.cfg.</summary>
public sealed partial class PauseMenu : PanelContainer
{
    const string Path = "user://options.cfg";
    readonly ConfigFile _file = new(); Button _first = null!; VBoxContainer _controls = null!; public PlayerInput Input = null!;
    LineEdit _address = null!; Button _open = null!; Control _joinRow = null!; Button _leave = null!;
    /// <summary>Whether this is someone else's world, and whether friends may join this one.</summary>
    public bool Joined, IsOpen;
    public event Action? Resume, Unstick, OpenWorld, LeaveWorld; public event Action<string>? Join, Named; public event Action<string, float>? Changed;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; Visible = false; SetAnchorsAndOffsetsPreset(LayoutPreset.Center); GrowHorizontal = GrowDirection.Both; GrowVertical = GrowDirection.Both;
        var box = new StyleBoxFlat { BgColor = new("2a2350") }; box.SetCornerRadiusAll(22); box.SetContentMarginAll(34); AddThemeStyleboxOverride("panel", box);
        var theme = new Theme { DefaultFont = Hud.Weight(550), DefaultFontSize = 24 };
        StyleBoxFlat B(string c, string? edge = null) { var s = new StyleBoxFlat { BgColor = new(c) }; s.SetCornerRadiusAll(12); s.SetContentMarginAll(12); if (edge is not null) { s.SetBorderWidthAll(4); s.BorderColor = new(edge); } return s; }
        theme.SetStylebox("normal", "Button", B("443c69")); theme.SetStylebox("hover", "Button", B("544b7d")); theme.SetStylebox("pressed", "Button", B("5e558a")); theme.SetStylebox("focus", "Button", B("00000000", "ffce4a")); Theme = theme;
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 48); AddChild(row);
        var left = new VBoxContainer { CustomMinimumSize = new(430, 0) }; left.AddThemeConstantOverride("separation", 12); row.AddChild(left);
        var title = new Label { Text = "Saddlewild" }; title.AddThemeFontSizeOverride("font_size", 46); left.AddChild(title);
        _first = Push(left, "Keep riding", () => Resume?.Invoke());
        _file.Load(Path);
        Slide(left, "Sound", "volume", 0, 1, .8f); Slide(left, "Look speed", "look", .3f, 2.5f, 1); Slide(left, "Text size", "text", .85f, 1.4f, 1);
        Tick(left, "Look up is down", "invert", false); Tick(left, "Less camera motion", "calm", false); Tick(left, "Captions for sounds", "captions", false); Tick(left, "Full screen", "full", false);
        var right = new VBoxContainer { CustomMinimumSize = new(400, 0) }; right.AddThemeConstantOverride("separation", 12);
        _controls = new VBoxContainer(); _controls.AddThemeConstantOverride("separation", 4); right.AddChild(_controls);
        var called = new HBoxContainer(); called.AddChild(new Label { Text = "Your name", CustomMinimumSize = new(170, 0) }); var name = new LineEdit { Text = Online.Name, MaxLength = Sim.Net.Protocol.MaxNameLength, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        name.TextChanged += t => { Online.Name = t.Trim() is { Length: > 0 } n ? n : "Rider"; Named?.Invoke(Online.Name); _file.SetValue("online", "name", t); _file.Save(Path); }; called.AddChild(name); right.AddChild(called);
        _open = Push(right, "Let friends join", () => OpenWorld?.Invoke()); _leave = Push(right, "Go back to my own world", () => LeaveWorld?.Invoke());
        var join = new HBoxContainer(); _joinRow = join; _address = new LineEdit { PlaceholderText = "Friend's address", SizeFlagsHorizontal = SizeFlags.ExpandFill, Text = _file.GetValue("online", "address", "").AsString() }; join.AddChild(_address); right.AddChild(join);
        void Go() { if (_address.Text.Trim() is not { Length: > 0 } a) { _address.GrabFocus(); return; } _file.SetValue("online", "address", a); _file.Save(Path); Join?.Invoke(a); }
        Push(join, "Join", Go); _address.TextSubmitted += _ => Go();
        Push(left, "I'm stuck: back to the campfire", () => { Unstick?.Invoke(); Resume?.Invoke(); }); Push(left, "Quit", () => GetTree().Quit());
        row.AddChild(right);
    }
    static Button Push(Container to, string text, Action act) { var b = new Button { Text = text, Alignment = HorizontalAlignment.Left }; b.Pressed += act; to.AddChild(b); return b; }
    void Set(string key, float v) { _file.SetValue("options", key, v); _file.Save(Path); Changed?.Invoke(key, v); }
    float Get(string key, float otherwise) => (float)_file.GetValue("options", key, otherwise).AsDouble();
    void Slide(Container to, string text, string key, float low, float high, float usual)
    {
        var r = new HBoxContainer(); r.AddChild(new Label { Text = text, CustomMinimumSize = new(170, 0) }); var s = new HSlider { MinValue = low, MaxValue = high, Step = .05, Value = Get(key, usual), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        s.ValueChanged += v => Set(key, (float)v); r.AddChild(s); to.AddChild(r);
    }
    void Tick(Container to, string text, string key, bool usual) { var c = new CheckButton { Text = text, ButtonPressed = Get(key, usual ? 1 : 0) > .5f }; c.Toggled += on => Set(key, on ? 1 : 0); to.AddChild(c); }
    /// <summary>Sends every stored option out once, at the start.</summary>
    public void Announce() { foreach (var (k, d) in new[] { ("volume", .8f), ("look", 1f), ("text", 1f), ("invert", 0f), ("calm", 0f), ("captions", 0f), ("full", 0f) }) Changed?.Invoke(k, Get(k, d)); }

    public void Open()
    {
        foreach (var c in _controls.GetChildren()) c.QueueFree();
        void Line(string what, string key) { var r = new HBoxContainer(); r.AddChild(new Label { Text = what, SizeFlagsHorizontal = SizeFlags.ExpandFill }); var l = new Label { Text = key }; l.AddThemeColorOverride("font_color", new("ffce4a")); r.AddChild(l); _controls.AddChild(r); }
        Line("Move", Input.UsingPad ? "Left stick" : "WASD"); Line("Look", Input.UsingPad ? "Right stick" : "Mouse");
        foreach (var d in PlayerInput.Defaults) if (d.Button is not (Sim.Core.Buttons.SwapPrev or Sim.Core.Buttons.SwapNext or Sim.Core.Buttons.Interact)) Line(d.Name, Input.Label(d.Button));
        _open.Visible = !Joined && !IsOpen; _leave.Visible = Joined; _joinRow.Visible = !Joined; Visible = true; _first.GrabFocus();
    }
}
