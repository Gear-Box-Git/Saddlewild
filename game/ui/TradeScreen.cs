using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Items;

namespace Saddlewild.Game.Ui;

/// <summary>Your bag, what you offer, and what they offer. Nothing changes hands until both have agreed to the same table.</summary>
public sealed partial class TradeScreen : Screen
{
    enum Where { Bag, Mine, Theirs }
    static (Where Where, Guid Item) _last; TradeTable? _shown; int _bag; (Where Where, ItemInstance Item)? _at; VBoxContainer _about = null!;

    public override void Build()
    {
        var f = Host.Friends; _shown = f.Table; _bag = Book.Items.Version; AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Trade").At(44, 36)); if (_shown is not { } t) return;
        const float gap = 20, tall = 150; float wide = (Size.X - 88 - gap * 2) / 3, high = Size.Y - 130 - 130 - tall - gap; Card? first = null, wanted = null;
        void Shelf(int n, string title, string? under, IEnumerable<ItemInstance> what, Where where)
        {
            var list = UiKit.Column(10); var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; scroll.AddChild(list.Wide()); AddChild(UiKit.Panel(18).With(scroll).At(44 + n * (wide + gap), 130, wide, high));
            list.AddChild(UiKit.Say(title, 24, UiKit.Gold, true, true)); if (under is not null) list.AddChild(UiKit.Say(under, 21, UiKit.Teal, true, true)); var grid = new GridContainer { Columns = (int)((wide - 36 + 8) / 92) }; grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); list.AddChild(grid);
            foreach (var i in what)
            {
                var c = new Card(new(84, 84), null, 8, 12); BagScreen.Picture(c, ItemFace.Of(Book, i), i); c.Chosen += () => { _at = (where, i); _last = (where, i.Uid); About(); }; c.Pressed += () => Use(false); grid.AddChild(c); first ??= c; if (_last == (where, i.Uid)) wanted = c;
            }
        }
        AddChild(UiKit.Panel(18).With(_about = UiKit.Column(4)).At(44, 130 + high + gap, Size.X - 88, tall));
        Shelf(0, "In your bag", null, Book.Items.Bag.Where(i => !Book.Items.IsWorn(i.Uid) && Book.Items.Def(i) is not null).Select(i => i with { Count = i.Count - Offered(i.Uid) }).Where(i => i.Count > 0).OrderBy(i => Book.Items.Def(i) is { Slot: not null } ? 0 : 1).ThenByDescending(i => i.Rarity).ThenBy(i => i.Def.Value, StringComparer.Ordinal), Where.Bag);
        Shelf(1, "You give", t.Agreed ? "You have agreed" : null, t.Mine, Where.Mine); Shelf(2, $"{f.TradingWith} gives", t.TheyAgreed ? $"{f.TradingWith} has agreed" : null, t.Theirs, Where.Theirs); (wanted ?? first)?.GrabFocus(); if (first is null) About();
    }
    int Offered(Guid item) => _shown?.Mine.FirstOrDefault(m => m.Uid == item)?.Count ?? 0;

    void About()
    {
        foreach (var c in _about.GetChildren()) { _about.RemoveChild(c); c.QueueFree(); }
        if (_at is not { } at) { _about.AddChild(UiKit.Say("You have nothing to offer, but you can still be given something.", 22, UiKit.Soft, true, true)); return; }
        var i = at.Item; var face = ItemFace.Of(Book, i); _about.AddChild(UiKit.Say(face.Name + (i.Count > 1 ? $", {i.Count}" : ""), 28));
        if (face.Slot == "") { if (face.About != "") _about.AddChild(UiKit.Say(face.About, 21, UiKit.Soft, false, true)); return; }
        _about.AddChild(UiKit.Say($"{Book.Text("rarity." + i.Rarity.ToString().ToLowerInvariant())}. Level {i.Level} {face.Kind}{(i.Cubes.Count > 0 ? $", with {i.Cubes.Count} cubes" : "")}", 21, ItemLooks.Of(i.Rarity)));
        if (i.Traits is { Count: > 0 } gifts) _about.AddChild(UiKit.Say(string.Join("  ", gifts.Select(g => Book.Text("trait." + g.ToString().ToLowerInvariant()) + ".")), 20, UiKit.Teal, true, true));
    }
    /// <summary>One at a time, or all of them. From the table it goes back the same way.</summary>
    void Use(bool all)
    {
        if (_at is not { } at || at.Where == Where.Theirs) return; int now = Offered(at.Item.Uid), by = all ? at.Item.Count : 1; Sound("ui.move"); Host.Friends.Say(new OfferItem(at.Item.Uid, at.Where == Where.Bag ? now + by : now - by));
    }
    bool CanAgree => _shown is { Agreed: false } t && t.Mine.Count + t.Theirs.Count > 0;
    public override bool Do(Act act)
    {
        switch (act)
        {
            case Act.Extra: Use(true); return true;
            case Act.Other: if (CanAgree) { Sound("ui.accept"); Host.Friends.Say(new AgreeToTrade(_shown!.Version)); } return true;
            case Act.Prev or Act.Next: return true;          // other pages would end the trade
            default: return false;
        }
    }
    public override (Act, string)[] Prompts()
    {
        var all = new List<(Act, string)>(); if (_at is { } at && at.Where != Where.Theirs) { string what = at.Where == Where.Bag ? "Offer" : "Take back"; all.Add((Act.Accept, at.Item.Count > 1 ? what + " one" : what)); if (at.Item.Count > 1) all.Add((Act.Extra, what + " all")); }
        if (CanAgree) all.Add((Act.Other, "Agree")); all.Add((Act.Back, "Stop trading")); return [.. all];
    }
    public override void _Process(double step) { if (Host.Friends.Table is { } t && (t != _shown || _bag != Book.Items.Version)) Host.Rebuild(); }
}
