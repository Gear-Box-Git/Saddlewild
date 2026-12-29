using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Ui;

/// <summary>Your mounts in their stalls. Choose one below, then see to it on the right: ride it, dress it, feed it, name it.</summary>
public sealed partial class StableScreen : Screen
{
    enum View { Care, Tack, Name }
    static Guid _last; static string _act = ""; Guid _at; View _view; string _slot = ""; bool _sure; string _shown = ""; readonly Dictionary<Guid, Card> _cards = []; VBoxContainer _side = null!; Card? _firstAct; Node3D _stalls = null!;
    static readonly string[] Names = ["Cinder", "Biscuit", "Marigold", "Thimble", "Rusty", "Clover", "Pepper", "Dumpling"];
    float Side => MathF.Min(520, 400 * MathF.Max(1, UiKit.Scale)); float Wide => Size.X - 44 - 24 - Side - 44;
    MountRecord? At => Book.Mounts.FirstOrDefault(m => m.Id == _at);

    /// <summary>A mount as it looks now, in its tack.</summary>
    public static BoxModel Beast(IBook book, MountRecord? r)
    {
        if (r is null || book.Kind(r) is not { } def) return TackLooks.Build("mount.emberjack", TackLook.Plain); string Of(string slot) => book.Worn(r, slot)?.Def.Value ?? "";
        return TackLooks.Build(def.Id.Value, new(Of(TackSlots.Saddle), Of(TackSlots.Barding), Of(TackSlots.Bell)), r.Breed);
    }

    public override void Build()
    {
        _shown = State(); AddChild(UiKit.Backdrop()); Stalls(); AddChild(UiKit.Title("Your stable", 56, true).At(44, 36));
        _at = Book.Mounts.Any(m => m.Id == _last) ? _last : Book.WithMe; if (At is null && Book.Mounts.Count > 0) _at = Book.Mounts[0].Id;
        float tall = 132 * MathF.Max(1, UiKit.Scale), each = (Wide - 3 * 14) / 4; var row = UiKit.Row(14).At(44, Size.Y - 116 - tall); AddChild(row);
        for (int i = 0; i < MountRules.StableSize; i++) row.AddChild(i < Book.Mounts.Count ? Stall(Book.Mounts[i], each, tall) : Empty(each, tall));
        var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever }; scroll.AddChild((_side = UiKit.Column(8)).Wide());
        AddChild(UiKit.Panel(20).With(scroll).At(Size.X - 44 - Side, 130, Side, Size.Y - 130 - 116));
        string act = _act; Fill(); if (act == "" || !Focus(act)) { if (_cards.TryGetValue(_at, out var c)) c.GrabFocus(); else Focus("close"); }
    }
    bool Focus(string act) { foreach (var c in _side.GetChildren()) if (c is Card k && k.Name == act && !k.Disabled) { k.GrabFocus(); return true; } return false; }

    Card Stall(MountRecord m, float wide, float tall)
    {
        var c = new Card(new(wide, tall), null, 12); var words = UiKit.Column(2); words.Alignment = BoxContainer.AlignmentMode.Center; var line = UiKit.Row(14); if (UiKit.Scale <= 1.1f) line.AddChild(UiKit.Icon(PixelIcons.Of(m.Kind, m.Breed), 62)); line.AddChild(words.Wide()); c.Body.AddChild(line);
        words.AddChild(Short(MountCare.NameOf(m), 24)); words.AddChild(Short(m.Id == Book.WithMe ? UiKit.Scale > 1.1f ? "With you" : $"Level {m.Level}, with you" : $"Level {m.Level}", 19, m.Id == Book.WithMe ? UiKit.Gold : UiKit.Soft)); words.AddChild(Hearts(m, 26));
        c.Chosen += () => { if (_at != m.Id || _view != View.Care) { _at = _last = m.Id; _view = View.Care; Fill(); } _act = ""; }; c.Pressed += () => { if (m.Id == Book.WithMe) _firstAct?.GrabFocus(); else Try(new ChooseMount(m.Id), "mount.up"); }; return _cards[m.Id] = c;
    }
    static Label Short(string text, int size, Color? ink = null) { var l = UiKit.Say(text, size, ink); l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l; }
    static Control Empty(float wide, float tall) { var p = UiKit.Panel(12, new(UiKit.Dim, .55f), 16); p.CustomMinimumSize = new(wide, tall); var l = UiKit.Say("An empty stall", 21, UiKit.Soft, true, true); l.HorizontalAlignment = HorizontalAlignment.Center; p.AddChild(l); return p; }
    static HBoxContainer Hearts(MountRecord m, float size) { var row = UiKit.Row(2); for (int i = 0; i < MountCare.MostHearts; i++) row.AddChild(UiKit.Icon(i < MountCare.Hearts(m.Bond) ? "heart" : "heart_empty", size)); return row; }

    void Try(MountOrder order, string sound = "ui.accept") { _last = _at; if (Tell(Book.Ask(order), sound)) { _view = View.Care; Host.Rebuild(); } }

    /// <summary>The panel on the right, for the mount chosen.</summary>
    void Fill()
    {
        foreach (var c in _side.GetChildren()) { _side.RemoveChild(c); c.QueueFree(); } _firstAct = null; _sure = false;
        if (At is not { } m)
        {
            _side.AddChild(UiKit.Say("No mount yet", 30, UiKit.Gold)); _side.AddChild(UiKit.Say("Win the trust of a wild one: come close, hold out the food it likes, and keep still.", 21, UiKit.Soft, true, true)); Act("close", "Back to the road", Host.Close); return;
        }
        foreach (var (id, c) in _cards) c.Marked = id == _at;
        switch (_view) { case View.Tack: Pieces(m); break; case View.Name: Naming(m); break; default: Care(m); break; }
        foreach (var c in _side.GetChildren()) if (c is Card k) { _firstAct ??= k; k.FocusNeighborLeft = k.GetPathTo(_cards[_at]); }
        if (_firstAct is not null) foreach (var c in _cards.Values) { c.FocusNeighborTop = c.GetPathTo(_firstAct); if (c == _cards[Book.Mounts[^1].Id]) c.FocusNeighborRight = c.GetPathTo(_firstAct); }
    }
    Card Act(string id, string text, Action press, string under = "", Color? ink = null, string icon = "")
    {
        var c = new Card(new(0, 0), null, 10); c.Name = id; var row = UiKit.Row(12); if (icon != "") row.AddChild(UiKit.Icon(icon, 40)); var words = UiKit.Column(-2); words.AddChild(UiKit.Say(text, 22, ink, true, true)); if (under != "") words.AddChild(UiKit.Say(under, 18, UiKit.Soft, true, true)); row.AddChild(words.Wide()); c.Body.AddChild(row);
        // A button does not grow with its contents, and wrapped words settle a moment later.
        void Fit() => c.CustomMinimumSize = new(0, MathF.Max(54, c.Body.GetCombinedMinimumSize().Y)); c.Body.MinimumSizeChanged += Fit; Fit(); c.Chosen += () => { _act = id; if (id != "release") _sure = false; }; c.Pressed += press; _side.AddChild(c); return c;
    }

    void Care(MountRecord m)
    {
        var def = Book.Kind(m); var (gear, armour) = Book.GearOf(m); bool here = m.Id == Book.WithMe; int hearts = MountCare.Hearts(m.Bond);
        _side.AddChild(UiKit.Say(MountCare.NameOf(m), 32, UiKit.Gold, true, true)); _side.AddChild(UiKit.Say($"{Book.Text(Book.Breed(m).NameKey)} {m.Kind}, level {m.Level}", 20, UiKit.Soft, true, true)); _side.AddChild(UiKit.Say(Book.Text(Book.Breed(m).AboutKey), 18, UiKit.Soft, false, true)); _side.AddChild(new Meter { CustomMinimumSize = new(0, 12), Colour = UiKit.Red, Share = MountCare.Along(m.Bond) });
        _side.AddChild(UiKit.Say(hearts >= MountCare.MostHearts ? "It would follow you anywhere" : "Ride it, fight beside it and feed it to win the next heart", 18, UiKit.Soft, true, true));
        var good = new List<string>(); void Add(string perk, float v) { if (v > 0) good.Add($"{Book.Text("perk." + perk).Replace(' ', '\u00a0')}\u00a0+{v * 100:0.#}%"); } Add("speed", gear.Speed); Add("breath", gear.Breath); Add("rush", gear.Rush); Add("bite", gear.Bite); Add("health", gear.Health); if (armour >= .5f) good.Add($"{Book.Text("perk.armour")}\u00a0+{armour:0}");
        if (good.Count > 0) _side.AddChild(UiKit.Say(string.Join("   ", good), 18, UiKit.Teal, true, true));
        if (!here) Act("ride", "Bring this one along", () => Try(new ChooseMount(m.Id), "mount.up"));
        foreach (string slot in TackSlots.All)
        {
            string s = slot; var i = Book.Worn(m, slot); Act(slot, i is null ? slot == TackSlots.Saddle ? "Plain saddle" : $"No {Book.Text("tack." + slot).ToLowerInvariant()}" : ItemFace.Of(Book, i).Name, () => { Sound("ui.accept"); _slot = s; _view = View.Tack; Fill(); _firstAct?.GrabFocus(); }, i is null ? "Choose one" : Said(i), i is null ? null : ItemLooks.Of(i.Rarity), i is null ? slot : PixelIcons.For(i.Def.Value));
        }
        if (def is not null) { int have = Book.Items.Count(def.Food); Act("feed", $"Feed it {Book.Text(Food(def)).ToLowerInvariant()}", () => Try(new FeedMount(m.Id), "ui.loot"), have == 0 ? "You have none" : $"You have {have}", null, PixelIcons.For(def.Food.Value)); }
        Act("name", "Give it a name", () => { Sound("ui.accept"); _view = View.Name; Fill(); _firstAct?.GrabFocus(); });
        if (Book.Mounts.Count > 1) Act("release", "Let it go", () =>
        {
            if (!_sure) { _sure = true; Sound("ui.move"); Host.Say($"Press again to let {MountCare.NameOf(m)} go back to the wild, for good"); return; }
            _act = ""; Try(new ReleaseMount(m.Id), "ui.back");
        });
    }
    string Food(MountDef def) => "item." + def.Food.Value;
    string Said(ItemInstance i) => $"Level {i.Level}. " + string.Join(", ", TackWords.Of(Book, i).Select(p => $"{p.Name} {p.Said}"));

    void Pieces(MountRecord m)
    {
        _side.AddChild(UiKit.Say(Book.Text("tack." + _slot), 30, UiKit.Gold)); var now = Book.Worn(m, _slot); int n = 0;
        foreach (var i in Book.Items.Bag.Where(i => Book.Items.Def(i)?.Tack == _slot).OrderBy(i => i.Uid == now?.Uid ? 0 : 1).ThenByDescending(i => i.Rarity).ThenByDescending(i => i.Level).ToList())
        {
            var on = Book.Items.WearerOf(i.Uid); bool mine = i.Uid == now?.Uid; Act($"piece{n++}", ItemFace.Of(Book, i).Name, () => { _act = _slot; Try(mine ? new TakeOffTack(m.Id, i.Uid) : new PutOnTack(m.Id, i.Uid)); }, (mine ? "Take off. " : on is not null ? $"On {MountCare.NameOf(on)}. " : "") + Said(i), ItemLooks.Of(i.Rarity), PixelIcons.For(i.Def.Value));
        }
        if (n == 0) _side.AddChild(UiKit.Say("You have none in your bag. Creatures drop tack now and then, once you have a mount.", 20, UiKit.Soft, true, true)); Act("back", "Back", Return);
    }
    void Naming(MountRecord m)
    {
        _side.AddChild(UiKit.Say("Its name", 30, UiKit.Gold)); var e = new LineEdit { Text = m.Name, PlaceholderText = m.Kind.ToString(), MaxLength = MountCare.MostName, CustomMinimumSize = new(0, 54 * MathF.Max(1, UiKit.Scale)), SelectAllOnFocus = true }; e.AddThemeFontOverride("font", UiKit.Bold); e.AddThemeFontSizeOverride("font_size", UiKit.Size(24));
        var calm = UiKit.Box(UiKit.Dark, 14, 12); calm.ContentMarginLeft = 18; e.AddThemeStyleboxOverride("normal", calm); e.AddThemeStyleboxOverride("focus", UiKit.Box(new(0, 0, 0, 0), 14, 12, UiKit.Gold)); _side.AddChild(e);
        void Call(string name) { _act = "name"; Try(new NameMount(m.Id, name)); } e.TextSubmitted += Call; Act("use", "Use this name", () => Call(e.Text));
        for (int i = 0; i < Names.Length; i++) { string name = Names[i]; if (Book.Mounts.All(o => o.Name != name)) Act("call" + i, name, () => Call(name)); } Act("back", "Back", Return);
    }
    void Return() { string to = _view == View.Tack ? _slot : "name"; _view = View.Care; Sound("ui.back"); Fill(); if (!Focus(to)) _cards[_at].GrabFocus(); }

    public override bool Do(Act act)
    {
        if (act != Ui.Act.Back) return false; if (_view != View.Care) { Return(); return true; }
        if (GetViewport().GuiGetFocusOwner() is Card c && !_cards.ContainsValue(c) && _cards.TryGetValue(_at, out var stall)) { stall.GrabFocus(); return true; } return false;
    }
    public override (Act, string)[] Prompts() => [(Ui.Act.Accept, "Choose"), (Ui.Act.Back, _view != View.Care || GetViewport().GuiGetFocusOwner() is Card c && !_cards.ContainsValue(c) ? "Back" : "Close")];
    public override Vector2 PromptAt => new(44 + Wide / 2, Size.Y - 34);
    /// <summary>With friends about the world runs on: bond grows, and an order may take a moment.</summary>
    string State() => Book.WithMe + string.Join('|', Book.Mounts.Select(m => $"{m.Id}{m.Level}{m.Name}{m.Bond}{string.Join(',', m.Tack)}")) + Book.Items.Version;
    public override void _Process(double step) { if (_view != View.Name && State() != _shown) Host.Rebuild(); }

    void Stalls()
    {
        var s = new Stage(); AddChild(s); s.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); s.Look(new(0, 3.6f, -16.4f), new(0, 1.25f, 0), 32, -2.32f); s.View.AddChild(_stalls = new()); const float gap = 2.75f; int n = MountRules.StableSize; Color wood = new("8a5a30"), dark = new("6b4424"), straw = new("e0c060");
        // The inside of a barn, larger than the picture at any shape of window: a boarded floor, a boarded wall and the posts that hold it.
        for (int i = -10; i < 10; i++) _stalls.AddChild(Stage.Block(new(1.98f, .25f, 22), new(i * 2 + 1, -.125f, -8.4f), i % 2 == 0 ? new("b0743c") : new("a56a35"), .5f, .05f));
        for (int i = 0; i < 11; i++) _stalls.AddChild(Stage.Block(new(40, .98f, .25f), new(0, i + .5f, 2.4f), i % 2 == 0 ? new("c08a4c") : new("b57f43"), .5f, .05f)); _stalls.AddChild(Stage.Block(new(40, 11, .1f), new(0, 5.5f, 2.5f), dark)); _stalls.AddChild(Stage.Block(new(40, .1f, 22), new(0, -.2f, -8.4f), dark));
        for (int i = -7; i <= 7; i++) _stalls.AddChild(Stage.Block(new(.34f, 11, .3f), new((i - n / 2f) * gap, 5.5f, 2.15f), dark));
        for (int i = 0; i <= n; i++) { float x = (i - n / 2f) * gap; _stalls.AddChild(Stage.Block(new(.22f, 1.35f, 3), new(x, .67f, .9f), wood)); _stalls.AddChild(Stage.Block(new(.32f, 1.9f, .32f), new(x, .95f, -.6f), dark)); }
        for (int i = 0; i < n; i++)
        {
            // The first stall is on the left of the picture, over the first card.
            float x = ((n - 1) / 2f - i) * gap; _stalls.AddChild(Stage.Block(new(gap - .5f, .1f, 2.6f), new(x, .05f, .9f), straw)); if (i >= Book.Mounts.Count || Book.Kind(Book.Mounts[i]) is null) continue;
            var b = Beast(Book, Book.Mounts[i]); bool here = Book.Mounts[i].Id == Book.WithMe; b.Position = new(x, here ? 0 : .1f, here ? -.7f : .5f); b.RotationDegrees = new(0, here ? 38 : 24, 0); _stalls.AddChild(b); b.Animator!.SetLocomotion("idle"); b.Animator.Seek(i * .7f);
            if (!here) continue; var h = UiKit.Hero(Book.Class); h.Position = new(x - 1.42f, 0, -1.5f); h.RotationDegrees = new(0, 14, 0); _stalls.AddChild(h); h.Animator!.SetLocomotion("idle");
        }
    }
}
