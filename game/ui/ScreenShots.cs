using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>Pictures of the menus with an invented hero in them: "-- --screens folder [text size] [names...]".
/// "-- --screens test" opens every menu at every text size and presses every button many times instead, without graphics.</summary>
public sealed partial class ScreenShots : Node
{
    sealed class SampleBook : IBook
    {
        readonly ContentDb _db = ContentDb.Load(); string _tracked = "bellringer";
        public SampleBook(HeroClass kind)
        {
            _me = new() { Class = kind, Level = 12 }; Skills = new(_db, kind, new Dictionary<string, int> { ["riding.saddle_strike"] = 2, [ClassSkills.Slots[kind][0]] = 3, [ClassSkills.Slots[kind][1]] = 1 }); Items = Inventory.Fresh(_db, _me); var r = new SimRandom(5); int n = 0;
            string arm = kind switch { HeroClass.Warden => "weapon.sword", HeroClass.Fletcher => "weapon.bow", HeroClass.Stormhand => "weapon.staff", _ => "weapon.blades" };
            foreach (var (id, level, rarity) in new[] { (arm + ".second", 12, Rarity.Rare), (arm + ".third", 9, Rarity.Storied), ("gear.head.cap", 10, Rarity.Common), ("gear.head.helm", 12, Rarity.Fine), ("gear.body.coat", 11, Rarity.Rare), ("gear.body.vest", 12, Rarity.Fine), ("gear.charm.clover", 8, Rarity.Common), ("gear.charm.bell", 12, Rarity.Bellforged), ("gear.body.mail", 12, Rarity.Common) })
            {
                var i = new ItemInstance(Guid.NewGuid(), new(id), level, rarity, 1, [], rarity >= Rarity.Rare ? [ItemTrait.Hearty, ItemTrait.Nimble] : null); Items.Add(i); if (n++ % 2 == 0 && n < 8) Items.Do(new Equip(i.Uid));
            }
            foreach (var (id, count) in new[] { ("cube.skysteel", 18), ("cube.copper", 26), ("cube.oak", 44), ("cube.saddle_gold", 7), ("material.scrap", 23), ("food.ember_pepper", 4), ("food.moonmoth", 2), ("food.frost_moss", 1), ("food.lantern_lily", 3), ("food.bell_cap", 5), ("food.wild_barley", 3), ("food.duskberry", 1), ("food.redleaf", 2), ("meal.bell_cap_stew", 2), ("meal.riders_supper", 1) }) Items.Add(new(id), count);
            foreach (var (id, level, rarity) in new[] { ("tack.saddle.racing", 12, Rarity.Rare), ("tack.barding.copper", 11, Rarity.Fine), ("tack.bell.silver", 12, Rarity.Storied), ("tack.saddle.war", 9, Rarity.Common), ("tack.barding.quilt", 7, Rarity.Common) }) Items.Add(new(Guid.NewGuid(), new(id), level, rarity, 1, []));
            var worn = Items.Bag.Where(i => Items.Def(i)?.Tack is not null).Take(3).Select(i => i.Uid).ToList(); _me.Stable.Add(new(Guid.NewGuid(), MountKind.Emberjack, 0, "Cinder", 12, 0, 640, worn)); _me.Stable.Add(new(Guid.NewGuid(), MountKind.Hushwing, 1, "", 9, 0, 45, [])); _me.Stable.Add(new(Guid.NewGuid(), MountKind.Cragram, 3, "", 7, 0, 120, [])); _with = _me.Stable[0].Id;
            var stored = new ItemInstance(Guid.NewGuid(), new("cube.oak"), 1, Rarity.Common, 7, []); Items.Load(Items.Bag, Items.Equipped, [stored, new(Guid.NewGuid(), new(arm + ".field"), 3, Rarity.Common, 1, [])]);
            for (int tries = 0; Items.Worn(Slots.Weapon)!.Cubes.Count < 14 && tries < 20000; tries++) Items.Do(new PlaceCube(Items.Worn(Slots.Weapon)!.Uid, new((sbyte)r.Range(-4, 5), (sbyte)r.Range(-4, 24), (sbyte)r.Range(-4, 5), (CubeMaterial)r.Range(0, 4))));
        }
        readonly Hero _me; public HeroClass Class => _me.Class; public int Level => _me.Level; public SkillBook Skills { get; } public bool ByCampfire => true; public Inventory Items { get; }
        public string? Ask(ItemOrder order) => Items.Do(order);
        public IReadOnlyList<RecipeDef> Recipes => _db.All<RecipeDef>(); public (ItemDef What, float Left)? Meal => _me.Meal is { } m ? (m, _me.MealLeft) : null;
        Guid _with; public IReadOnlyList<MountRecord> Mounts => _me.Stable; public Guid WithMe => _with; public int TackSkill => Skills.Rank("riding.tack"); public BreedDef Breed(MountRecord m) => MountRules.BreedOf(_db, m.Kind, m.Breed); public MountDef? Kind(MountRecord m) => MountRules.DefOf(_db, m.Kind); public (MountGear, float) GearOf(MountRecord m) => MountCare.GearOf(_me, m); public ItemInstance? Worn(MountRecord m, string slot) => MountCare.Worn(_me, m, slot);
        public string? Ask(MountOrder order)
        {
            if (MountCare.WhyNot(_me, order) is { } no) return no; int at = MountCare.IndexOf(_me, order.Mount); var r = _me.Stable[at];
            switch (order)
            {
                case ChooseMount: _with = r.Id; break; case NameMount o: _me.Stable[at] = r with { Name = MountCare.Clean(o.Name) }; break; case FeedMount: _me.Stable[at] = r with { Bond = r.Bond + MountCare.FeedBond }; break;
                case PutOnTack o: _me.Stable[at] = r with { Tack = [.. r.Tack.Where(t => t != MountCare.Worn(_me, r, Items.Def(Items.Find(o.Item)!)!.Tack!)?.Uid), o.Item] }; break; case TakeOffTack o: _me.Stable[at] = r with { Tack = [.. r.Tack.Where(t => t != o.Item)] }; break;
                case ReleaseMount: _me.Stable.RemoveAt(at); _with = _me.Stable[0].Id; break;
            }
            return null;
        }
        public MapFacts Map => new(new Saddlewild.Sim.World.ReachGenerator(), FirstField.Seed, new(-180, 60), .6f, [("Wren", new(-560, 640))], ("The silent bell", new(-50, 130)), _db.All<Saddlewild.Sim.World.LocationDef>(), _db.All<BreedDef>(), l => l.Region == Region.MarrowFord && l.MinLevel < 5 || l.Kind == Saddlewild.Sim.World.LocationKind.Camp && l.MinLevel < 11);
        public string? Raise(ContentId n) => Skills.Raise(n, Level); public string? Respec() { Skills.Respec(); return null; }
        public string? Track(string q) { _tracked = q; return null; } public string NoPages => ""; public string Text(string k) => _db.Text(k);
        public IReadOnlyList<JournalPage> Pages =>
        [
            new("bellringer", "The silent bell", "Odile Marrow has not rung the evening bell for nine days. Someone in Marrow Ford must have seen her go.", true, 2, PageState.Active, _tracked == "bellringer", [new("Ask about Odile in Marrow Ford", true, false, 1, 1), new("Search her tower", false, true, 0, 1)], 220),
            new("pinkstripes", "Pink stripes in the barley", "Snappers have moved into the lower field, and the harvest cannot wait.", false, 3, PageState.Active, _tracked == "pinkstripes", [new("Drive off snappers in the lower field", false, true, 5, 8)], 90),
            new("camp", _db.Text("quest.copperhold.camp"), "The longest step in the game, to see that it fits.", false, 17, PageState.Active, _tracked == "camp", [new(_db.Text("quest.copperhold.camp.1"), false, true, 1, 4)], 304),
            new("ferry", "The ferry rope", "", false, 1, PageState.Done, false, [new("Bring rope to the ferry", true, false, 1, 1)], 40),
            .. GameBook.RecordsOf(_db, Records()),
        ];
        Saddlewild.Sim.Quests.FactBook Records()
        {
            var f = new Saddlewild.Sim.Quests.FactBook(); foreach (var r in _db.All<Saddlewild.Sim.After.ReplayDef>()) f.Add(r.NeedsFact, 1); f.Add("replay.snapper_hollow.toll", 4); f.Add("replay.snapper_hollow.best", 1_000_000 - 34200); f.Add("visited.location.answering_shore", 1); f.Add("far.bells", 17); f.Add("far.league", 9);
            f.Add("visited.location.haywain_start", 1); f.Add("visited.location.canyon_run", 1); f.Add("race.haywain_downs.medal", 3); f.Add("race.haywain_downs.best", 1_000_000 - 6420); return f;
        }
    }
    static readonly string[] All = ["Class", "Stable", "Skills", "Smithy", "Craft", "Bag", "Journal", "Map", "Friends", "Trade", "Toll", "Settings", "Menu"]; string _folder = ""; readonly Queue<string> _left = []; ScreenHost? _host; ClassStart? _start; string _now = ""; int _wait; PlayerInput _input = null!; CanvasLayer _layer = null!; bool _test;

    public override void _Ready()
    {
        var a = OS.GetCmdlineUserArgs(); _folder = a.Length > 1 ? a[1] : "."; _test = _folder == "test"; int k = 2; if (a.Length > 2 && float.TryParse(a[2], CultureInfo.InvariantCulture, out float s)) { UiKit.Scale = s; k++; } foreach (string n in a.Length > k ? a[k..] : All) _left.Enqueue(n);
        AddChild(_input = new()); AddChild(_layer = new()); if (_test) { GetWindow().ContentScaleAspect = Window.ContentScaleAspectEnum.Ignore;     // without a screen the window is square, and everything would fit in it
            SetProcess(false); try { Test(); } catch (Exception e) { GD.PrintErr(e); GD.Print("SCREENS FAILED"); GetTree().Quit(1); } } else Next();
    }
    static Friends Sample() => new() { IsOpen = true, Riders = () => [new(new(8), "Wren", 6, true, true), new(new(9), "Bartholomew Pin", 11, false, false), new(new(10), "Odd", 30, true, false)], Invite = () => new("A700-00G2-DRMN-4N3Q-RMBG-7K2M-Q8VW", "4EA5-EFG", "It works from anywhere.") };
    static Saddlewild.Sim.Items.TradeTable SampleTable(IBook b)
    {
        var loose = b.Items.Bag.Where(i => !b.Items.IsWorn(i.Uid)).ToList(); return new(0, new(1), new(8), 3, [.. loose.Take(1).Select(i => i with { Count = 1 })], [.. loose.Skip(1).Take(2).Select(i => i with { Uid = Guid.NewGuid() })], false, true);
    }
    ScreenHost Host(HeroClass kind) { var h = new ScreenHost { Input = _input, Options = new(false), Book = new SampleBook(kind), Friends = Sample() }; h.Friends.Table = SampleTable(h.Book); h.Friends.TradingWith = "Wren"; h.Toll = new("Snapper Hollow", 5, 4, 34200, 8, n => 23 + n, _ => { }); _layer.AddChild(h); return h; }
    void Next()
    {
        _host?.QueueFree(); _start?.QueueFree(); (_host, _start, _wait) = (null, null, 0); if (!_left.TryDequeue(out string? n)) { GetTree().Quit(); return; } _now = n;
        if (n == "Class") AddChild(_start = new() { Options = new(false) }); else { _host = Host(HeroClass.Warden); if (n.StartsWith("Settings", StringComparison.Ordinal) && n.Length > 8) SettingsScreen.StartAt(n[8] - '0'); bool map = n.StartsWith("Map", StringComparison.Ordinal); if (map) MapScreen.StartAt(Enum.TryParse(n[3..], out Region into) ? into : null); _host.Open(n.StartsWith("Settings", StringComparison.Ordinal) ? "Settings" : map ? "Map" : n); }
    }
    public override void _Process(double step)
    {
        RenderingServer.RenderLoopEnabled = _start is null or { Ready0: true }; if (_start is { Ready0: false }) return; if (++_wait == (_start is null ? 12 : 40)) Save();
    }
    async void Save() { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SaveJpg(Path.Combine(_folder, _now + ".jpg"), .92f); GD.Print("saved " + _now); Next(); }

    /// <summary>Presses buttons at random in every menu. Fails if anything throws, if the choice is ever lost, or if words fall outside the view.</summary>
    async void Test()
    {
        var bad = new List<string>(); int presses = 0; var r = new SimRandom(11);
        try
        {
            await Whole(bad);
            foreach (float scale in (float[])[1, 1.4f]) foreach (var region in Enum.GetValues<Region>())
            {
                UiKit.Scale = scale; MapScreen.StartAt(region); var h = Host(HeroClass.Warden); h.Open("Map"); var map = (MapScreen)h.Current!; for (int i = 0; i < 600 && map.Lost().Contains("the land"); i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); foreach (string p in map.Lost()) bad.Add($"Map of {region} at {scale}: {p} cannot be reached"); Fits(h, $"Map of {region} at {scale}", bad); h.Close(); h.QueueFree();
            }
            MapScreen.StartAt(null);
            foreach (float scale in (float[])[.85f, 1, 1.4f]) foreach (var kind in Enum.GetValues<HeroClass>()) foreach (string name in All[1..])
            {
                UiKit.Scale = scale; var h = Host(kind); h.Open(name); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Fits(h, $"{name} at {scale}", bad);
                for (int i = 0; i < 40; i++)
                {
                    var b = (JoyButton[])[JoyButton.A, JoyButton.X, JoyButton.Y, JoyButton.B, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadLeft, JoyButton.DpadRight, JoyButton.DpadDown]; var pick = b[r.Range(0, b.Length)]; presses++;
                    foreach (bool down in new[] { true, false }) Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = pick, Pressed = down }); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    if (h.Current is null) { h.Open(name); continue; } if (h.Name0 is not "Smithy" && GetViewport().GuiGetFocusOwner() is null && h.Current.Prompts().Length > 1) { bad.Add($"{h.Name0}: nothing chosen after {pick}"); break; }
                }
                h.Close(); h.QueueFree();
            }
        }
        catch (Exception e) { bad.Add(e.ToString()); }
        foreach (string b in bad.Distinct()) GD.PrintErr(b); GD.Print(bad.Count == 0 ? $"SCREENS OK: {presses} presses" : $"SCREENS FAILED: {bad.Count}"); GetTree().Quit(bad.Count == 0 ? 0 : 1);
    }
    /// <summary>The real thing with a pad: choose a class, ride, open each menu, spend a point, and come back to a running game.</summary>
    async System.Threading.Tasks.Task Whole(List<string> bad)
    {
        async System.Threading.Tasks.Task Press(JoyButton b) { foreach (bool down in new[] { true, false }) { Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = down }); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        async System.Threading.Tasks.Task Wait(Func<bool> until, string what) { ulong from = Time.GetTicksMsec(); while (!until()) { if (Time.GetTicksMsec() - from > 20000) throw new TimeoutException(what); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } }
        void Want(bool ok, string what) { if (!ok) bad.Add("whole game: " + what); }
        var options = new Options(false); HeroClass? kind = null; var start = new ClassStart { Options = options }; start.Picked += k => kind = k; AddChild(start); await Wait(() => GetViewport().GuiGetFocusOwner() is Card c && start.IsAncestorOf(c), "the class cards"); await Press(JoyButton.Y); Want(Find<ScreenHost>(start) is { Visible: true, Name0: "Settings" }, "Y did not open the settings before the game"); await Press(JoyButton.RightShoulder); await Press(JoyButton.B); Want(Find<ScreenHost>(start) is { Visible: false } && GetViewport().GuiGetFocusOwner() is Card, "the class cards did not come back"); await Press(JoyButton.A); await Wait(() => kind is not null, "a class to be chosen"); Want(kind == HeroClass.Warden, $"chose {kind}"); start.QueueFree();
        Online.Kind = kind; var game = new FieldGame { Options = options }; AddChild(game); await Wait(() => Find<ScreenHost>(game) is not null, "the game to begin"); var host = Find<ScreenHost>(game)!; var book = host.Book;
        await Press(JoyButton.Start); Want(host.Name0 == "Menu" && host.Visible, "Start did not open the menu"); await Press(JoyButton.B); Want(!host.Visible, "B did not close the menu");
        await Press(JoyButton.Back); Want(host.Name0 == "Bag" && host.Visible, "View did not open the bag"); book.Items.Add(ItemIds.Cubes[CubeMaterial.Skysteel], 3); await Press(JoyButton.RightShoulder); Want(host.Name0 == "Smithy", $"RB from the bag led to {host.Name0}"); await Press(JoyButton.A); Want(book.Items.Worn(Slots.Weapon)!.Cubes.Count == 1 && book.Items.Count(ItemIds.Cubes[CubeMaterial.Skysteel]) == 2, "a cube was not placed");
        var stew = book.Recipes.First(r => r.At == Station.Campfire && r.MinLevel == 1); foreach (var n in stew.Needs) book.Items.Add(n.Item, n.Count); await Press(JoyButton.RightShoulder); Want(host.Name0 == "Craft", $"RB from the smithy led to {host.Name0}");
        for (int i = 0; i < 12 && book.Items.WhyNot(new Make(stew.Id)) is null; i++) { await Press(JoyButton.A); await Press(JoyButton.DpadDown); } Want(book.Items.Count(stew.Makes) == 1, "a meal was not cooked");
        await Press(JoyButton.RightShoulder); Want(host.Name0 == "Stable" && GetViewport().GuiGetFocusOwner() is Card, $"RB from crafting led to {host.Name0}"); await Press(JoyButton.RightShoulder); Want(host.Name0 == "Skills", $"RB from the stable led to {host.Name0}");
        int had = book.Skills.Spent; await Press(JoyButton.A); Want(book.Skills.Spent == had + 1, "a skill point was not spent"); await Press(JoyButton.Y); await Press(JoyButton.Y); Want(book.Skills.Spent == 0, "points did not come back"); await Press(JoyButton.RightShoulder); Want(host.Name0 == "Journal" && book.Pages.Any(p => p.Tracked), "the journal does not show the first quest"); await Press(JoyButton.Start); Want(!host.Visible, "Start did not close the menu"); Want(!GetViewport().Disable3D, "the world stayed hidden");
        await ToSignal(GetTree().CreateTimer(.5), SceneTreeTimer.SignalName.Timeout); Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown, Pressed = true }); await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout); Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown, Pressed = false });
        await Wait(() => host.Visible, "the campfire to offer cooking"); Want(host.Name0 == "Craft", $"the campfire opened {host.Name0}"); host.Close();
        for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); game.QueueFree();
    }
    static T? Find<T>(Node n) where T : class { foreach (var c in n.GetChildren()) { if (c is T t) return t; if (Find<T>(c) is { } deeper) return deeper; } return null; }
    static bool Scrolled(Node n) { for (var p = n.GetParent(); p is not null; p = p.GetParent()) if (p is ScrollContainer) return true; return false; }
    static void Fits(ScreenHost h, string where, List<string> bad)
    {
        var view = new Rect2(0, 0, h.Size.X, h.Size.Y).Grow(1); void Look(Node n)
        {
            if (n is Label { Visible: true } l && l.Text != "") { var box = l.GetGlobalRect(); if (!Scrolled(l) && !view.Encloses(box)) bad.Add($"{where}: '{l.Text}' is outside the view, {box}"); }
            if (n is Card c && (c.Body.GetCombinedMinimumSize().Y > c.Size.Y + 1 || c.Body.GetCombinedMinimumSize().X > c.Size.X + 1)) bad.Add($"{where}: a card is too small for its words, {c.Body.GetCombinedMinimumSize()} in {c.Size}"); foreach (var k in n.GetChildren()) Look(k);
        }
        if (h.Current is { } s) Look(s);
    }
}
