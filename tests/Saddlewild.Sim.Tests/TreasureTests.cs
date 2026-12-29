using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Quests; using Saddlewild.Sim.World;
using Xunit;

public class TreasureTests(Xunit.Abstractions.ITestOutputHelper say)
{
    static void Press(SimWorld w, Hero h) { h.Input = new(w.Context.Tick, Buttons.Interact, default, 0, 0); w.Step(); h.Input = default; w.Step(); }
    static Hero At(SimWorld w, TreasureDef t, float aside = 1.2f) { var at = w.Treasure.PlaceOf(w.Context, t); return w.AddHero(HeroClass.Warden, 9, at + new Vector3(aside, .1f, 0)); }

    [Fact] public void EachHeroOpensAChestOnceForTheirOwnLoot()
    {
        var w = new SimWorld(7); var t = w.Treasure.All[0]; var a = At(w, t); var b = At(w, t, -1.2f); int before = a.Items!.Bag.Count, others = b.Items!.Bag.Count; w.Step();
        Assert.Equal(t, w.Treasure.Near(w.Context, a)); var got = new List<ItemInstance>(a.Items.Bag); a.Input = new(1, Buttons.Interact, default, 0, 0); w.Step();
        Assert.Single(w.Events.OfType<TreasureOpened>(), o => o.Hero == a.Id && o.Treasure == t.Id); var place = w.Context.Content.Get<LocationDef>(t.Place);
        var gear = Assert.Single(a.Items.Bag, i => got.All(g => g.Uid != i.Uid) && w.Context.Content.Get<ItemDef>(i.Def).Wearable); Assert.InRange(gear.Level, place.MinLevel, place.MaxLevel); Assert.True(gear.Rarity >= Rarity.Fine);
        Assert.True(a.Items.Bag.Count > before); Assert.Equal(others, b.Items.Bag.Count);
        a.Input = default; w.Step(); int version = a.Items.Version; Press(w, a); Assert.Equal(version, a.Items.Version); Assert.Null(w.Treasure.Near(w.Context, a));
        Assert.Equal(t, w.Treasure.Near(w.Context, b)); Press(w, b); Assert.True(b.Facts.Has(t.Fact)); Assert.True(b.Items.Bag.Count > others);
    }

    [Fact] public void ChestsStandInTheOpenOnEverySeed()
    {
        var bad = new List<string>();
        for (uint seed = 1; seed <= 12; seed++)
        {
            var w = new SimWorld(seed);
            foreach (var t in w.Treasure.All)
            {
                var at = w.Treasure.PlaceOf(w.Context, t); if (w.Terrain.Overlaps(at + new Vector3(0, .05f, 0), .5f, .9f)) bad.Add($"{seed} {t.Id} is inside something");
                int sides = 0; foreach (var d in new[] { new Vector2(1.5f, 0), new(-1.5f, 0), new(0, 1.5f), new(0, -1.5f) }) if (!w.Terrain.Overlaps(new(at.X + d.X, at.Y + .3f, at.Z + d.Y), .35f, 1.8f)) sides++;
                if (sides < 3) bad.Add($"{seed} {t.Id} is hemmed in"); if (at.Y - w.Terrain.GroundAt(at.X, at.Z) is > 0 and var y && seed == 1) say.WriteLine($"{t.Id} stands {y} m up");
            }
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    [Fact] public void AGuardedChestWaitsForItsGuardian()
    {
        var w = new SimWorld(7); var t = w.Treasure.All.Single(x => x.Needs is not null); var h = At(w, t); w.Step(); int version = h.Items!.Version;
        h.Input = new(1, Buttons.Interact, default, 0, 0); w.Step(); Assert.Single(w.Events.OfType<Refused>()); Assert.False(h.Facts.Has(t.Fact)); Assert.Equal(version, h.Items.Version);
        h.Input = default; w.Step(); h.Facts.Add(t.Needs!, 1); Press(w, h); Assert.True(h.Facts.Has(t.Fact)); Assert.True(h.Items.Version > version);
    }

    [Fact] public void EveryChestIsWellMade()
    {
        var w = new SimWorld(7); var c = w.Context.Content; var all = w.Treasure.All; Assert.NotEmpty(all);
        Assert.Equal(c.All<SpotDef>().Where(s => s.Kind == SpotKind.Chest).Select(s => s.Id.Value).Order(), all.Where(t => t.Spot is not null).Select(t => t.Spot!.Value.Value).Order());
        Assert.All(all, t => Assert.True(t.Needs is null || t.Needs.StartsWith("killed.") && c.All<EnemyDef>().Any(e => "killed." + e.Id.Value == t.Needs)));
        Assert.All(all, t => { c.Get<LootTableDef>(t.Loot); var l = c.Get<LocationDef>(t.Place); Assert.True(t.Spot is not null || t.Offset.Length() <= l.FlatRadius); Assert.All(c.All<NpcDef>(), n => Assert.True(Vector2.Distance(l.Centre + t.Offset, c.Get<LocationDef>(n.Place).Centre + n.Offset) > TalkSystem.Reach + TreasureSystem.Reach)); });
    }
}
