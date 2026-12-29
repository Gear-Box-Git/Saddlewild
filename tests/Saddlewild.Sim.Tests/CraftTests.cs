using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Progression; using Saddlewild.Sim.Save; using Saddlewild.Sim.World;
using Xunit;

public class CraftTests
{
    static readonly ContentDb Db = ContentDb.Load();
    static readonly ContentId Stew = new("meal.bell_cap_stew"), StewRecipe = new("recipe.meal.bell_cap_stew"), Cap = new("food.bell_cap"), Barley = new("food.wild_barley");
    static (SimWorld, Hero) Cook(int level = 5) { var w = new SimWorld(7); return (w, w.AddHero(HeroClass.Warden, level, w.OnGround(0, 4))); }
    static void Stock(Hero h, RecipeDef r, int times = 1) { foreach (var n in r.Needs) h.Items!.Add(n.Item, n.Count * times); }
    static void AtSmith(SimWorld w, Hero h) { var c = Db.All<SpotDef>().First(s => s.Kind == SpotKind.Smith).Centre; h.Place(w.OnGround(c.X - 5, c.Y), 0); }

    [Fact] public void EveryRecipeIsWhole()
    {
        foreach (var r in Db.All<RecipeDef>())
        {
            Assert.True(r.Count > 0 && r.Needs.Count > 0, r.Id.Value); var d = Db.Get<ItemDef>(r.Makes); Assert.True(r.MinLevel >= d.MinLevel, r.Id.Value); Assert.Equal(r.Needs.Count, r.Needs.Select(n => n.Item).Distinct().Count());
            foreach (var n in r.Needs) { Assert.True(n.Count > 0); Assert.False(Db.Get<ItemDef>(n.Item).Made); }
            // Nothing can be made and broken down again for more than it took.
            if (d.Made) Assert.True(r.Needs.Where(n => n.Item == ItemIds.Scrap).Sum(n => n.Count) > Inventory.ScrapFrom(new(default, d.Id, 1, r.Rarity, 1, [])), r.Id.Value);
        }
        foreach (var d in Db.All<ItemDef>()) { Assert.Equal(d.Kind == ItemKind.Meal, d.Meal is not null); if (d.Meal is not null || Db.All<PatchDef>().Any(p => Db.Get<ForageDef>(p.Forage).Food == d.Id)) Assert.NotEqual(d.NameKey + ".about", Db.Text(d.NameKey + ".about")); }
        foreach (var f in Db.All<ForageDef>()) foreach (string key in new[] { f.Id.Value, f.Id.Value + ".pick" }) Assert.NotEqual(key, Db.Text(key));
        foreach (var c in Enum.GetValues<HeroClass>()) foreach (var slot in Slots.All) Assert.Contains(Db.All<RecipeDef>(), r => Db.Get<ItemDef>(r.Makes) is { } d && d.Slot == slot && d.Suits(c));
        foreach (string slot in TackSlots.All) Assert.Contains(Db.All<RecipeDef>(), r => Db.Get<ItemDef>(r.Makes).Tack == slot);
    }

    [Fact] public void EveryRecipeCanBeMadeAndTakesWhatItSays()
    {
        foreach (var r in Db.All<RecipeDef>())
        {
            var d = Db.Get<ItemDef>(r.Makes); var w = new SimWorld(7); var h = w.AddHero(d.Classes?[0] ?? HeroClass.Warden, Math.Max(10, r.MinLevel), w.OnGround(0, 4)); if (r.At == Station.Smith) AtSmith(w, h); h.Potions = 0;
            Assert.StartsWith("needs ", h.Items!.WhyNot(new Make(r.Id))); Stock(h, r); int had = h.Items.Count(r.Makes); w.Context.Commands.Add((h, new Make(r.Id))); w.Step();
            Assert.DoesNotContain(w.Events, e => e is Refused); foreach (var n in r.Needs) Assert.Equal(0, h.Items.Count(n.Item));
            if (d.Kind == ItemKind.Potion) Assert.Equal(r.Count, h.Potions); else Assert.Equal(had + r.Count, h.Items.Count(r.Makes));
            if (d.Made) { var made = h.Items.Bag.Last(i => i.Def == r.Makes); Assert.Equal((h.Level, r.Rarity), (made.Level, made.Rarity)); if (d.Wearable) Assert.Null(h.Items.WhyNot(new Equip(made.Uid))); }
        }
    }

    [Fact] public void EachThingIsMadeInItsPlace()
    {
        var (w, h) = Cook(); var stew = Db.Get<RecipeDef>(StewRecipe); var cap = Db.Get<RecipeDef>(new("recipe.gear.head.cap")); Stock(h, stew); Stock(h, cap);
        Assert.Null(h.Items!.WhyNot(new Make(stew.Id))); Assert.Equal("you need a smith", h.Items.WhyNot(new Make(cap.Id)));
        AtSmith(w, h); Assert.Equal("you need a campfire", h.Items.WhyNot(new Make(stew.Id))); Assert.Null(h.Items.WhyNot(new Make(cap.Id)));
        Assert.Equal("from level 8", h.Items.WhyNot(new Make(new("recipe.gear.head.helm")))); Assert.Equal("made for another class", h.Items.WhyNot(new Make(new("recipe.weapon.bow.second")))); Assert.Equal("not possible", h.Items.WhyNot(new Make(new("recipe.nothing"))));
        h.Place(w.OnGround(0, 4), 0); h.Potions = LootSystem.MostPotions; Stock(h, Db.Get<RecipeDef>(new("recipe.potion.red"))); int version = h.Items.Version; Assert.NotNull(h.Items.Do(new Make(new("recipe.potion.red")))); Assert.Equal(version, h.Items.Version);
    }

    [Fact] public void AMealHelpsForItsTimeAndNoLonger()
    {
        var (w, h) = Cook(10); h.Items!.Add(Stew, 2); int most = h.MaxHealth; float hit = h.HitPower(DamageSource.Basic);
        h.SinceHurt = 1; Assert.Equal("not in the middle of a fight", h.Items.WhyNot(new Eat(Stew))); h.SinceHurt = 99;
        w.Context.Commands.Add((h, new Eat(Stew))); w.Step(); Assert.Equal(1, h.Items.Count(Stew)); Assert.Equal(most * 1.08f, h.MaxHealth, 1.0); Assert.Equal(hit, h.HitPower(DamageSource.Basic)); Assert.InRange(h.MealLeft, 719, 720);
        Assert.Equal("that is not a meal", h.Items.WhyNot(new Eat(Cap)));
        // Another meal takes its place; they never add up.
        h.Items.Add(new ContentId("meal.redleaf_broth"), 1); w.Context.Commands.Add((h, new Eat(new("meal.redleaf_broth")))); w.Step(); Assert.Equal(most, h.MaxHealth); Assert.Equal(8, h.Armour);
        h.MealLeft = .05f; for (int i = 0; i < 6; i++) { w.Step(); if (w.Events.OfType<MealEnded>().Any()) break; }
        Assert.Contains(w.Events, e => e is MealEnded); Assert.Null(h.Meal); Assert.Equal(0, h.Armour);
    }

    [Fact] public void AMealIsStillThereAfterLoading()
    {
        var home = Guid.NewGuid(); var (w, h) = Cook(10); h.Items!.Add(Stew, 1); h.Items.Do(new Eat(Stew)); HeroStats.Refresh(h); h.MealLeft = 300; var save = HeroSave.Capture(h, CharacterSave.Fresh("Ada", HeroClass.Warden), home, 0);
        var (w2, h2) = Cook(); HeroSave.Apply(h2, SaveFormats.Tidy(save), w2, home); Assert.Equal((Stew, 300f, h.MaxHealth, h.MaxHealth), (h2.Meal!.Id, h2.MealLeft, h2.MaxHealth, h2.Health));
        var (w3, h3) = Cook(); HeroSave.Apply(h3, SaveFormats.Tidy(save with { Meal = "meal.from_later", MealLeft = float.NaN }), w3, home); Assert.Null(h3.Meal); Assert.Equal(0, h3.MealLeft);
    }

    [Fact] public void EveryPatchGrowsInTheOpenAndGivesItsFood()
    {
        for (uint seed = 1; seed <= 4; seed++)
        {
            var w = new SimWorld(seed); w.AddPatchesFromData(); var all = w.Context.Actors.OfType<Forage>().ToList(); Assert.Equal(Db.All<PatchDef>().Sum(p => p.Count), all.Count);
            foreach (var f in all) { Assert.True(f.Feet.Y > w.Terrain.WaterLevel); Assert.False(w.Terrain.Overlaps(f.Feet + new Vector3(0, .05f, 0), .4f, .9f), $"{f.Def} at {f.Feet}"); Assert.All(all, o => Assert.True(o == f || Vector3.Distance(o.Feet, f.Feet) > 1.5f)); }
        }
        // Whatever is needed to cook grows somewhere.
        var grown = Db.All<PatchDef>().Select(p => Db.Get<ForageDef>(p.Forage).Food).Append(new("food.ember_pepper")).ToHashSet(); foreach (var r in Db.All<RecipeDef>().Where(r => r.At == Station.Campfire)) Assert.All(r.Needs, n => Assert.Contains(n.Item, grown));
    }

    [Theory] [InlineData(0, 2, 2)] [InlineData(5, 3, 3)] [InlineData(2, 2, 3)]
    public void ForagersFindMore(int rank, int least, int most)
    {
        var (w, h) = Cook(10); for (int i = 0; i < rank; i++) Assert.Null(h.Skills!.Raise(new("adventure.foraging"), 10)); var got = new List<int>();
        for (int i = 0; i < 30; i++)
        {
            int had = h.Items!.Count(Cap); w.AddForage("forage.bell_cap", h.Feet.X + 1, h.Feet.Z); h.Input = new(w.Context.Tick, Buttons.Interact, default, 0, 0); w.Step(); h.Input = default; w.Step(); got.Add(h.Items.Count(Cap) - had);
        }
        Assert.Equal((least, most), (got.Min(), got.Max()));
    }
}
