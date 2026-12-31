using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;

namespace Saddlewild.Game.Ui;

/// <summary>Everything a hero can cook at a campfire or have a smith make, and what each one still needs.</summary>
public sealed partial class CraftScreen : Screen
{
    static ContentId _last; RecipeDef? _at; int _version; VBoxContainer _page = null!; Inventory Items => Book.Items;

    public override void Build()
    {
        _version = Items.Version; AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Craft").At(44, 36)); float high = Size.Y - 130 - 130; AddChild(_stage); _stage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _stage.Look(new(1.2f, 1.9f, -6.2f), new(0, .85f, 0), 31, 2.0f); _stage.View.AddChild(Stage.Turf(1.7f));
        var list = UiKit.Column(8); var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; scroll.AddChild(list.Wide()); AddChild(UiKit.Panel(18).With(scroll).At(44, 130, 600, high)); Card? first = null, wanted = null;
        void Shelf(Station at, string here, string away)
        {
            list.AddChild(UiKit.Say(Near(at) ? here : away, 24, UiKit.Gold));
            foreach (var r in Book.Recipes.Where(r => r.At == at && Def(r).Suits(Book.Class)).OrderBy(r => r.MinLevel > Book.Level ? r.MinLevel : 0).ThenBy(r => (int)Def(r).Kind is var k && at == Station.Campfire ? -k : k).ThenBy(r => Def(r).Slot)) { var c = Row(r); list.AddChild(c); first ??= c; if (r.Id == _last) wanted = c; }
        }
        // Whatever can be done here comes first.
        foreach (var at in Near(Station.Smith) && !Near(Station.Campfire) ? new[] { Station.Smith, Station.Campfire } : [Station.Campfire, Station.Smith])
            if (at == Station.Campfire) Shelf(at, "Cook at this campfire", "To cook, go to your campfire"); else Shelf(at, "Ask the smith to make", "To make these, go to a smith");
        AddChild(UiKit.Panel(22, hug: true).With(_page = UiKit.Column(8)).At(668, 130, 390)); (wanted ?? first)?.GrabFocus();
    }
    bool Near(Station at) => at == Station.Campfire ? Items.AtChest : Items.AtSmith; ItemDef Def(RecipeDef r) => Items.Def(r.Makes)!; int Have(ContentId id) => Items.Count(id);
    int Enough(RecipeDef r) => r.Needs.Min(n => Have(n.Item) / n.Count); string Called(ContentId id) => Book.Text(Items.Def(id)!.NameKey);
    static string Picture(ItemDef d) => PixelIcons.For(d.Id.Value);

    Card Row(RecipeDef r)
    {
        bool open = Book.Level >= r.MinLevel; int n = Enough(r); var c = new Card(new(548, 68 * Mathf.Max(1, UiKit.Scale)), null, 8, 12); var row = UiKit.Row(14); c.Body.AddChild(row); row.AddChild(UiKit.Icon(Picture(Def(r)), 52, open && n > 0 ? 1 : .5f));
        var words = UiKit.Column(0); words.Alignment = BoxContainer.AlignmentMode.Center; words.SizeFlagsVertical = SizeFlags.ExpandFill; row.AddChild(words.Wide()); words.AddChild(UiKit.Say(Called(r.Makes), 23, open && n > 0 ? null : UiKit.Soft, true, true));
        words.AddChild(UiKit.Say(!open ? $"From level {r.MinLevel}" : n > 0 ? n == 1 ? "Enough for one" : $"Enough for {n}" : "Needs " + string.Join(", ", r.Needs.Where(x => Have(x.Item) < x.Count).Select(x => $"{x.Count - Have(x.Item)} {Called(x.Item)}")), 18, open && n > 0 ? UiKit.Teal : UiKit.Soft, true, true));
        c.Chosen += () => { (_at, _last) = (r, r.Id); Turn(); }; c.Pressed += Do; return c;
    }
    void Turn()
    {
        foreach (var c in _page.GetChildren()) { _page.RemoveChild(c); c.QueueFree(); } if (_at is not { } r) return; var d = Def(r); Dress(d); void Line(string text, Color? ink = null, int size = 21, bool bold = true) => _page.AddChild(UiKit.Say(text, size, ink, bold, true));
        Line(r.Count > 1 ? $"{r.Count} {Called(r.Makes)}" : Called(r.Makes), null, 32);
        if (d.Made)
        {
            Line($"{Book.Text("rarity." + r.Rarity.ToString().ToLowerInvariant())}. Level {Book.Level} {Book.Text(d.Tack is { } worn ? "tack." + worn : d.Kind == ItemKind.Weapon ? WeaponWords.KindOf(d).NameKey : "slot." + d.Slot).ToLowerInvariant()}", Play.ItemLooks.Of(r.Rarity)); float better = HeroStats.ArmourRarity(r.Rarity);
            if (d.Tack is not null) { foreach (var (name, _, said) in TackWords.Of(Book, new(default, d.Id, Book.Level, r.Rarity, 1, []))) { var row = UiKit.Row(8); row.AddChild(UiKit.Say(name, 22).Wide()); row.AddChild(UiKit.Say(said, 22)); _page.AddChild(row); } Line(ItemFace.Tell(Book, d), UiKit.Soft, 20); }
            if (d.Kind == ItemKind.Weapon) Line(WeaponWords.Makes(Book, d), UiKit.Teal); if (d.Kind == ItemKind.Weapon) Line("Room for 32 cubes. You can move the cubes from another weapon to it.", null, 22, false); if (d.Armour > 0) Line($"Armour {d.Armour * better:0.#}"); if (d.Health > 0) Line($"Health {d.Health * better * 100:0.#}%");
            foreach (var t in r.Gifts ?? []) { string key = "trait." + t.ToString().ToLowerInvariant(); Line($"{Book.Text(key)}. {Book.Text(key + ".about")}", UiKit.Teal); }
        }
        else { Line(ItemFace.Tell(Book, d), null, 22, false); if (d.Meal is { } m) Line($"Lasts {m.Minutes:0} minutes. A new meal takes the place of the last.", UiKit.Soft, 20); }
        _page.AddChild(UiKit.Gap(0, 6));
        foreach (var n in r.Needs) { var row = UiKit.Row(12); row.AddChild(UiKit.Icon(Picture(Items.Def(n.Item)!), 39)); row.AddChild(UiKit.Say(Called(n.Item), 22, null, true, true)); int have = Have(n.Item); row.AddChild(UiKit.Say($"{have} / {n.Count}", 22, have >= n.Count ? UiKit.Teal : UiKit.Orange)); _page.AddChild(row); }
        if (d.Kind == ItemKind.Potion) Line($"You can carry {LootSystem.MostPotions}.", UiKit.Soft, 20);
    }
    readonly Stage _stage = new(); Models.BoxModel? _hero; ContentId _held;
    /// <summary>Your rider, trying the weapon if one is chosen.</summary>
    void Dress(ItemDef d)
    {
        var worn = Items.Worn(Slots.Weapon); var arm = d.Kind == ItemKind.Weapon ? d : worn is null ? null : Items.Def(worn); if (_hero is not null && arm?.Id == _held) return; _held = arm?.Id ?? default; _hero?.QueueFree();
        _hero = UiKit.Hero(Book.Class, arm, d.Kind == ItemKind.Weapon ? null : worn?.Cubes); _hero.RotationDegrees = new(0, -8, 0); _stage.View.AddChild(_hero); _hero.Animator!.SetLocomotion("idle");
    }
    void Do()
    {
        if (_at is not { } r || !Tell(Book.Ask(new Make(r.Id)), Def(r).Kind is ItemKind.Meal or ItemKind.Potion ? "ui.loot" : "hit.block")) return;
        Host.Rebuild(); Host.Say(Def(r).Kind == ItemKind.Meal ? $"{Called(r.Makes)} is in your bag. Eat it from there" : Def(r).Kind == ItemKind.Potion ? "One more potion" : $"{Called(r.Makes)} is in your bag");
    }
    public override (Act, string)[] Prompts() => _at is { } r && Items.WhyNot(new Make(r.Id)) is null ? [(Act.Accept, r.At == Station.Campfire ? "Cook" : "Make"), (Act.Back, "Close")] : [(Act.Back, "Close")];
    /// <summary>Things can still arrive while friends play on.</summary>
    public override void _Process(double step) { if (_version != Items.Version) Host.Rebuild(); }
}
