using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Combat;

namespace Saddlewild.Game.Ui;

/// <summary>The shared look of every menu: colours, lettering, panels, cards and button prompts. Sizes are for a 1600 x 900 view.</summary>
public static class UiKit
{
    public static readonly Color Indigo = new("2a2350"), Dark = new("1a1535"), Raised = new("443c66"), Dim = new("37305c"), Gold = new("ffce4a"), Red = new("ff6b6b"), Teal = new("80e5da"), White = new("ffffff"), Soft = new("d3cee6"), Orange = new("ff9a56");
    /// <summary>The player's text size, 0.85 to 1.4. Screens read it as they are built.</summary>
    public static float Scale { get; set; } = 1;
    /// <summary>Plays an interface sound. Set by whoever owns the sound bank.</summary>
    public static Action<string>? Sound { get; set; }
    /// <summary>Stops menu movement that is only for show.</summary>
    public static bool Calm { get; set; }

    static FontVariation? _bold, _medium;
    public static Font Bold => _bold ??= Hud.Weight(650);
    public static Font Medium => _medium ??= Hud.Weight(520);
    public static int Size(int size) => Mathf.RoundToInt(size * Scale);

    public static Label Say(string text, int size, Color? colour = null, bool bold = true, bool wrap = false)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        l.AddThemeFontOverride("font", bold ? Bold : Medium); l.AddThemeFontSizeOverride("font_size", Size(size)); l.AddThemeColorOverride("font_color", colour ?? White); l.AddThemeConstantOverride("line_spacing", 0);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; } return l;
    }
    /// <summary>Lettering straight on a scene, with an indigo edge so it reads on anything.</summary>
    public static Label Title(string text, int size = 56, bool edge = false)
    {
        var l = Say(text, size); if (edge) { l.AddThemeConstantOverride("outline_size", 14); l.AddThemeColorOverride("font_outline_color", Indigo); } return l;
    }
    public static StyleBoxFlat Box(Color c, int radius = 18, int margin = 0, Color? edge = null, int width = 5)
    {
        var s = new StyleBoxFlat { BgColor = c, AntiAliasing = true }; s.SetCornerRadiusAll(radius); s.SetContentMarginAll(margin); if (edge is { } e) { s.SetBorderWidthAll(width); s.BorderColor = e; } return s;
    }
    public static PanelContainer Panel(int margin = 20, Color? colour = null, int radius = 20, bool hug = false) { var p = new HugPanel { Hug = hug, MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", Box(colour ?? Indigo, radius, margin)); return p; }
    public static VBoxContainer Column(int gap) { var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", gap); return v; }
    public static HBoxContainer Row(int gap) { var h = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; h.AddThemeConstantOverride("separation", gap); return h; }
    public static Control Gap(float w, float h) => new() { CustomMinimumSize = new(w, h), MouseFilter = Control.MouseFilterEnum.Ignore };
    public static TextureRect Icon(string name, float size, float alpha = 1) => new()
    {
        Texture = PixelIcons.Get(name), CustomMinimumSize = new(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = new(1, 1, 1, alpha), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
    };
    public static T At<T>(this T c, float x, float y, float w = 0, float h = 0) where T : Control { c.Position = new(x, y); if (w > 0 || h > 0) { c.CustomMinimumSize = new(w, h); c.Size = new(w, h); } return c; }
    public static T With<T>(this T c, params Node[] kids) where T : Node { foreach (var k in kids) c.AddChild(k); return c; }
    public static T Wide<T>(this T c) where T : Control { c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return c; }

    /// <summary>The indigo haze behind the menus that do not show the world.</summary>
    public static TextureRect Backdrop()
    {
        var g = new Gradient { Offsets = [0, .38f, .8f, 1], Colors = [new("3a3068"), new("463a80"), new("271e50"), new("221a48")] };
        var t = new TextureRect { Texture = new GradientTexture2D { Gradient = g, FillFrom = new(0, 0), FillTo = new(0, 1), Width = 4, Height = 256 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale }; t.SetAnchorsPreset(Control.LayoutPreset.FullRect); return t;
    }

    /// <summary>A hero with their class's weapons in hand.</summary>
    /// <param name="weapon">Model id to hold instead of the usual weapon.</param>
    public static BoxModel Hero(HeroClass kind, Saddlewild.Sim.Items.ItemDef? weapon = null, IReadOnlyList<Saddlewild.Sim.Items.WeaponCube>? cubes = null)
    {
        var h = BoxModel.Create("hero." + kind.ToString().ToLowerInvariant()); void Give(string id, string socket) => h.Attach(weapon is not null && id != "shield" ? Play.ItemLooks.Build(weapon, cubes ?? []) : BoxModel.Create("weapon." + id), socket);
        switch (kind)
        {
            case HeroClass.Warden: Give("mace", "hand_r"); Give("shield", "shield"); break;
            case HeroClass.Fletcher: Give("bow", "hand_l"); break;
            case HeroClass.Stormhand: Give("staff", "hand_r"); break;
            default: Give("twinblade", "hand_r"); Give("twinblade", "hand_l"); break;
        }
        return h;
    }
}

/// <summary>A panel that can shrink back to its contents after wrapped words have settled.</summary>
public sealed partial class HugPanel : PanelContainer
{
    public bool Hug; public override void _Process(double step) { if (Hug && Size.Y != GetCombinedMinimumSize().Y) ResetSize(); }
}

/// <summary>A panel you can choose with a pad, the arrow keys or the mouse. The chosen one always has a gold edge.</summary>
public sealed partial class Card : Button
{
    /// <summary>Put the contents here.</summary>
    public MarginContainer Body { get; } = new() { MouseFilter = MouseFilterEnum.Ignore };
    readonly StyleBoxFlat _calm, _lit; public event Action? Chosen;
    /// <summary>Keeps the gold edge when the focus moves elsewhere.</summary>
    public bool Marked { get => _marked; set { _marked = value; Restyle(); } }
    bool _marked;

    public Card() : this(new(0, 0)) { }
    public Card(Vector2 size, Color? colour = null, int margin = 14, int radius = 16, Color? edge = null)
    {
        CustomMinimumSize = size; var c = colour ?? UiKit.Raised; (_calm, _lit) = (UiKit.Box(c, radius), UiKit.Box(c.Lightened(.06f), radius, 0, edge ?? UiKit.Gold)); Restyle();
        foreach (string side in (ReadOnlySpan<string>)["left", "right", "top", "bottom"]) Body.AddThemeConstantOverride("margin_" + side, margin);
        AddChild(Body); Body.SetAnchorsPreset(LayoutPreset.FullRect); AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        FocusEntered += () => { Restyle(); if (!Quiet) UiKit.Sound?.Invoke("ui.move"); Chosen?.Invoke(); }; FocusExited += Restyle; MouseEntered += () => { if (!HasFocus()) GrabFocus(); };
        // The card grows with its contents when the lettering is large.
        Body.MinimumSizeChanged += Grow; _least = size;
    }
    readonly Vector2 _least; void Grow() { var m = Body.GetCombinedMinimumSize(); CustomMinimumSize = new(_least.X, MathF.Max(_least.Y, m.Y)); }
    /// <summary>Moves the focus without a sound, as a screen opens.</summary>
    public static bool Quiet { get; set; }
    void Restyle() { var s = HasFocus() || _marked ? _lit : _calm; foreach (string n in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled", "hover_pressed"]) AddThemeStyleboxOverride(n, s); }

    /// <summary>A card with one line of text, for plain lists.</summary>
    public static Card Line(string text, float width, Action press, int size = 24, float height = 58) { var c = new Card(new(width, height * MathF.Max(1, UiKit.Scale)), null, 10); c.Body.AddThemeConstantOverride("margin_left", 20); c.Body.AddChild(UiKit.Say(text, size, null, true, true)); c.Pressed += press; return c; }
}

/// <summary>What a menu can be asked to do, whatever the device.</summary>
public enum Act : byte { None, Accept, Back, Extra, Other, Prev, Next }

/// <summary>The white buttons in an indigo pill. Follows the device in use, and can be clicked.</summary>
public sealed partial class PromptBar : PanelContainer
{
    readonly HBoxContainer _row = UiKit.Row(12); (Act, string)[] _shown = []; bool _pad; public event Action<Act>? Asked;
    public PromptBar() { AddThemeStyleboxOverride("panel", UiKit.Box(UiKit.Indigo, 34, 12)); AddChild(_row); GrowHorizontal = GrowDirection.Both; GrowVertical = GrowDirection.Begin; }
    public static string Face(Act a, bool pad) => (a, pad) switch { (Act.Accept, true) => "A", (Act.Back, true) => "B", (Act.Extra, true) => "X", (Act.Other, true) => "Y", (Act.Prev, true) => "LB", (Act.Next, true) => "RB", (Act.Accept, _) => "ENTER", (Act.Back, _) => "ESC", (Act.Extra, _) => "F", (Act.Other, _) => "R", (Act.Prev, _) => "Q", _ => "E" };
    public void Show(bool pad, params (Act, string)[] what)
    {
        if (pad == _pad && what.AsSpan().SequenceEqual(_shown)) return; (_pad, _shown) = (pad, what); foreach (var c in _row.GetChildren()) { _row.RemoveChild(c); c.QueueFree(); }
        _row.AddChild(UiKit.Gap(4, 0)); foreach (var (a, text) in what) { _row.AddChild(Key(Face(a, pad))); var b = new Button { Text = text, FocusMode = FocusModeEnum.None, Flat = true, MouseDefaultCursorShape = CursorShape.PointingHand }; b.AddThemeFontOverride("font", UiKit.Bold); b.AddThemeFontSizeOverride("font_size", UiKit.Size(24)); foreach (string n in (ReadOnlySpan<string>)["font_color", "font_hover_color", "font_pressed_color"]) b.AddThemeColorOverride(n, n == "font_color" ? UiKit.White : UiKit.Gold); foreach (string n in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) b.AddThemeStyleboxOverride(n, new StyleBoxEmpty()); b.Pressed += () => Asked?.Invoke(a); _row.AddChild(b); _row.AddChild(UiKit.Gap(4, 0)); }
        Visible = what.Length > 0; ResetSize();
    }
    /// <summary>One white button face.</summary>
    public static PanelContainer Key(string face, int size = 22)
    {
        var k = new PanelContainer { CustomMinimumSize = new(44, 40), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter }; var s = UiKit.Box(UiKit.White, 20); s.ContentMarginLeft = s.ContentMarginRight = face.Length > 1 ? 14 : 4; k.AddThemeStyleboxOverride("panel", s);
        var l = UiKit.Say(face, size, UiKit.Indigo); l.HorizontalAlignment = HorizontalAlignment.Center; k.AddChild(l); return k;
    }
}
