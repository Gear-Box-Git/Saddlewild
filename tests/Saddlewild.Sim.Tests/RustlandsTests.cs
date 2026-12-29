using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit;

/// <summary>The Rustlands: that everyone can get everywhere, and that its creatures and Old Quarry ask only what a player can answer.</summary>
public class RustlandsTests
{
    static readonly ReachPlan Plan = ReachPlan.Default;
    static LocationDef Place(string id) => Plan.Locations.First(l => l.Id.Value == "location." + id);

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)] [InlineData(3u)]
    public void EveryPackChestAndPersonCanBeWalkedToFromTheRoad(uint seed)
    {
        var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(Plan.Locations.Where(l => l.Region == Region.Rustlands), l =>
        {
            var w = new SimWorld(seed); var db = w.Context.Content;
            // From where the first road comes in, so that the way there counts too.
            var (a, b) = Plan.Roads.First(r => Plan.Locations[r.From] == l || Plan.Locations[r.To] == l); var other = Plan.Locations[a] == l ? Plan.Locations[b] : Plan.Locations[a];
            var from = l.Centre + Vector2.Normalize(other.Centre - l.Centre) * (l.FlatRadius - 2); var yard = l.Yard!; var flat = MarrowTests.Walk(w, w.OnGround(from.X, from.Y), l.Centre + yard.Offset / 2, yard.Offset.Length() / 2 + yard.Radius + 8);
            foreach (var p in db.All<PackDef>()) if (p.Location == l.Id && !MarrowTests.Reached(flat, p.Centre, 1.5f)) bad.Add($"seed {seed}: {p.Id}");
            foreach (var s in db.All<SpotDef>()) if (s.Location == l.Id && !MarrowTests.Reached(flat, s.Centre, 2)) bad.Add($"seed {seed}: {s.Id}");
            foreach (var t in w.Treasure.All) if (t.Place == l.Id && w.Treasure.PlaceOf(w.Context, t) is var at && !MarrowTests.Reached(flat, new(at.X, at.Z), 2)) bad.Add($"seed {seed}: {t.Id}");
        });
        Assert.True(bad.IsEmpty, string.Join("\n", bad.Order()));
    }
}
