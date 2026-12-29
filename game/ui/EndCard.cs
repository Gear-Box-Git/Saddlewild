using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Quests;

namespace Saddlewild.Game.Ui;

/// <summary>The end of the story: a few quiet pages over the square, then the credits. A press goes on; nothing is taken away, and the game carries on after.</summary>
public sealed partial class EndCard : Control
{
    const float Page = 8, Fade = 1;
    public Hero Hero = null!; public IContentDb Content = null!; public float TextScale = 1;
    readonly List<(string Text, int Size, bool Gold)[]> _pages = []; int _at; float _time, _dark, _wait; bool _due;
    Font _bold = null!, _font = null!;
    public bool Showing { get; private set; }

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; (_bold, _font) = (Hud.Weight(650), Hud.Weight(500)); }

    /// <summary>Shows it a moment after the last talk has closed.</summary>
    public void Begin() { _due = true; _wait = 2.5f; }

    int Sum(string start) => Content.All<EnemyDef>().Where(e => e.Id.Value.StartsWith(start, StringComparison.Ordinal)).Sum(e => Hero.Facts.Get("killed." + e.Id.Value));
    void Write()
    {
        string W(string k) => Words.Of(Content, k); string N(string k, int n) => string.Format(System.Globalization.CultureInfo.InvariantCulture, W(k), n); _pages.Clear();
        foreach (string k in new[] { "end.1", "end.2", "end.3" }) _pages.Add([(W(k), 40, false)]);
        int friends = Content.All<MountDef>().Count(m => Hero.Facts.Has("tamed." + m.Id.Value[6..])); var did = new List<(string, int, bool)>();
        if (Hero.Facts.Get("calmed.any") is > 0 and var calmed) did.Add((N("end.beasts", calmed), 32, false));
        if (Sum("enemy.keepguard") is > 0 and var guard) did.Add((N("end.guard", guard), 32, false));
        if (friends > 0) did.Add((N("end.friends", friends), 32, false));
        did.Add((W("end.stones"), 32, false)); _pages.Add([.. did]);
        _pages.Add([("SADDLEWILD", 84, true), (W("end.credits"), 26, false)]); _pages.Add([(W("end.thanks"), 44, true), (W("end.stay"), 30, false)]);
    }

    public void Refresh(float delta, bool busy)
    {
        if (_due && !busy && (_wait -= delta) <= 0) { _due = false; Write(); (_at, _time, Showing) = (0, 0, true); }
        _dark = Mathf.MoveToward(_dark, Showing ? 1 : 0, delta / 1.5f);
        if (!Showing && _dark <= 0) { if (Visible) Visible = false; return; }
        Visible = !busy; if (!busy && Showing && (_time += delta) > Page) Next(); QueueRedraw();
    }
    void Next() { _time = 0; if (++_at >= _pages.Count) Showing = false; }
    public override void _Input(InputEvent e)
    {
        if (!Showing || !Visible || _time < .5f || e.IsEcho()) return;
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept")) { Next(); GetViewport().SetInputAsHandled(); }
    }

    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero, Size), new(new Color("1a1535"), .78f * _dark)); if (!Showing || _at >= _pages.Count) return;
        float a = Mathf.Clamp(MathF.Min(_time / Fade, (Page - _time) / Fade), 0, 1) * _dark, wide = MathF.Min(1300, Size.X - 120), high = 0; var page = _pages[_at];
        (Font F, int S) Of(int i) => (page[i].Gold ? _bold : _font, (int)(page[i].Size * TextScale));
        float Tall(int i) { var (f, s) = Of(i); return f.GetMultilineStringSize(page[i].Text, HorizontalAlignment.Center, wide, s).Y; }
        for (int i = 0; i < page.Length; i++) high += Tall(i) + (i > 0 ? 26 : 0);
        float y = (Size.Y - high) / 2;
        for (int i = 0; i < page.Length; i++) { var (f, s) = Of(i); DrawMultilineString(f, new((Size.X - wide) / 2, y + f.GetAscent(s)), page[i].Text, HorizontalAlignment.Center, wide, s, -1, new(new Color(page[i].Gold ? "ffce4a" : "ffffff"), a)); y += Tall(i) + 26; }
    }
}
