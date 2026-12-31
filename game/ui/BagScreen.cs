using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>What you carry, what you wear, and what waits in the chest.</summary>
public sealed partial class BagScreen : Screen
{
    static Guid _last; ItemInstance? _at; bool _inChest, _sure; readonly List<Guid> _order = []; int _version; VBoxContainer _page = null!; const int Across = 6;

    public override void Build()
    {
        _version = Items.Version; AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Bag").At(44, 36)); float high = Size.Y - 130 - 130; Hero(high);
        var list = UiKit.Column(12); var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; scroll.AddChild(list.Wide()); AddChild(UiKit.Panel(18).With(scroll).At(44, 130, 600, high)); Card? first = null, wanted = null;
        void Shelf(string title, IReadOnlyList<ItemInstance> what, bool chest)
        {
            list.AddChild(UiKit.Say(title, 24, UiKit.Gold)); var grid = new GridContainer { Columns = Across }; grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); list.AddChild(grid);
            foreach (var i in what.OrderBy(i => Worn(i) ? 0 : 1).ThenBy(i => Items.Def(i) is { Made: true } ? 0 : 1).ThenByDescending(i => i.Rarity).ThenByDescending(i => i.Level).ThenBy(i => i.Def.Value, StringComparer.Ordinal)) { var c = Tile(i, chest); if (!chest) _order.Add(i.Uid); grid.AddChild(c); first ??= c; if (i.Uid == _last) wanted = c; }
        }
        Shelf($"Carrying {Items.Used} of {Inventory.BagSize}", Items.Bag, false);
        if (Items.Chest.Count > 0) Shelf(Items.AtChest ? "In your chest" : "In your chest, by the campfire", Items.Chest, true);
        AddChild(UiKit.Panel(22, hug: true).With(_page = UiKit.Column(8)).At(668, 130, 390)); (wanted ?? first)?.GrabFocus();
    }
    Inventory Items => Book.Items; bool Worn(ItemInstance i) => Items.IsWorn(i.Uid); ItemFace Face(ItemInstance i) => ItemFace.Of(Book, i);

    Card Tile(ItemInstance i, bool chest)
    {
        var c = new Card(new(84, 84), null, 8, 12); var all = Picture(c, Face(i), i); if (Worn(i)) all.AddChild(UiKit.Icon("tick", 22).At(48, -2));
        c.Chosen += () => { (_at, _inChest, _last, _sure) = (i, chest, i.Uid, false); Turn(); }; c.Pressed += Use; return c;
    }
    /// <summary>What an item looks like on a small card.</summary>
    public static Control Picture(Card c, ItemFace face, ItemInstance i)
    {
        var all = new Control { MouseFilter = MouseFilterEnum.Ignore }; c.Body.AddChild(all); all.AddChild(UiKit.Icon(face.Icon, 52).At(8, 2));
        // Rarity is told by the number of marks as well as the colour.
        if (face.Def is { Made: true }) for (int n = 0; n <= (int)i.Rarity; n++) all.AddChild(new ColorRect { Color = ItemLooks.Of(i.Rarity), MouseFilter = MouseFilterEnum.Ignore }.At(2 + n * 11, 60, 8, 8));
        if (i.Count > 1) { var l = UiKit.Say(i.Count.ToString(), 18); l.HorizontalAlignment = HorizontalAlignment.Right; l.AddThemeConstantOverride("outline_size", 8); l.AddThemeColorOverride("font_outline_color", UiKit.Indigo); all.AddChild(l.At(18, 44, 50, 26)); }
        return all;
    }
    void Turn()
    {
        foreach (var c in _page.GetChildren()) { _page.RemoveChild(c); c.QueueFree(); } if (_at is not { } i) return; var face = Face(i); void Line(string text, Color? ink = null, int size = 21) => _page.AddChild(UiKit.Say(text, size, ink, true, true));
        Line(face.Name, null, 32); if (face.Def is not { Made: true }) { if (face.About != "") _page.AddChild(UiKit.Say(face.About, 22, null, false, true)); if (Eating(i) is { } left) Line($"You have eaten this. {Mathf.CeilToInt(left / 60)} min left", UiKit.Gold, 20); else if (face.Def?.Meal is { } m) Line($"Lasts {m.Minutes:0} minutes. A new meal takes the place of the last.", UiKit.Soft, 20); return; }
        Line($"{Book.Text("rarity." + i.Rarity.ToString().ToLowerInvariant())}. Level {i.Level} {face.Kind}", ItemLooks.Of(i.Rarity)); if (Worn(i)) Line(Items.WearerOf(i.Uid) is { } on ? $"Worn by {MountCare.NameOf(on)}" : "In use", UiKit.Gold, 20);
        if (face.Def.Tack is not null) { foreach (var (name, _, said) in TackWords.Of(Book, i)) { var row = UiKit.Row(8); row.AddChild(UiKit.Say(name, 22).Wide()); row.AddChild(UiKit.Say(said, 22)); _page.AddChild(row); } Line(face.About, UiKit.Soft, 20); }
        else if (face.Weapon) { Line(WeaponWords.Makes(Book, face.Def), UiKit.Teal); _page.AddChild(UiKit.Gap(0, 4)); Bars(_page, i, Book.Level); Line($"{i.Cubes.Count} of {Formulas.MaxWeaponCubes} cubes", UiKit.Soft, 20); }
        else
        {
            var (armour, health) = Guard(i); var (was, had) = !Worn(i) && Items.Worn(face.Slot) is { } now ? Guard(now) : (0, 0); bool other = !Worn(i) && Items.Worn(face.Slot) is not null;
            void Fact(string name, float have, float before, string unit) { if (have < .05f && before < .05f) return; var row = UiKit.Row(8); row.AddChild(UiKit.Say(name, 22).Wide()); row.AddChild(UiKit.Say($"{have:0.#}{unit}", 22)); float more = have - before; if (other && MathF.Abs(more) >= .05f) row.AddChild(UiKit.Say(more > 0 ? $"+{more:0.#}" : $"\u2212{-more:0.#}", 22, more > 0 ? new("8fe39a") : new Color("ff9a56"))); _page.AddChild(row); }
            Fact("Armour", armour, was, ""); Fact("Health", health * 100, had * 100, "%"); if (other) Line("Compared with what you wear", UiKit.Soft, 18);
        }
        foreach (var t in i.Traits ?? []) { string key = "trait." + t.ToString().ToLowerInvariant(); Line($"{Book.Text(key)}. {Book.Text(key + ".about")}", UiKit.Teal); }
        if (i.Level < Book.Level) Line($"{Book.Level - i.Level} {(Book.Level - i.Level == 1 ? "level" : "levels")} behind you. {Items.TemperCost(i)} scrap would bring it up; you have {Items.Count(ItemIds.Scrap)}.", UiKit.Soft, 20);
    }
    /// <summary>Armour and share of health this piece gives you now.</summary>
    (float Armour, float Health) Guard(ItemInstance i) { if (Items.Def(i) is not { } d) return default; float q = HeroStats.Quality(i.Level, Book.Level) * HeroStats.ArmourRarity(i.Rarity); return (d.Armour * q, d.Health * q); }

    /// <summary>The four things cubes change. The white mark is the weapon without them.</summary>
    public static void Bars(VBoxContainer to, ItemInstance weapon, int heroLevel)
    {
        // Full is the best weapon of your own level carrying nothing but the one kind of cube.
        var b = CubeBonus.From(weapon.Cubes); float quality = HeroStats.Quality(weapon.Level, heroLevel) * HeroStats.WeaponRarity(weapon.Rarity), rest = 1 / (1 + Formulas.MaxCubeBonus), own = quality / HeroStats.WeaponRarity(Rarity.Bellforged) * rest;
        foreach (var (name, bonus, colour, from) in new[] { ("Damage", b.Damage, UiKit.Orange, own), ("Speed", b.Speed, new Color("7fe6ff"), rest), ("Handling", b.Handling, new Color("c08a5a"), rest), ("Mounted damage", b.Mounted, UiKit.Gold, own) })
        {
            var row = UiKit.Row(8); row.AddChild(UiKit.Say(name, 21).Wide()); row.AddChild(UiKit.Say(name == "Damage" ? $"{Formulas.WeaponPower(heroLevel) * quality * (1 + bonus):0}" : bonus > 0 ? $"+{bonus * 100:0.#}%" : "", 21, UiKit.Soft)); to.AddChild(row); to.AddChild(new Meter { CustomMinimumSize = new(0, 14), Colour = colour, Share = from * (1 + bonus), Was = bonus > 0 ? from : -1 });
        }
    }

    /// <summary>Seconds this meal still helps, if it was the last one eaten.</summary>
    float? Eating(ItemInstance i) => Book.Meal is { } m && m.What.Id == i.Def ? m.Left : null;
    enum Extra { None, Cubes, Temper, Carry }
    /// <summary>What the third button does with the thing chosen.</summary>
    Extra ExtraNow()
    {
        if (_at is not { } i || _inChest || Face(i) is not { Def.Made: true } face) return Extra.None; if (face.Weapon && !Worn(i) && Items.Worn(Slots.Weapon) is { Cubes.Count: > 0 } && Items.WhyNot(new Equip(i.Uid)) is null) return Extra.Carry;
        return i.Level < Book.Level ? Extra.Temper : face.Weapon && Worn(i) ? Extra.Cubes : Extra.None;
    }
    bool CanBreak => _at is { } i && !_inChest && Items.WhyNot(new BreakDown(i.Uid)) is null;
    bool CanStore => _at is { } i && !_inChest && Items.AtChest && !Worn(i) && !CanBreak;
    void Try(ItemOrder order, string sound = "ui.accept") { var was = WeaponWords.Now(Book); if (!Tell(Book.Ask(order), sound)) return; if (WeaponWords.Now(Book) is { } now && now != was) Host.Say($"You are a {Book.Text(now.NameKey)} now"); Host.Rebuild(); }
    void Use()
    {
        if (_at is not { } i) return; var face = Face(i); if (_inChest) { Try(new TakeFromChest(i.Uid), "ui.loot"); return; }
        if (face.Def is { Meal: { } meal })
        {   // a second press by mistake should not cost a meal
            if (Eating(i) > meal.Minutes * 30) { Host.Say("You are still full of that"); return; }
            if (Tell(Book.Ask(new Eat(i.Def)), "ui.level_up")) { Host.Rebuild(); Host.Say(face.About.Replace("Eat it for", "You have").Replace("Eat it and", "Now")); } return;
        }
        if (face.Def?.Tack is not null) { Host.Open("Stable"); return; }
        if (face.Slot == "" || face.Weapon && Worn(i)) return; Try(Worn(i) ? new Unequip(face.Slot) : new Equip(i.Uid));
    }
    public override bool Do(Act act)
    {
        if (_at is not { } i) return false;
        if (act == Act.Other)
        {
            if (CanStore) { Try(new PutInChest(i.Uid)); return true; } if (!CanBreak) return true;
            // It cannot be undone, so it takes a second press.
            if (!_sure) { _sure = true; Sound("ui.move"); Host.Say($"Press again to turn it into {Inventory.ScrapFrom(i)} scrap{(i.Cubes.Count > 0 ? ". Its cubes come back to you" : "")}"); return true; }
            int at = _order.IndexOf(i.Uid); _last = _order.Count < 2 ? default : _order[at + 1 < _order.Count ? at + 1 : at - 1]; Try(new BreakDown(i.Uid), "hit.block"); return true;
        }
        if (act != Act.Extra) return false;
        switch (ExtraNow())
        {
            case Extra.Cubes: Host.Open("Smithy"); break;
            case Extra.Temper: Try(new Temper(i.Uid), "ui.level_up"); break;
            case Extra.Carry: if (Items.Worn(Slots.Weapon) is { } old && Tell(Book.Ask(new MoveCubes(old.Uid, i.Uid)))) Try(new Equip(i.Uid)); break;
        }
        return true;
    }
    public override (Act, string)[] Prompts()
    {
        var all = new List<(Act, string)>(); var face = _at is { } i ? Face(i) : null; if (_inChest) all.Add((Act.Accept, "Take")); else if (face?.Def?.Meal is not null) all.Add((Act.Accept, "Eat")); else if (face is { Def.Tack: not null }) all.Add((Act.Accept, "To the stable")); else if (face is { Slot: not "" } && !(face.Weapon && Worn(_at!))) all.Add((Act.Accept, Worn(_at!) ? "Take off" : "Use this"));
        if (ExtraNow() is var x and not Extra.None) all.Add((Act.Extra, x switch { Extra.Cubes => "Weapon cubes", Extra.Temper => "Bring up to my level", _ => "Use with my cubes" })); if (CanBreak) all.Add((Act.Other, _sure ? "Yes, break it down" : "Break down")); else if (CanStore) all.Add((Act.Other, "Put in chest")); all.Add((Act.Back, "Close")); return [.. all];
    }
    /// <summary>Things can still arrive while friends play on.</summary>
    public override void _Process(double step) { if (_version != Items.Version) Host.Rebuild(); }
    void Hero(float high)
    {
        var s = new Stage(); AddChild(s); s.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); s.Look(new(1.2f, 1.9f, -6.2f), new(0, .85f, 0), 31, 2.0f); s.View.AddChild(Stage.Turf(1.7f)); var worn = Items.Worn(Slots.Weapon); var h = UiKit.Hero(Book.Class, worn is null ? null : Items.Def(worn), worn?.Cubes); h.RotationDegrees = new(0, -8, 0); s.View.AddChild(h); h.Animator!.SetLocomotion("idle");
    }
}
