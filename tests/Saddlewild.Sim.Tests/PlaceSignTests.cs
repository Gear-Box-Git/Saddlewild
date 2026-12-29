using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.World;
using Xunit;

namespace Saddlewild.Sim.Tests;

public class PlaceSignTests
{
    static readonly ContentDb Db = ContentDb.Load(); static LocationDef Place(string id) => Db.Get<LocationDef>(new("location." + id));

    [Fact]
    public void The_keep_can_be_read_from_the_town_and_a_cave_nearby_cannot()
    {
        var town = Place("marrow_ford"); var keep = Place("copperhold_keep"); float far = Vector2.Distance(town.Centre, keep.Centre);
        Assert.True(PlaceSigns.Weight(keep, false, far) > 0); Assert.Equal("Level 18 to 20 dungeon", PlaceSigns.Line(Db, keep, false)); Assert.Equal("Land on the roof, skip the gate", PlaceSigns.Line(Db, keep, true));
        Assert.Equal(0, PlaceSigns.Weight(Place("old_mill"), true, 400)); Assert.Equal(0, PlaceSigns.Weight(town, true, 10));
    }

    [Fact]
    public void Only_towns_and_dungeons_are_named_before_they_are_found()
    {
        foreach (var p in Db.All<LocationDef>()) { Assert.Equal(p.Kind is LocationKind.Town or LocationKind.Dungeon, PlaceSigns.Named(p, false)); Assert.True(PlaceSigns.Named(p, true)); Assert.NotEmpty(PlaceSigns.Line(Db, p, false)); }
    }

    [Fact]
    public void The_best_few_come_first()
    {
        var all = Db.All<LocationDef>(); var some = new List<LocationDef>(); var at = new Vector2(0, 0); PlaceSigns.Choose(all, _ => true, at, 4, some);
        float W(LocationDef p) => PlaceSigns.Weight(p, true, Vector2.Distance(p.Centre, at)); Assert.Equal(all.Select(W).Where(w => w > 0).OrderDescending().Take(4), some.Select(W)); Assert.Contains(Place("marrow_ford"), some);
    }
}
