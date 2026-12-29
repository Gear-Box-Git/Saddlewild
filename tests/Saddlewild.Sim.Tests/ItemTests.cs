using System.Numerics; using System.Text.Json;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Progression;
using Xunit;

public class ItemTests
{
    static readonly ContentDb Db = ContentDb.Load();
    static Hero New(HeroClass c = HeroClass.Warden, int level = 5) { var h = new Hero { Class = c, Level = level }; Inventory.Fresh(Db, h); HeroStats.Refresh(h); h.Health = h.MaxHealth; return h; }
    static ItemInstance Piece(string id, int level = 5, Rarity r = Rarity.Common, params WeaponCube[] cubes) => new(Guid.NewGuid(), new(id), level, r, 1, cubes);
    static ItemInstance Weapon(Hero h) => h.Items!.Worn(Slots.Weapon)!;
    static ContentId Id(CubeMaterial m) => ItemIds.Cubes[m];

    /// <summary>Every cube a hero owns, loose or placed, by material.</summary>
    static int[] Cubes(Inventory i)
    {
        var n = new int[4]; foreach (var x in i.Bag.Concat(i.Chest)) { foreach (var c in x.Cubes) n[(int)c.Material]++; foreach (var (m, id) in ItemIds.Cubes) if (x.Def == id) n[(int)m] += x.Count; } return n;
    }
    static List<Cell> Free(Inventory i, ItemInstance w)
    {
        var shape = i.ShapeOf(w)!; return [.. shape.Cells.Concat(w.Cubes.Select(c => Cell.Of(c))).SelectMany(c => Cell.Sides.Select(s => c + s)).Distinct().Where(c => shape.WhyNot(w.Cubes, c) is null).OrderBy(c => (c.X, c.Y, c.Z))];
    }

    [Fact] public void EveryItemAndTableIsComplete()
    {
        var text = Db.All<TextDef>().Select(t => t.Id.Value).ToHashSet(); var items = Db.All<ItemDef>();
        Assert.All(items, d =>
        {
            Assert.Contains(d.NameKey, text); if (d.Slot is not null) Assert.Contains(d.Slot, Slots.All); Assert.Equal(d.Kind == ItemKind.Weapon, d.Slot == Slots.Weapon); Assert.Equal(!d.Made, d.Stack > 1); Assert.Equal(d.Kind == ItemKind.Tack, d.Tack is not null); Assert.Equal(d.Tack is null, d.Perks is null); if (d.Tack is not null) { Assert.Contains(d.Tack, Saddlewild.Sim.Mounts.TackSlots.All); Assert.Null(d.Slot); }
            if (d.Kind == ItemKind.Weapon) { Assert.Single(d.Classes!); Assert.NotEmpty(WeaponShape.Of(d.Model!, Db).Cells); }
        });
        foreach (var c in Enum.GetValues<HeroClass>()) foreach (var s in Slots.All) Assert.Contains(items, d => d.Slot == s && d.Weight > 0 && d.MinLevel == 1 && d.Suits(c));
        foreach (var s in Saddlewild.Sim.Mounts.TackSlots.All) Assert.Contains(items, d => d.Tack == s && d.Weight > 0 && d.MinLevel == 1);
        foreach (var t in Enum.GetValues<ItemTrait>()) { Assert.Contains("trait." + t.ToString().ToLowerInvariant(), text); Assert.Contains("trait." + t.ToString().ToLowerInvariant() + ".about", text); }
        foreach (var t in Db.All<LootTableDef>()) { Assert.Equal(5, t.Rarity.Length); Assert.All(t.Drops, d => { Assert.True(d.Item == ItemIds.AnyCube || items.Any(i => i.Id == d.Item), $"{t.Id} drops {d.Item}"); Assert.InRange(d.Min, 1, d.Max); }); }
        foreach (var e in Db.All<EnemyDef>()) Db.Get<LootTableDef>(e.LootTable);
        foreach (var m in Db.All<Saddlewild.Sim.Mounts.MountDef>()) Assert.Equal(ItemKind.Food, Db.Get<ItemDef>(m.Food).Kind);
    }

    [Fact] public void AFreshHeroHitsExactlyAsTheBriefSays()
    {
        foreach (var c in Enum.GetValues<HeroClass>()) for (int level = 1; level <= 30; level++) { var h = New(c, level); Assert.Equal((float)Formulas.WeaponPower(level), h.HitPower(DamageSource.Basic), 3); Assert.Equal(Formulas.PlayerHealth(level), h.MaxHealth); Assert.Equal(0, h.Armour); }
    }

    [Fact] public void EveryWeaponHasRoomForAllItsCubesOutsideTheHand()
    {
        foreach (var c in Enum.GetValues<HeroClass>())
        {
            var h = New(c); var i = h.Items!; i.Add(Id(CubeMaterial.Copper), 40); var r = new SimRandom((ulong)c + 3); int placed = 0;
            for (; placed < 40; placed++) { var w = Weapon(h); var free = Free(i, w); if (w.Cubes.Count == 32) break; var at = free[r.Range(0, free.Count)]; Assert.False(i.ShapeOf(w)!.KeptClear(at)); Assert.Null(i.Do(new PlaceCube(w.Uid, new((sbyte)at.X, (sbyte)at.Y, (sbyte)at.Z, CubeMaterial.Copper)))); }
            Assert.Equal(32, placed); var full = Weapon(h); Assert.NotNull(i.Do(new PlaceCube(full.Uid, new(0, 0, 0, CubeMaterial.Copper)))); Assert.Equal(8, i.Count(Id(CubeMaterial.Copper)));
            HeroStats.Refresh(h); Assert.Equal((float)Formulas.WeaponPower(5) * 1.4f, h.HitPower(DamageSource.Basic), 2);
        }
    }

    [Fact] public void CubesMustTouchAndMayNotOverlap()
    {
        var h = New(); var i = h.Items!; i.Add(Id(CubeMaterial.Oak), 9); var w = Weapon(h).Uid; string? Put(int x, int y, int z) => i.Do(new PlaceCube(w, new((sbyte)x, (sbyte)y, (sbyte)z, CubeMaterial.Oak)));
        Assert.NotNull(Put(0, 14, 0)); Assert.NotNull(Put(0, 0, 1)); Assert.NotNull(Put(0, 21, 0)); Assert.NotNull(Put(0, 60, 0)); Assert.Equal(9, i.Count(Id(CubeMaterial.Oak)));
        Assert.Null(Put(0, 20, 0)); Assert.Null(Put(0, 21, 0)); Assert.Null(Put(0, 22, 0)); Assert.NotNull(Put(0, 22, 0));
        Assert.Null(i.Do(new RemoveCube(w, 0, 20, 0))); Assert.Empty(Weapon(h).Cubes); Assert.Equal(9, i.Count(Id(CubeMaterial.Oak)));
        Assert.NotNull(i.Do(new PlaceCube(w, new(0, 20, 0, CubeMaterial.Skysteel))));
    }

    [Fact] public void FullBagsGoToTheChestAndNothingIsLost()
    {
        var h = New(); var i = h.Items!; for (int n = 0; n < 60; n++) Assert.Equal(n >= Inventory.BagSize, i.Add(Piece("gear.head.cap")));
        Assert.Equal(20, i.Chest.Count); Assert.True(i.Full); Assert.True(i.Add(ItemIds.Scrap, 5)); Assert.Equal(21, i.Chest.Count); Assert.True(i.Add(ItemIds.Scrap, 5)); Assert.Equal(21, i.Chest.Count);
        Assert.NotNull(i.Do(new TakeFromChest(i.Chest[0].Uid))); Assert.Null(i.Do(new BreakDown(i.Bag[5].Uid)));          // a place is freed and the scrap takes it
        Assert.Null(i.Do(new BreakDown(i.Bag[5].Uid))); Assert.Null(i.Do(new TakeFromChest(i.Chest[0].Uid))); Assert.Equal(19, i.Chest.Count(c => c.Def.Value == "gear.head.cap"));
        h.Feet = new(100, 0, 0); Assert.Equal("your chest is by the campfire", i.WhyNot(new PutInChest(i.Bag[5].Uid)));
    }

    [Fact] public void OnlyOwnClassGearCanBeWornAndSwappingNeedsNoRoom()
    {
        var h = New(); var i = h.Items!; var bow = Piece("weapon.bow.field"); var sword = Piece("weapon.sword.field"); i.Add(bow); i.Add(sword); while (!i.Full) i.Add(Piece("gear.head.cap"));
        Assert.NotNull(i.Do(new Equip(bow.Uid))); Assert.Null(i.Do(new Equip(sword.Uid))); Assert.Equal(sword.Uid, Weapon(h).Uid); Assert.True(i.Full);
        Assert.NotNull(i.Do(new Unequip(Slots.Weapon))); Assert.NotNull(i.Do(new BreakDown(sword.Uid))); Assert.Null(i.Do(new Equip(i.Bag.First(b => b.Def.Value == "gear.head.cap").Uid))); Assert.False(i.Full);
    }

    [Fact] public void AnOldWeaponFallsBehindALittleAndScrapBringsItBack()
    {
        var h = New(level: 5); var i = h.Items!; h.Level = 20; HeroStats.Refresh(h); float full = (float)Formulas.WeaponPower(20); Assert.Equal(full * 0.8f, h.HitPower(DamageSource.Basic), 1);
        Assert.Equal("needs 30 scrap", i.Do(new Temper(Weapon(h).Uid))); i.Add(ItemIds.Scrap, 31); Assert.Null(i.Do(new Temper(Weapon(h).Uid))); HeroStats.Refresh(h); Assert.Equal(full, h.HitPower(DamageSource.Basic), 1); Assert.Equal(1, i.Count(ItemIds.Scrap));
        Assert.True(new[] { 1, 9, 20, 30 }.Zip([9, 20, 30], (a, b) => HeroStats.Quality(a, b) * Formulas.WeaponPower(b) > Formulas.WeaponPower(a)).All(x => x), "a level must always make you stronger, whatever you carry");
    }

    /// <summary>Thousands of random requests, sensible and not: nothing may vanish, double or break a rule.</summary>
    [Fact] public void RandomOrdersNeverLoseOrInventAnything()
    {
        Parallel.For(0, 16, seed =>
        {
            var r = new SimRandom((ulong)seed + 1); var h = New((HeroClass)(seed % 4), 12); var i = h.Items!; foreach (var m in Enum.GetValues<CubeMaterial>()) i.Add(Id(m), 30); var cubes = Cubes(i); int gear = 1, scrap = 0;
            for (int n = 0; n < 2500; n++)
            {
                h.Feet = r.Range(0, 3) == 0 ? new(500, 0, 0) : default; if (r.Range(0, 20) == 0) { i.Add(LootSystem.Gear(Db, r.Range(1, 13), r.Range(0, 4) == 0 ? HeroClass.Fletcher : h.Class, (Rarity)r.Range(0, 5), ref r)); gear++; }
                Guid Any() => i.Bag.Count == 0 || r.Range(0, 30) == 0 ? Guid.NewGuid() : i.Bag[r.Range(0, i.Bag.Count)].Uid; var w = Weapon(h); var wide = i.Bag.Where(b => i.ShapeOf(b) is not null).ToList(); var pick = wide[r.Range(0, wide.Count)];
                ItemOrder o;
                switch (r.Range(0, 11))
                {
                    case 0: o = new Equip(Any()); break; case 1: o = new Unequip(Slots.All[r.Range(0, 5)]); break; case 2: o = new MoveCubes(w.Uid, pick.Uid); break; case 3: o = new MoveCubes(pick.Uid, w.Uid); break;
                    case 4: o = new TakeFromChest(i.Chest.Count == 0 ? Guid.NewGuid() : i.Chest[r.Range(0, i.Chest.Count)].Uid); break; case 5: o = new PutInChest(Any()); break; case 6: o = new BreakDown(Any()); break; case 7: o = new Temper(Any()); break;
                    case 8 when pick.Cubes.Count > 0: { var c = pick.Cubes[r.Range(0, pick.Cubes.Count)]; o = new RemoveCube(pick.Uid, c.X, c.Y, c.Z); break; }
                    default: { var free = Free(i, pick); var c = free.Count == 0 || r.Range(0, 9) == 0 ? new Cell(r.Range(-30, 30), r.Range(-30, 30), r.Range(-30, 30)) : free[r.Range(0, free.Count)]; o = new PlaceCube(pick.Uid, new((sbyte)c.X, (sbyte)c.Y, (sbyte)c.Z, (CubeMaterial)r.Range(0, 4))); break; }
                }
                int before = i.Version; var broken = o is BreakDown b2 ? i.Find(b2.Item) : null; int cost = o is Temper t2 && i.Find(t2.Item) is { } ti ? i.TemperCost(ti) : 0; string? no = i.Do(o);
                if (no is not null) Assert.Equal(before, i.Version); else { Assert.True(i.Version > before); if (broken is not null) { gear--; scrap += Inventory.ScrapFrom(broken); } scrap -= cost; }
                var all = i.Bag.Concat(i.Chest).ToList(); Assert.Equal(all.Count, all.Select(x => x.Uid).Distinct().Count()); Assert.All(all, x => Assert.True(x.Count > 0));
                Assert.Equal(cubes, Cubes(i)); Assert.Equal(gear, all.Count(x => i.Def(x)!.Made)); Assert.Equal(scrap, all.Where(x => x.Def == ItemIds.Scrap).Sum(x => x.Count));
                Assert.True(i.Used <= Inventory.BagSize, $"{i.Used} in the bag after {o}"); Assert.All(i.Equipped, e => Assert.Equal(e.Key, i.Def(i.Find(e.Value)!)!.Slot)); Assert.NotNull(i.Worn(Slots.Weapon));
                foreach (var x in all) if (x.Cubes.Count > 0) { Assert.InRange(x.Cubes.Count, 1, 32); Assert.Empty(i.ShapeOf(x)!.Settle(x.Cubes).Loose); }
            }
        });
    }

    [Fact] public void ASaveComesBackTheSameAndDamageIsRepaired()
    {
        var h = New(); var i = h.Items!; i.Add(Id(CubeMaterial.Copper), 3); i.Do(new PlaceCube(Weapon(h).Uid, new(0, 20, 0, CubeMaterial.Copper))); var r = new SimRandom(4); var rare = LootSystem.Gear(Db, 5, h.Class, Rarity.Bellforged, ref r); Assert.Equal(3, rare.Traits!.Count); i.Add(rare); i.Do(new Equip(rare.Uid));
        T Trip<T>(T x) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(x))!; var h2 = new Hero { Class = h.Class, Level = 5 };
        var back = Inventory.Restore(Db, h2, Trip(i.Bag), Trip(i.Equipped), Trip(i.Chest)); Assert.Same(back, h2.Items); Assert.Equal(JsonSerializer.Serialize(i.Bag), JsonSerializer.Serialize(back.Bag)); Assert.Equal(HeroStats.GearOf(i, 5), HeroStats.GearOf(back, 5));

        var w = Piece("weapon.mace.field", 99, Rarity.Fine, new(0, 20, 0, CubeMaterial.Oak), new(0, 20, 0, CubeMaterial.Oak), new(9, 90, 9, CubeMaterial.Copper), new(0, 0, 0, CubeMaterial.Skysteel)); var odd = Piece("gear.from.the.future");
        var fixedUp = Inventory.Restore(Db, new() { Class = HeroClass.Warden, Level = 5 }, [w, w, odd], new Dictionary<string, Guid> { ["weapon"] = w.Uid, ["head"] = w.Uid, ["hat"] = Guid.NewGuid() }, []);
        Assert.Equal([1, 1, 2, 0], Cubes(fixedUp)); Assert.Single(fixedUp.Worn(Slots.Weapon)!.Cubes); Assert.Equal(30, fixedUp.Worn(Slots.Weapon)!.Level); Assert.Single(fixedUp.Equipped); Assert.Equal(odd.Uid, Assert.Single(fixedUp.Chest).Uid);
    }
}

public class LootTests
{
    static readonly ContentDb Db = ContentDb.Load();

    [Fact] public void TheFirstHourGivesEnoughToBuildWith()
    {
        // Quests and chests give as many cubes again; a weapon is meant to be full at about level 10. About 80 snappers and 5 bruisers lead to level 5 before quests are counted.
        int least = 999, driest = 0; double cubes = 0, gear = 0; const int Heroes = 400;
        for (int n = 0; n < Heroes; n++)
        {
            var r = new SimRandom((ulong)n + 7); float dry = 0; int mine = 0, gap = 0;
            for (int k = 0; k < 85; k++)
            {
                var got = LootSystem.Roll(Db, Db.Get<LootTableDef>(new(k % 17 == 16 ? "loot.snapper_elite" : "loot.snapper")), 3, (HeroClass)(n % 4), ref r, ref dry); gap++;
                foreach (var i in got) { var d = Db.Get<ItemDef>(i.Def); if (d.Kind == ItemKind.Cube) mine += i.Count; if (d.Made) { gear++; driest = Math.Max(driest, gap); gap = 0; Assert.True(d.Suits((HeroClass)(n % 4))); Assert.Equal(Math.Max(0, (int)i.Rarity - 1), i.Traits!.Count); } }
            }
            cubes += mine; least = Math.Min(least, mine);
        }
        Assert.InRange(cubes / Heroes, 11, 20); Assert.True(least >= 4, $"one hero found only {least} cubes"); Assert.InRange(gear / Heroes, 7, 13); Assert.InRange(driest, 1, 40);
    }

    [Fact] public void EveryoneNearbyGetsTheirOwnLootAndNobodyFarAwayDoes()
    {
        var w = new SimWorld(7); var a = w.AddHero(HeroClass.Warden, 5, w.OnGround(0, 0)); var b = w.AddHero(HeroClass.Fletcher, 5, w.OnGround(10, 0)); var far = w.AddHero(HeroClass.Warden, 5, w.OnGround(0, 90)); var seen = new List<LootGained>();
        for (int i = 0; i < 6; i++)
        {
            var e = w.AddEnemy("enemy.snapper_bruiser", 5, w.OnGround(4, 0)); new CombatResolver().Resolve(w.Context, new(a.Id, e.Id, w.Context.NewHit(), 0, 1e6f, DamageSource.Basic, default)); var hit = w.Context.Events.ToList();
            w.Context.Events.Clear(); w.Context.Events.AddRange(hit); new LootSystem().Step(w.Context); seen.AddRange(w.Events.OfType<LootGained>()); w.Step();
        }
        Assert.Contains(seen, l => l.Hero == a.Id); Assert.Contains(seen, l => l.Hero == b.Id); Assert.DoesNotContain(seen, l => l.Hero == far.Id); Assert.True(a.Items!.Bag.Count > 1 && b.Items!.Bag.Count > 1); Assert.Single(far.Items!.Bag);
    }

    [Fact] public void CommandsChangeTheWeaponAndOthersAreTold()
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 5, w.OnGround(0, 0)); w.Step(); Assert.Empty(w.Events.OfType<WeaponChanged>()); h.Items!.Add(new ContentId("cube.copper"), 1); var id = h.Items.Worn(Slots.Weapon)!.Uid; float before = h.HitPower(DamageSource.Basic);
        w.Context.Commands.Add((h, new PlaceCube(id, new(0, 20, 0, CubeMaterial.Copper)))); w.Step(); Assert.Single(Assert.Single(w.Events.OfType<WeaponChanged>()).Cubes); Assert.True(h.HitPower(DamageSource.Basic) > before);
        w.Context.Commands.Add((h, new PlaceCube(id, new(0, 21, 0, CubeMaterial.Copper)))); w.Step(); Assert.Single(w.Events.OfType<Refused>()); Assert.Empty(w.Events.OfType<WeaponChanged>()); w.Step(); Assert.Empty(w.Events);
    }
}
