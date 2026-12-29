using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Quests; using Saddlewild.Sim.World;
using Xunit; using Xunit.Abstractions;

/// <summary>The snow cliffs: can people get everywhere they are meant to, on foot?</summary>
public class WhitehornTests
{
    static readonly ReachPlan Plan = ReachPlan.Default;
    public static TheoryData<uint, string> Places() { var all = new TheoryData<uint, string>(); foreach (uint seed in new[] { 7u, 41u, 20261229u }) foreach (var l in Plan.Locations) if (l.Region == Region.Whitehorn) all.Add(seed, l.Id.Value); return all; }

    /// <summary>From each road that reaches the place, every pack, person, chest and fire in it, and every other road.</summary>
    [Theory, MemberData(nameof(Places))] public void EverythingInAPlaceCanBeWalkedToFromItsRoads(uint seed, string id)
    {
        var w = new SimWorld(seed); var db = w.Context.Content; var here = Plan.Locations.First(l => l.Id.Value == id); int at = Plan.Locations.ToList().IndexOf(here); var bad = new List<string>();
        var roads = Plan.Roads.Where(r => r.From == at || r.To == at).Select(r => Plan.Locations[r.From == at ? r.To : r.From]).Select(o => here.Centre + Vector2.Normalize(o.Centre - here.Centre) * (here.FlatRadius + 4)).ToList();
        var middle = here.Yard is { } y ? here.Centre + y.Offset / 2 : here.Centre; float within = here.Yard is { } g ? g.Offset.Length() / 2 + g.Radius + 8 : here.FlatRadius + 26;
        var flat = MarrowTests.Walk(w, w.OnGround(roads[0].X, roads[0].Y), middle, within);
        void Can(Vector2 to, float gap, string what) { if (!MarrowTests.Reached(flat, to, gap)) bad.Add(what); }
        foreach (var r in roads) Can(r, 4, $"the road at {r}");
        foreach (var p in db.All<PackDef>()) if (p.Location == here.Id) Can(p.Centre, 1, p.Id.Value);
        foreach (var s in db.All<SpotDef>()) if (s.Location == here.Id) Can(s.Centre, 2, s.Id.Value);
        foreach (var n in db.All<NpcDef>()) if (n.Place == here.Id) Can(n.At(db), 1, n.Id.Value);
        foreach (var t in w.Treasure.All) if (t.Place == here.Id) Can(here.Centre + t.Offset, 2, t.Id.Value);
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }
}
