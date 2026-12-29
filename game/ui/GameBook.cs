using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Net;
using Saddlewild.Sim.Progression;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Ui;

/// <summary>Lets the menus read the hero being played.</summary>
public sealed class GameBook(ISession session, IGoods goods) : IBook
{
    Hero Me => session.Me!;
    public HeroClass Class => Me.Class; public int Level => Me.Level; public SkillBook Skills => Me.Skills!; public bool ByCampfire => SkillOrders.ByCampfire(Me);
    public string? Raise(ContentId node) => Ask(new RaiseSkill(node)); public string? Respec() => Ask(new Respec());
    /// <summary>Answers at once, even while the world is paused. In a friend's world the host is asked as well, and has the last word.</summary>
    string? Ask(IHeroCommand order) { string? why = SkillOrders.Do(Me, order); if (why is null && session is NetClient) session.Do(order); return why; }
    public IGoods Goods => goods;
    IContentDb Db => session.World!.Context.Content;
    public string NoPages => session is NetClient ? "Your quests wait in your own world. Here you help your friend." : "People you meet will ask for help. What they ask is kept here, so you can leave it and come back.";
    /// <summary>Quests under way, done, or on offer. Steps still to come are not told.</summary>
    public IReadOnlyList<JournalPage> Pages => session is NetClient ? [] : PagesOf(Db, Me.Facts, Me.Tracked);
    public static IReadOnlyList<JournalPage> PagesOf(IContentDb db, IFactStore facts, string pinned)
    {
        var all = new List<JournalPage>(); string? following = QuestLog.Tracked(db, facts, pinned)?.Def.Id.Value;
        foreach (var v in QuestLog.All(db, facts))
        {
            var d = v.Def; if (v.State == QuestState.Locked || v.State == QuestState.Offered && d.Giver is null) continue;
            var steps = new List<JournalStep>(); string about = "";
            if (v.State == QuestState.Offered) { var who = db.Get<NpcDef>(d.Giver!.Value); about = $"{Words.Of(db, who.NameKey)} has something to ask you, at {Words.Of(db, db.Get<LocationDef>(who.Place).NameKey)}."; }
            else for (int i = 0; i <= Math.Min(v.Step, d.Steps.Count - 1); i++)
                {
                    bool now = i == v.Step; int have = now ? 0 : 1, need = 1;
                    // One goal shows its count; several show how many are met. When any one will do there is nothing to count.
                    if (now && !d.Steps[i].AnyGoal) (have, need) = v.Goals.Count == 1 ? (v.Goals[0].Have, v.Goals[0].Goal.Count) : (v.Goals.Count(g => g.Met), v.Goals.Count);
                    steps.Add(new(Words.Of(db, d.Steps[i].TextKey), !now, now, have, need));
                }
            all.Add(new(d.Id.Value, Words.Of(db, d.NameKey), about, d.Main, d.Level, v.State switch { QuestState.Offered => PageState.Offered, QuestState.Active => PageState.Active, _ => PageState.Done }, d.Id.Value == following, steps, d.RewardXp));
        }
        return all;
    }
    /// <summary>Shown at once. The rules take the same order at the next tick, and save it.</summary>
    public string? Track(string quest)
    {
        if (Db.All<QuestDef>().FirstOrDefault(q => q.Id.Value == quest) is not { } d || QuestLog.StateOf(d, Me.Facts) != QuestState.Active) return "That is not under way"; Me.Tracked = quest; session.Do(new TrackQuest(d.Id)); return null;
    }
    public string Text(string key) => session.World!.Context.Content.Text(key);
}

/// <summary>A small bag kept in memory: the class's weapon and some cubes to try on it. It stands in until the item rules are merged, and changes looks only.</summary>
public sealed class TrialGoods : IGoods
{
    readonly List<ItemInstance> _bag = [], _chest = []; readonly Dictionary<string, Guid> _worn = []; readonly Dictionary<string, HashSet<(int, int, int)>> _shapes = [];
    public IReadOnlyList<ItemInstance> Bag => _bag; public IReadOnlyList<ItemInstance> Chest => _chest; public IReadOnlyDictionary<string, Guid> Equipped => _worn;
    public TrialGoods(HeroClass kind, int level)
    {
        var w = new ItemInstance(Guid.NewGuid(), new(kind switch { HeroClass.Warden => "weapon.mace", HeroClass.Fletcher => "weapon.bow", HeroClass.Stormhand => "weapon.staff", _ => "weapon.twinblade" }), level, Rarity.Common, 1, []); _bag.Add(w); _worn["weapon"] = w.Uid;
        foreach (var (id, n) in new[] { ("cube.skysteel", 14), ("cube.copper", 22), ("cube.oak", 40), ("cube.saddle_gold", 3) }) _bag.Add(new(Guid.NewGuid(), new(id), 1, Rarity.Common, n, []));
    }
    public void Add(ItemInstance item, bool chest = false) => (chest ? _chest : _bag).Add(item);
    static readonly string[] Cubes = ["cube.skysteel", "cube.copper", "cube.oak", "cube.saddle_gold"];
    public ItemFace Face(ItemInstance i) => i.Def.Value switch
    {
        "weapon.mace" => new("Ferry mace", "Mace", "", "mace", "weapon", i.Def.Value), "weapon.sword" => new("Ferrywake", "Sword", "", "saddle_strike", "weapon", i.Def.Value), "weapon.bow" => new("Reed bow", "Bow", "", "gliding", "weapon", i.Def.Value), "weapon.staff" => new("Hazel staff", "Staff", "", "charge", "weapon", i.Def.Value), "weapon.twinblade" => new("Market blades", "Twin blades", "", "saddle_strike", "weapon", i.Def.Value),
        "cube.skysteel" => new("Skysteel", "Weapon cube", "Makes a weapon faster.", "skysteel", "", ""), "cube.copper" => new("Copper", "Weapon cube", "Makes a weapon hit harder.", "copper", "", ""), "cube.oak" => new("Oak", "Weapon cube", "Makes a weapon easier to handle.", "oak", "", ""), "cube.saddle_gold" => new("Saddle gold", "Weapon cube", "Makes a weapon stronger while riding.", "saddle_gold", "", ""),
        var id => new(id, "Thing", "", PixelIcons.For(id), "", ""),
    };
    int Find(Guid id) => _bag.FindIndex(i => i.Uid == id);
    public string? Equip(Guid id) { int n = Find(id); if (n < 0) return "You do not have that"; _worn[Face(_bag[n]).Slot] = id; return null; }
    public string? Unequip(string slot) => slot == "weapon" ? "Keep a weapon in hand" : _worn.Remove(slot) ? null : "Nothing there";
    public string? TakeFromChest(Guid id) { int n = _chest.FindIndex(i => i.Uid == id); if (n < 0) return "It is gone"; _bag.Add(_chest[n]); _chest.RemoveAt(n); return null; }
    public int Stock(CubeMaterial m) => _bag.Where(i => i.Def.Value == Cubes[(int)m]).Sum(i => i.Count);
    public bool Solid(ItemInstance w, int x, int y, int z)
    {
        string id = Face(w).Model; if (!_shapes.TryGetValue(id, out var cells))
        {
            _shapes[id] = cells = []; var d = ModelData.Load(id);
            foreach (var b in d.Boxes) { var lo = (Vector3I)(b.At / d.Unit + Vector3.One * .01f).Floor(); var hi = (Vector3I)((b.At + b.Size) / d.Unit - Vector3.One * .01f).Ceil(); for (int i = lo.X; i < hi.X; i++) for (int j = lo.Y; j < hi.Y; j++) for (int k = lo.Z; k < hi.Z; k++) cells.Add((i, j, k)); }
        }
        return cells.Contains((x, y, z));
    }
    static readonly (int X, int Y, int Z)[] Sides = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];
    public string? CannotPlace(Guid id, WeaponCube c)
    {
        int n = Find(id); if (n < 0) return "You do not have that"; var w = _bag[n]; if (w.Cubes.Count >= Formulas.MaxWeaponCubes) return $"{Formulas.MaxWeaponCubes} cubes is the most it can hold"; if (Stock(c.Material) < 1) return "You have none of those left";
        if (Solid(w, c.X, c.Y, c.Z) || w.Cubes.Any(o => (o.X, o.Y, o.Z) == (c.X, c.Y, c.Z))) return "Something is there already"; return Sides.Any(s => Solid(w, c.X + s.X, c.Y + s.Y, c.Z + s.Z) || w.Cubes.Any(o => (o.X, o.Y, o.Z) == (c.X + s.X, c.Y + s.Y, c.Z + s.Z))) ? null : "It has to touch the weapon";
    }
    public string? Place(Guid id, WeaponCube c) { if (CannotPlace(id, c) is { } why) return why; int n = Find(id); _bag[n] = _bag[n] with { Cubes = [.. _bag[n].Cubes, c] }; Stack(c.Material, -1); return null; }
    public string? Remove(Guid id, sbyte x, sbyte y, sbyte z)
    {
        int n = Find(id); if (n < 0) return "You do not have that"; var w = _bag[n]; var left = w.Cubes.Where(c => (c.X, c.Y, c.Z) != (x, y, z)).ToList(); if (left.Count == w.Cubes.Count) return "No cube there";
        // Whatever hung only from it comes off too.
        var held = new HashSet<WeaponCube>(); bool more = true; while (more) { more = false; foreach (var c in left) if (!held.Contains(c) && Sides.Any(s => Solid(w, c.X + s.X, c.Y + s.Y, c.Z + s.Z) || held.Any(o => (o.X, o.Y, o.Z) == (c.X + s.X, c.Y + s.Y, c.Z + s.Z)))) more |= held.Add(c); }
        foreach (var c in w.Cubes) if (!held.Contains(c)) Stack(c.Material, 1); _bag[n] = w with { Cubes = [.. left.Where(held.Contains)] }; return null;
    }
    void Stack(CubeMaterial m, int by) { int n = _bag.FindIndex(i => i.Def.Value == Cubes[(int)m]); if (n < 0) { if (by > 0) _bag.Add(new(Guid.NewGuid(), new(Cubes[(int)m]), 1, Rarity.Common, by, [])); return; } var s = _bag[n]; if (s.Count + by <= 0) _bag.RemoveAt(n); else _bag[n] = s with { Count = s.Count + by }; }
}
