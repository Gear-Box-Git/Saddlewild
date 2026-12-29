using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>What you carry, what you wear, and what waits in the chest.</summary>
public sealed partial class BagScreen : Screen
{
    static readonly Color[] Edges = [new("b9b4c9"), new("8fe39a"), new("5b9bf0"), new("c78bf0"), new("ffce4a")];
    static Guid _last; ItemInstance? _at; bool _inChest; VBoxContainer _page = null!; const int Across = 6;

    public override void Build()
    {
        AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Bag").At(44, 36)); float high = Size.Y - 130 - 130; Hero(high);
        var list = UiKit.Column(12); var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; scroll.AddChild(list.Wide()); AddChild(UiKit.Panel(18).With(scroll).At(44, 130, 600, high)); Card? first = null, wanted = null;
        void Shelf(string title, IReadOnlyList<ItemInstance> what, bool chest)
        {
            list.AddChild(UiKit.Say(title, 24, UiKit.Gold)); var grid = new GridContainer { Columns = Across }; grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); list.AddChild(grid);
            foreach (var i in what.OrderBy(i => Worn(i) ? 0 : 1).ThenBy(i => Book.Goods.Face(i).Slot == "" ? 1 : 0).ThenByDescending(i => i.Rarity).ThenByDescending(i => i.Level).ThenBy(i => i.Def.Value, StringComparer.Ordinal)) { var c = Tile(i, chest); grid.AddChild(c); first ??= c; if (i.Uid == _last) wanted = c; }
        }
        if (Book.Goods.Bag.Count == 0) list.AddChild(UiKit.Say("Your bag is empty. Creatures drop things worth keeping.", 24, null, true, true)); else Shelf("Carrying", Book.Goods.Bag, false);
        if (Book.Goods.Chest.Count > 0) Shelf("Waiting in your chest", Book.Goods.Chest, true);
        AddChild(UiKit.Panel(22, hug: true).With(_page = UiKit.Column(8)).At(668, 130, 390)); (wanted ?? first)?.GrabFocus();
    }
    bool Worn(ItemInstance i) => Book.Goods.Equipped.Values.Contains(i.Uid);

    Card Tile(ItemInstance i, bool chest)
    {
        var face = Book.Goods.Face(i); var c = new Card(new(84, 84), null, 8, 12); var all = new Control { MouseFilter = MouseFilterEnum.Ignore }; c.Body.AddChild(all); all.AddChild(UiKit.Icon(face.Icon, 52).At(8, 2));
        // Rarity is told by the number of marks as well as the colour.
        for (int n = 0; n <= (int)i.Rarity; n++) all.AddChild(new ColorRect { Color = Edges[(int)i.Rarity], MouseFilter = MouseFilterEnum.Ignore }.At(2 + n * 11, 60, 8, 8));
        if (i.Count > 1) { var l = UiKit.Say(i.Count.ToString(), 18); l.HorizontalAlignment = HorizontalAlignment.Right; l.AddThemeConstantOverride("outline_size", 8); l.AddThemeColorOverride("font_outline_color", UiKit.Indigo); all.AddChild(l.At(18, 44, 50, 26)); }
        if (Worn(i)) all.AddChild(UiKit.Icon("tick", 22).At(48, -2));
        c.Chosen += () => { (_at, _inChest, _last) = (i, chest, i.Uid); Turn(); }; c.Pressed += Use; return c;
    }
    void Turn()
    {
        foreach (var c in _page.GetChildren()) { _page.RemoveChild(c); c.QueueFree(); } if (_at is not { } i) return; var face = Book.Goods.Face(i);
        _page.AddChild(UiKit.Say(face.Name, 32, null, true, true)); _page.AddChild(UiKit.Say($"{i.Rarity}. {(face.Slot == "" ? "" : $"Level {i.Level} ")}{(face.Slot == "" ? face.Kind : face.Kind.ToLowerInvariant())}", 21, Edges[(int)i.Rarity], true, true));
        if (Worn(i)) _page.AddChild(UiKit.Say("In use", 20, UiKit.Gold));
        if (face.Slot == "weapon") { _page.AddChild(UiKit.Gap(0, 4)); var b = CubeBonus.From(i.Cubes); Bars(_page, i.Level, b, Book.Level); _page.AddChild(UiKit.Say($"{i.Cubes.Count} of {Formulas.MaxWeaponCubes} cubes", 20, UiKit.Soft)); }
        if (face.About != "") _page.AddChild(UiKit.Say(face.About, 22, null, false, true)); if (face.Slot != "") _page.AddChild(UiKit.Say("Works in every region.", 20, new("ffe27a")));
    }
    /// <summary>The four things cubes change. The white mark is the weapon without them.</summary>
    public static void Bars(VBoxContainer to, int level, CubeBonus b, int heroLevel)
    {
        // Full is a weapon three levels above you carrying nothing but the one kind of cube.
        double most = Formulas.WeaponPower(Math.Min(Formulas.LevelCap, heroLevel + 3)) * (1 + Formulas.MaxCubeBonus); float own = (float)(Formulas.WeaponPower(level) / most), rest = 1 / (1 + Formulas.MaxCubeBonus);
        foreach (var (name, bonus, colour, from) in new[] { ("Damage", b.Damage, UiKit.Orange, own), ("Speed", b.Speed, new Color("7fe6ff"), rest), ("Handling", b.Handling, new Color("c08a5a"), rest), ("Mounted damage", b.Mounted, UiKit.Gold, own) })
        {
            var row = UiKit.Row(8); row.AddChild(UiKit.Say(name, 21).Wide()); row.AddChild(UiKit.Say(name == "Damage" ? $"{Formulas.WeaponPower(level) * (1 + bonus):0}" : bonus > 0 ? $"+{bonus * 100:0.#}%" : "", 21, UiKit.Soft)); to.AddChild(row); to.AddChild(new Meter { CustomMinimumSize = new(0, 14), Colour = colour, Share = from * (1 + bonus), Was = bonus > 0 ? from : -1 });
        }
    }
    void Use()
    {
        if (_at is not { } i) return; var face = Book.Goods.Face(i); if (_inChest) { if (Tell(Book.Goods.TakeFromChest(i.Uid), "ui.loot")) Host.Rebuild(); return; }
        if (face.Slot == "" || face.Slot == "weapon" && Worn(i)) return; if (Tell(Worn(i) ? Book.Goods.Unequip(face.Slot) : Book.Goods.Equip(i.Uid))) Host.Rebuild();
    }
    public override bool Do(Act act) { if (act != Act.Extra) return false; Host.Open("Smithy"); return true; }
    public override (Act, string)[] Prompts()
    {
        string? use = _at is not { } i ? null : _inChest ? "Take" : Book.Goods.Face(i).Slot == "" ? null : Worn(i) ? Book.Goods.Face(i).Slot == "weapon" ? null : "Take off" : "Use this"; var all = new List<(Act, string)>(); if (use is not null) all.Add((Act.Accept, use)); if (_at is { } w && Worn(w) && Book.Goods.Face(w).Slot == "weapon") all.Add((Act.Extra, "Weapon cubes")); all.Add((Act.Back, "Close")); return [.. all];
    }
    void Hero(float high)
    {
        var s = new Stage(); AddChild(s); s.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); s.Look(new(1.2f, 1.9f, -6.2f), new(0, .85f, 0), 31, 2.0f); s.View.AddChild(Stage.Turf(1.7f)); var worn = Book.Goods.Equipped.TryGetValue("weapon", out var id) ? Book.Goods.Bag.FirstOrDefault(i => i.Uid == id) : null; var h = UiKit.Hero(Book.Class, worn is null ? null : Book.Goods.Face(worn).Model); h.RotationDegrees = new(0, -8, 0); s.View.AddChild(h); h.Animator!.SetLocomotion("idle");
        if (worn is { } w) foreach (var p in h.Props) if (p.Data.Id == Book.Goods.Face(w).Model) p.SetCubes(w.Cubes.Select(c => (new Vector3I(c.X, c.Y, c.Z), SmithyScreen.Colours[(int)c.Material])));
    }
}
