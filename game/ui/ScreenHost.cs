using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Play;

namespace Saddlewild.Game.Ui;

/// <summary>One full-screen menu. It is built afresh each time it opens, so it always shows the present state.</summary>
public abstract partial class Screen : Control
{
    public ScreenHost Host { get; internal set; } = null!;
    protected IBook Book => Host.Book;
    protected bool Pad => Host.Input.UsingPad;
    /// <summary>False when the world should stay visible behind.</summary>
    public virtual bool Covers => true;
    /// <summary>Makes the contents. The size is already right.</summary>
    public abstract void Build();
    /// <summary>What the buttons do now, for the prompt bar.</summary>
    public virtual (Act, string)[] Prompts() => [(Act.Accept, "Choose"), (Act.Back, "Close")];
    /// <summary>A button was pressed. Return true if it was used.</summary>
    public virtual bool Do(Act act) => false;
    /// <summary>Sees every press first, for binding keys.</summary>
    public virtual bool Grab(InputEvent e) => false;
    /// <summary>Where the prompt bar sits, as the middle of its bottom edge.</summary>
    public virtual Vector2 PromptAt => new(Size.X / 2, Size.Y - 34);
    protected static void Sound(string id) => UiKit.Sound?.Invoke(id);
    /// <summary>Tells the player why something was refused, or plays the sound for done.</summary>
    protected bool Tell(string? refused, string done = "ui.accept") { if (refused is null) { Sound(done); return true; } Host.Say(refused); Sound("ui.back"); return false; }
}

/// <summary>Opens the menus, moves between them, and turns pad, keys and mouse into the same few actions.</summary>
public sealed partial class ScreenHost : Control
{
    static readonly (string Id, string Name)[] Tabs = [("Map", "Map"), ("Bag", "Bag"), ("Smithy", "Smithy"), ("Craft", "Craft"), ("Stable", "Stable"), ("Skills", "Skills"), ("Journal", "Journal"), ("Friends", "Friends"), ("Settings", "Settings"), ("Menu", "Menu")];
    public PlayerInput Input { get; init; } = null!; public IBook Book { get; init; } = null!; public Options Options { get; init; } = null!; public Friends Friends { get; init; } = new();
    /// <summary>What the bell on the page called Toll can do.</summary>
    public TollOffer? Toll { get; set; }
    /// <summary>True while a menu is up. Whole says it covers the world, so the world need not be drawn.</summary>
    public event Action<bool, bool>? Shown; public event Action? Unstick, Quit;
    /// <summary>Set to one menu before the game has begun, when there is nothing else to show.</summary>
    public string? Only { get; init; }
    public Screen? Current { get; private set; } public string Name0 { get; private set; } = "";
    readonly PromptBar _prompts = new(); readonly PanelContainer _note = UiKit.Panel(14, UiKit.Indigo, 30); readonly Label _said = UiKit.Say("", 24); float _noteLeft; HBoxContainer? _tabs; Vector2 _builtFor; float _repeat;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Visible = false; MouseFilter = MouseFilterEnum.Stop; Keys();
        AddChild(_prompts); _prompts.Asked += a => Press(a); _note.AddChild(_said); _note.GrowHorizontal = GrowDirection.Both; _note.Visible = false; AddChild(_note);
    }
    /// <summary>W, A, S and D move through menus as the arrows do, and A on a pad chooses. Godot gives neither by itself.</summary>
    public static void Keys()
    {
        bool pad = false; foreach (var e in InputMap.ActionGetEvents("ui_accept")) if (e is InputEventJoypadButton { ButtonIndex: JoyButton.A }) pad = true; if (!pad) InputMap.ActionAddEvent("ui_accept", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 });
        foreach (var (name, key) in new[] { ("ui_up", Key.W), ("ui_down", Key.S), ("ui_left", Key.A), ("ui_right", Key.D) }) { bool has = false; foreach (var e in InputMap.ActionGetEvents(name)) if (e is InputEventKey k && k.PhysicalKeycode == key) has = true; if (!has) InputMap.ActionAddEvent(name, new InputEventKey { PhysicalKeycode = key }); }
    }

    Screen Make(string id) => id switch { "Bag" => new BagScreen(), "Smithy" => new SmithyScreen(), "Stable" => new StableScreen(), "Skills" => new SkillScreen(), "Craft" => new CraftScreen(), "Journal" => new JournalScreen(), "Map" => new MapScreen(), "Settings" => new SettingsScreen(), "Friends" => new FriendScreen(), "Trade" => new TradeScreen(), "Toll" => new TollScreen(), _ => new MenuScreen() };
    public void Open(string id)
    {
        bool fresh = !Visible; Drop(); Name0 = id; Visible = true; Current = Make(id); Current.Host = this; Show(Current); UiKit.Sound?.Invoke(fresh ? "ui.accept" : "ui.move"); Shown?.Invoke(true, Current.Covers);
    }
    void Show(Screen s)
    {
        AddChild(s); MoveChild(s, 0); s.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _builtFor = Size; Card.Quiet = true; s.Build(); BuildTabs(); Card.Quiet = false;
    }
    /// <summary>Builds the open screen again, after a change of text size or window.</summary>
    public void Rebuild() { if (Current is null) return; string id = Name0; Drop(); Current = Make(id); Current.Host = this; Name0 = id; Show(Current); }
    void Drop() { _tabs = null; if (Current is { } c) { RemoveChild(c); c.QueueFree(); } Current = null; }
    public void Close() { if (!Visible) return; Drop(); Visible = false; _note.Visible = false; UiKit.Sound?.Invoke("ui.back"); Shown?.Invoke(false, false); }
    public void AskUnstick() { Close(); Unstick?.Invoke(); }
    public void AskQuit() => Quit?.Invoke();
    /// <summary>A short line near the bottom, such as why something was refused.</summary>
    public void Say(string text) { _said.Text = text; _note.Visible = true; _noteLeft = 2.6f; _note.ResetSize(); }

    void BuildTabs()
    {
        _tabs?.QueueFree(); _tabs = null; if (Only is not null || Name0 is "Trade" or "Toll") return; _tabs = UiKit.Row(8); int size = UiKit.Scale > 1.15f ? 18 : 21;
        _tabs.AddChild(PromptBar.Key(PromptBar.Face(Act.Prev, Input.UsingPad), 18));
        foreach (var (id, name) in Tabs)
        {
            bool here = id == Name0; var b = new Button { Text = name, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }; b.AddThemeFontOverride("font", UiKit.Bold); b.AddThemeFontSizeOverride("font_size", UiKit.Size(size));
            foreach (string n in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) { var s = UiKit.Box(here ? UiKit.Gold : n == "normal" ? UiKit.Indigo : UiKit.Raised, 12, 8); s.ContentMarginLeft = s.ContentMarginRight = 14; b.AddThemeStyleboxOverride(n, s); }
            foreach (string n in (ReadOnlySpan<string>)["font_color", "font_hover_color", "font_pressed_color"]) b.AddThemeColorOverride(n, here ? UiKit.Indigo : UiKit.White); if (!here) b.Pressed += () => Open(id); _tabs.AddChild(b);
        }
        _tabs.AddChild(PromptBar.Key(PromptBar.Face(Act.Next, Input.UsingPad), 18)); Current!.AddChild(_tabs); _tabs.ResetSize(); _tabs.Position = new(Size.X - _tabs.GetCombinedMinimumSize().X - 40, 30); _tabsPad = Input.UsingPad;
    }
    bool _tabsPad;
    void Turn(int by) { int i = Array.FindIndex(Tabs, t => t.Id == Name0); Open(Tabs[((i < 0 ? 0 : i) + by + Tabs.Length) % Tabs.Length].Id); }

    static Act ActOf(InputEvent e) => e switch
    {
        InputEventJoypadButton j => j.ButtonIndex switch { JoyButton.A => Act.Accept, JoyButton.B => Act.Back, JoyButton.X => Act.Extra, JoyButton.Y => Act.Other, JoyButton.LeftShoulder => Act.Prev, JoyButton.RightShoulder => Act.Next, _ => 0 },
        InputEventKey k => k.PhysicalKeycode switch { Key.Enter or Key.KpEnter or Key.Space => Act.Accept, Key.Escape or Key.Backspace => Act.Back, Key.F => Act.Extra, Key.R => Act.Other, Key.Q or Key.Pageup => Act.Prev, Key.E or Key.Pagedown => Act.Next, _ => 0 },
        _ => 0,
    };

    public override void _Input(InputEvent e)
    {
        if (Current is null) return; if (Current.Grab(e)) { GetViewport().SetInputAsHandled(); return; }
        if (!e.IsPressed() || e.IsEcho()) return;
        // Letters belong to a name or address while one is being written.
        if (e is InputEventKey typed && GetViewport().GuiGetFocusOwner() is LineEdit) { if (typed.PhysicalKeycode == Key.Escape && Current.Do(Act.Back)) GetViewport().SetInputAsHandled(); return; }
        if (Input.Opens(e) is { } id && ActOf(e) != Act.Back) { GetViewport().SetInputAsHandled(); if (id == "Menu" || id == Name0) Close(); else if (Only is null) Open(id); return; }
        var a = ActOf(e); if (a != 0 && Press(a)) GetViewport().SetInputAsHandled();
    }
    bool Press(Act a)
    {
        if (Current is null) return false; if (Current.Do(a)) return true;
        switch (a)
        {
            case Act.Back: Close(); return true;
            case Act.Prev or Act.Next when Only is not null: return false;
            case Act.Prev: Turn(-1); return true;
            case Act.Next: Turn(1); return true;
            // A click on the prompt presses whatever is chosen. From a pad or key the card hears it itself.
            case Act.Accept: if (GetViewport().GuiGetFocusOwner() is Card { Disabled: false } c) { c.EmitSignal(BaseButton.SignalName.Pressed); return true; } return false;
            default: return false;
        }
    }

    public override void _Process(double step)
    {
        if (Current is null) return; if (Size != _builtFor) { Rebuild(); return; }
        if (_tabsPad != Input.UsingPad && Only is null) BuildTabs();
        _prompts.Show(Input.UsingPad, Current.Prompts()); var at = Current.PromptAt; _prompts.Position = at - new Vector2(_prompts.Size.X / 2, _prompts.Size.Y);
        if (_noteLeft > 0 && (_noteLeft -= (float)step) <= 0) _note.Visible = false; _note.Position = new(at.X - _note.Size.X / 2, at.Y - _prompts.Size.Y - 78); _note.Modulate = new(1, 1, 1, Mathf.Clamp(_noteLeft * 3, 0, 1));
        Scroll((float)step);
    }
    /// <summary>The right stick scrolls long lists.</summary>
    void Scroll(float delta)
    {
        float y = Godot.Input.GetJoyAxis(0, JoyAxis.RightY); if (MathF.Abs(y) < .25f) return; Node? n = GetViewport().GuiGetFocusOwner(); while (n is not null and not ScrollContainer) n = n.GetParent(); if (n is ScrollContainer s) s.ScrollVertical += (int)(y * 900 * delta);
    }
}

/// <summary>The short menu over the paused game.</summary>
public sealed partial class MenuScreen : Screen
{
    public override bool Covers => false;
    public override void Build()
    {
        var dim = new ColorRect { Color = new(UiKit.Dark, .55f), MouseFilter = MouseFilterEnum.Ignore }; dim.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(dim); AddChild(UiKit.Title("Saddlewild").At(44, 36));
        var list = UiKit.Column(14); var panel = UiKit.Panel(24).With(list).At(44, 150); AddChild(panel);
        var first = Card.Line("Keep riding", 480, Host.Close); list.AddChild(first);
        foreach (var (id, name) in new[] { ("Friends", "Play with friends"), ("Settings", "Settings and controls") }) list.AddChild(Card.Line(name, 480, () => Host.Open(id)));
        list.AddChild(Card.Line("I'm stuck: back to the campfire", 480, Host.AskUnstick)); list.AddChild(Card.Line("Quit", 480, Host.AskQuit)); first.GrabFocus();
    }
    public override (Act, string)[] Prompts() => [(Act.Accept, "Choose"), (Act.Back, "Keep riding")];
}
