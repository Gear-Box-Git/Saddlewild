using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Items;

/// <summary>One hero's things. Every item is in exactly one of Bag and Chest; Equipped points at items in the bag.
/// Nothing is ever thrown away for want of room: what does not fit goes to the chest, which has no limit.</summary>
public sealed class Inventory(IContentDb content, Hero owner)
{
    /// <summary>Places in the bag. Worn items do not take one.</summary>
    public const int BagSize = 40;
    public const float ChestReach = 12, SmithReach = 14;
    readonly List<ItemInstance> _bag = [], _chest = []; readonly SortedDictionary<string, Guid> _equipped = new(StringComparer.Ordinal); readonly Dictionary<ContentId, ItemDef> _defs = content.All<ItemDef>().ToDictionary(d => d.Id);

    public IReadOnlyList<ItemInstance> Bag => _bag;
    public IReadOnlyList<ItemInstance> Chest => _chest;
    public IReadOnlyDictionary<string, Guid> Equipped => _equipped;
    /// <summary>Goes up with every change.</summary>
    public int Version { get; private set; }
    /// <summary>The Version at which the chest last changed.</summary>
    public int ChestVersion { get; private set; }
    /// <summary>Makes sure a player is sent the truth again, after a request the host had to refuse.</summary>
    internal void Resend() => ChestVersion = ++Version;
    /// <summary>Kills since the last piece of gear, so bad luck has an end.</summary>
    internal float Dry;
    internal WeaponLook? Told;

    public int Used => _bag.Count - _equipped.Count - OnMounts;
    public bool Full => Used >= BagSize;
    /// <summary>The chest stands by the hero's campfire.</summary>
    public bool AtChest => Vector3.Distance(owner.Feet, owner.Campfire) < ChestReach;
    /// <summary>Close enough to a smith to have something made.</summary>
    public bool AtSmith => _smiths.Any(s => Vector2.Distance(s, new(owner.Feet.X, owner.Feet.Z)) < SmithReach);
    readonly Vector2[] _smiths = [.. content.All<World.SpotDef>().Where(s => s.Kind == World.SpotKind.Smith).Select(s => s.Centre)];
    public ItemDef? Def(ContentId id) => _defs.GetValueOrDefault(id);
    /// <summary>Null for something this version of the game does not know.</summary>
    public ItemDef? Def(ItemInstance i) => _defs.GetValueOrDefault(i.Def);
    public ItemInstance? Find(Guid uid) => _bag.Find(i => i.Uid == uid);
    public ItemInstance? Worn(string slot) => _equipped.TryGetValue(slot, out var uid) ? Find(uid) : null;
    public bool IsWorn(Guid uid) => _equipped.ContainsValue(uid) || WearerOf(uid) is not null;
    /// <summary>Which of the hero's mounts wears this tack.</summary>
    public Mounts.MountRecord? WearerOf(Guid uid) { foreach (var m in owner.Stable) if (m.Tack.Contains(uid)) return m; return null; }
    int OnMounts { get { int n = 0; foreach (var m in owner.Stable) foreach (var t in m.Tack) if (Find(t) is not null) n++; return n; } }
    public int Count(ContentId id) { int n = 0; foreach (var i in _bag) if (i.Def == id) n += i.Count; return n; }
    public WeaponShape? ShapeOf(ItemInstance i) => Def(i) is { Kind: ItemKind.Weapon, Model: { } m } ? WeaponShape.Of(m, content) : null;

    // ---- putting in and taking out ----

    /// <summary>Always succeeds. True if any of it had to go to the chest.</summary>
    public bool Add(ItemInstance item)
    {
        Version++; int most = Def(item)?.Stack ?? 1, left = item.Count;
        if (most > 1)
            for (int i = 0; i < _bag.Count && left > 0; i++)
                if (_bag[i].Def == item.Def && _bag[i].Count < most) { int n = Math.Min(left, most - _bag[i].Count); _bag[i] = _bag[i] with { Count = _bag[i].Count + n }; left -= n; }
        bool first = left == item.Count;
        while (left > 0)
        {
            if (Full) { Store(item with { Uid = first ? item.Uid : Guid.NewGuid(), Count = left }); return true; }
            int n = Math.Min(left, Math.Max(1, most)); _bag.Add(item with { Uid = first ? item.Uid : Guid.NewGuid(), Count = n }); left -= n; first = false;
        }
        return false;
    }
    public bool Add(ContentId id, int count) => Add(new(Guid.NewGuid(), id, 1, Rarity.Common, count, []));

    void Store(ItemInstance item)
    {
        ChestVersion = Version;
        if (Def(item) is { Stack: > 1 }) for (int i = 0; i < _chest.Count; i++) if (_chest[i].Def == item.Def) { _chest[i] = _chest[i] with { Count = (int)Math.Min(int.MaxValue, (long)_chest[i].Count + item.Count) }; return; }
        _chest.Add(item);
    }

    /// <summary>Uses up things from the bag, or does nothing and returns false if there are too few.</summary>
    public bool Take(ContentId id, int count)
    {
        if (count < 1 || Count(id) < count) return false;
        for (int i = _bag.Count - 1; i >= 0 && count > 0; i--)
        {
            if (_bag[i].Def != id || IsWorn(_bag[i].Uid)) continue;
            int n = Math.Min(count, _bag[i].Count); count -= n; if (n == _bag[i].Count) _bag.RemoveAt(i); else _bag[i] = _bag[i] with { Count = _bag[i].Count - n };
        }
        Version++; return true;
    }

    /// <summary>Takes out some or all of one thing for someone else, under a new name so that no two things ever share one. Check first that it is here and not worn.</summary>
    internal ItemInstance HandOver(Guid uid, int count)
    {
        int at = _bag.FindIndex(i => i.Uid == uid); var item = _bag[at]; if (count < 1 || count > item.Count || IsWorn(uid)) throw new InvalidOperationException("That cannot be handed over.");
        if (count == item.Count) _bag.RemoveAt(at); else _bag[at] = item with { Count = item.Count - count }; Version++; return item with { Uid = Guid.NewGuid(), Count = count };
    }

    // ---- what a player can ask ----

    /// <summary>Why this cannot be done now, in words for the player, or null if it can.</summary>
    public string? WhyNot(ItemOrder order)
    {
        ItemInstance? Mine(Guid id) => Find(id); const string gone = "you no longer have that";
        switch (order)
        {
            case Equip o:
                return Mine(o.Item) is not { } e ? gone : Def(e) is not { Slot: not null } ed ? "that cannot be worn" : !ed.Suits(owner.Class) ? "made for another class" : IsWorn(o.Item) ? "already in use" : null;
            case Unequip o:
                return !_equipped.ContainsKey(o.Slot) ? "nothing is worn there" : o.Slot == Slots.Weapon ? "you always carry a weapon" : Full ? "your bag is full" : null;
            case PlaceCube o:
                {
                    if (Mine(o.Weapon) is not { } w) return gone; if (ShapeOf(w) is not { } shape) return "only weapons take cubes"; if (!Enum.IsDefined(o.Cube.Material)) return gone;
                    if (w.Cubes.Count >= Formulas.MaxWeaponCubes) return $"it already has {Formulas.MaxWeaponCubes} cubes";
                    return shape.WhyNot(w.Cubes, Cell.Of(o.Cube)) ?? (Count(ItemIds.Cubes[o.Cube.Material]) < 1 ? "you have none of those left" : null);
                }
            case RemoveCube o: return Mine(o.Weapon) is not { } r ? gone : r.Cubes.Any(c => (c.X, c.Y, c.Z) == (o.X, o.Y, o.Z)) ? null : "there is no cube there";
            case MoveCubes o: return o.From == o.To || Mine(o.From) is not { } a || Mine(o.To) is not { } b ? gone : ShapeOf(b) is null ? "only weapons take cubes" : a.Cubes.Count == 0 ? "it has no cubes" : null;
            case TakeFromChest o: return _chest.Find(i => i.Uid == o.Item) is not { } c ? gone : !AtChest ? "your chest is by the campfire" : Def(c) is not { } cd ? "made by a newer version of the game" : Full && !Fits(c, cd) ? "your bag is full" : null;
            case PutInChest o: return Mine(o.Item) is null ? gone : IsWorn(o.Item) ? "take it off first" : !AtChest ? "your chest is by the campfire" : null;
            case BreakDown o: return Mine(o.Item) is not { } j ? gone : Def(j) is not { Made: true } ? "only gear can be broken down" : IsWorn(o.Item) ? "take it off first" : null;
            case Temper o: return Mine(o.Item) is not { } t ? gone : Def(t) is not { Made: true } ? "only gear can be tempered" : t.Level >= owner.Level ? "already as strong as you are" : Count(ItemIds.Scrap) < TemperCost(t) ? $"needs {TemperCost(t)} scrap" : null;
            case Make o: return !content.Has<RecipeDef>(o.Recipe) ? "not possible" : WhyNot(content.Get<RecipeDef>(o.Recipe));
            case Eat o: return Def(o.Meal) is not { Meal: not null } ? "that is not a meal" : Count(o.Meal) < 1 ? gone : owner.SinceHurt < Calm ? "not in the middle of a fight" : null;
            default: return "not possible";
        }
    }
    /// <summary>Seconds without a scratch before anyone sits down to eat.</summary>
    const float Calm = 5;
    string? WhyNot(RecipeDef r)
    {
        var makes = Def(r.Makes)!; if (!makes.Suits(owner.Class)) return "made for another class"; if (owner.Level < r.MinLevel) return $"from level {r.MinLevel}";
        if (r.At == Station.Campfire ? !AtChest : !AtSmith) return r.At == Station.Campfire ? "you need a campfire" : "you need a smith";
        if (makes.Kind == ItemKind.Potion && owner.Potions + r.Count > LootSystem.MostPotions) return $"you can only carry {LootSystem.MostPotions} potions";
        foreach (var n in r.Needs) if (Count(n.Item) is var have && have < n.Count) return $"needs {n.Count - have} more {content.Text(Def(n.Item)!.NameKey)}";
        return null;
    }
    bool Fits(ItemInstance i, ItemDef d) => d.Stack > 1 && _bag.Where(b => b.Def == i.Def).Sum(b => d.Stack - b.Count) >= i.Count;

    public int TemperCost(ItemInstance i) => Math.Max(0, owner.Level - i.Level) * 2;
    public static int ScrapFrom(ItemInstance i) => 2 + 2 * (int)i.Rarity;

    /// <summary>Does it, or changes nothing and says why.</summary>
    public string? Do(ItemOrder order)
    {
        if (WhyNot(order) is { } no) return no;
        Version++;
        switch (order)
        {
            case Equip o: _equipped[Def(Find(o.Item)!)!.Slot!] = o.Item; break;
            case Unequip o: _equipped.Remove(o.Slot); break;
            case PlaceCube o: Take(ItemIds.Cubes[o.Cube.Material], 1); { var w = Find(o.Weapon)!; Put(w with { Cubes = [.. w.Cubes, o.Cube] }); } break;
            case RemoveCube o:
                {
                    var w = Find(o.Weapon)!; var gone = w.Cubes.First(c => (c.X, c.Y, c.Z) == (o.X, o.Y, o.Z)); var rest = w.Cubes.Where(c => c != gone);
                    var (held, loose) = ShapeOf(w) is { } s ? s.Settle(rest) : ([], [.. rest]); Put(w with { Cubes = held }); loose.Add(gone); Refund(loose); break;
                }
            case MoveCubes o:
                {
                    var giver = Find(o.From)!; var to = Find(o.To)!; var both = new List<WeaponCube>(to.Cubes); both.AddRange(giver.Cubes);
                    var (held, loose) = ShapeOf(to)!.Settle(both);
                    // Settle lists cubes from the weapon outwards, so cutting the end never leaves one hanging.
                    if (held.Count > Formulas.MaxWeaponCubes) { loose.AddRange(held.Skip(Formulas.MaxWeaponCubes)); held.RemoveRange(Formulas.MaxWeaponCubes, held.Count - Formulas.MaxWeaponCubes); }
                    Put(giver with { Cubes = [] }); Put(to with { Cubes = held }); Refund(loose); break;
                }
            case TakeFromChest o: { int i = _chest.FindIndex(c => c.Uid == o.Item); var c = _chest[i]; _chest.RemoveAt(i); ChestVersion = Version; Add(c); break; }
            case PutInChest o: { int i = _bag.FindIndex(c => c.Uid == o.Item); var c = _bag[i]; _bag.RemoveAt(i); Store(c); break; }
            case BreakDown o: { int i = _bag.FindIndex(c => c.Uid == o.Item); var c = _bag[i]; _bag.RemoveAt(i); Refund(c.Cubes); Add(ItemIds.Scrap, ScrapFrom(c)); break; }
            case Temper o: { var t = Find(o.Item)!; Take(ItemIds.Scrap, TemperCost(t)); Put(t with { Level = owner.Level }); break; }
            case Eat o: Take(o.Meal, 1); owner.Meal = Def(o.Meal); owner.MealLeft = owner.Meal!.Meal!.Minutes * 60; break;
            case Make o:
                {
                    var r = content.Get<RecipeDef>(o.Recipe); var d = Def(r.Makes)!; foreach (var n in r.Needs) Take(n.Item, n.Count);
                    if (d.Kind == ItemKind.Potion) owner.Potions += r.Count; else if (d.Made) Add(new(Guid.NewGuid(), d.Id, owner.Level, r.Rarity, 1, [], r.Gifts)); else Add(d.Id, r.Count); break;
                }
        }
        return null;
    }
    void Put(ItemInstance changed) => _bag[_bag.FindIndex(i => i.Uid == changed.Uid)] = changed;
    void Refund(IEnumerable<WeaponCube> cubes) { foreach (var g in cubes.GroupBy(c => c.Material)) Add(ItemIds.Cubes[g.Key], g.Count()); }

    // ---- loading ----

    /// <summary>Replaces everything with what the host or a save says. For saves use Restore, which also repairs.</summary>
    public void Load(IEnumerable<ItemInstance> bag, IEnumerable<KeyValuePair<string, Guid>> equipped, IEnumerable<ItemInstance> chest)
    {
        var b = bag.ToList(); var c = chest.ToList(); var e = equipped.ToList();
        _bag.Clear(); _bag.AddRange(b); _chest.Clear(); _chest.AddRange(c); _equipped.Clear(); foreach (var (k, v) in e) _equipped[k] = v; ChestVersion = ++Version;
    }

    /// <summary>A hero's things from a save. Repairs what is wrong and loses nothing of value: cubes that no longer fit are returned,
    /// things this version does not know wait in the chest, and a second copy of the same item is dropped.</summary>
    public static Inventory Restore(IContentDb content, Hero owner, IEnumerable<ItemInstance> bag, IEnumerable<KeyValuePair<string, Guid>> equipped, IEnumerable<ItemInstance> chest)
    {
        var inv = new Inventory(content, owner); var seen = new HashSet<Guid>(); var cubes = new List<WeaponCube>();
        foreach (var i in bag) if (Fix(i) is { } ok) { if (inv.Def(ok) is null) inv._chest.Add(ok); else inv._bag.Add(ok); }
        foreach (var i in chest) if (Fix(i) is { } ok) inv._chest.Add(ok);
        foreach (var (slot, uid) in equipped) if (inv.Find(uid) is { } w && inv.Def(w) is { } d && d.Slot == slot && d.Suits(owner.Class)) inv._equipped[slot] = uid;
        if (inv.Worn(Slots.Weapon) is null)
        {
            var any = inv._bag.Find(i => inv.Def(i) is { Slot: Slots.Weapon } d && d.Suits(owner.Class)); if (any is null) inv._bag.Add(any = First(owner)); inv._equipped[Slots.Weapon] = any.Uid;
        }
        inv.Refund(cubes); inv.ChestVersion = ++inv.Version; return owner.Items = inv;

        ItemInstance? Fix(ItemInstance i)
        {
            if (i.Count < 1 || !seen.Add(i.Uid)) return null;
            i = i with { Level = Math.Clamp(i.Level, 1, Formulas.LevelCap), Rarity = (Rarity)Math.Min((int)i.Rarity, (int)Rarity.Bellforged), Cubes = i.Cubes ?? [] };
            if (i.Cubes.Count == 0 || inv.Def(i) is null) return i;
            var known = i.Cubes.Where(c => Enum.IsDefined(c.Material)).ToList(); List<WeaponCube> held = [], loose = known; if (inv.ShapeOf(i) is { } s) (held, loose) = s.Settle(known);
            if (held.Count > Formulas.MaxWeaponCubes) { loose.AddRange(held.Skip(Formulas.MaxWeaponCubes)); held.RemoveRange(Formulas.MaxWeaponCubes, held.Count - Formulas.MaxWeaponCubes); }
            cubes.AddRange(loose); return i with { Cubes = held };
        }
    }

    /// <summary>What a new hero starts with: the plain weapon of their class.</summary>
    public static Inventory Fresh(IContentDb content, Hero owner) => Restore(content, owner, [], [], []);
    static ItemInstance First(Hero h) => new(Guid.NewGuid(), ItemIds.FirstWeapon[h.Class], h.Level, Rarity.Common, 1, []);
}
