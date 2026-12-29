using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit;

/// <summary>Fernreach: can people get everywhere they are meant to?</summary>
public class FernreachTests
{
    static readonly ContentDb Db = ContentDb.Load();

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void EverythingInAPlaceCanBeWalkedToFromItsRoads(uint seed)
    {
        var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(Db.All<LocationDef>().Where(l => l.Region == Region.Fernreach), l =>
        {
            var w = new SimWorld(seed); bool works = l.Kind == LocationKind.Dungeon; var fire = Db.All<SpotDef>().FirstOrDefault(s => s.Location == l.Id && s.Kind == SpotKind.Campfire)?.Centre + new Vector2(2.2f, 1.4f) ?? l.Centre;
            var flat = MarrowTests.Walk(w, w.OnGround(fire.X, fire.Y), l.Centre + (works ? l.Yard!.Offset * .7f : default), works ? 108 : 78);
            foreach (var s in Db.All<SpotDef>().Where(s => s.Location == l.Id)) if (!MarrowTests.Reached(flat, s.Centre, 1.5f)) bad.Add(s.Id.Value);
            foreach (var p in Db.All<PackDef>().Where(p => p.Location == l.Id && Vector2.Distance(p.Centre, l.Centre + (works ? l.Yard!.Offset * .7f : default)) < (works ? 100 : 70))) if (!MarrowTests.Reached(flat, p.Centre, 1.5f)) bad.Add(p.Id.Value);
            for (int k = 0; k < ReachPlan.Default.Roads.Count; k++)
            {
                var (a, b) = ReachPlan.Default.Roads[k]; var (from, to) = (ReachPlan.Default.Locations[a], ReachPlan.Default.Locations[b]); if (from.Id != l.Id && to.Id != l.Id) continue; var other = from.Id == l.Id ? to : from;
                if (!MarrowTests.Reached(flat, l.Centre + Vector2.Normalize(other.Centre - l.Centre) * (l.FlatRadius + 4), 6)) bad.Add($"the way from {l.Id} to {other.Id}");
            }
        });
        Assert.True(bad.IsEmpty, string.Join(", ", bad.Order()));
    }

    /// <summary>He is meant to run into the posts of the old fence.</summary>
    [Fact] public void TheBullyCanBeToppledOnEveryPost()
    {
        var court = Db.Get<LocationDef>(new("location.bramble_court")).Centre;
        foreach (var (x, z) in Structure.CourtPosts)
        {
            var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 12, w.OnGround(court.X, court.Y)); var post = court + new Vector2(x, z) / 2; var inward = -Vector2.Normalize(new(x, z)); var start = post + inward * 10;
            var b = w.AddEnemy("enemy.bramble_bully", 12, w.OnGround(start.X, start.Y), 1); var behind = post - inward * 5; h.Place(w.OnGround(behind.X, behind.Y), 0);
            b.Mood = EnemyMood.Fight; b.Target = h; b.Attack = b.LastAttack = b.Kind.Attacks.First(a => a.Name == "trample"); b.AttackTime = 0; b.Yaw = Angles.Of(h.Feet - b.Feet); b.AttackDirection = b.Forward; float down = 0;
            for (int t = 0; t < 180 && down == 0; t++) { h.Health = h.MaxHealth; w.Step(); foreach (var e in w.Events) if (e is Toppled p) down = p.Seconds; } Assert.True(down > 3, $"he ran past or through the post at {x} {z}");
        }
    }

    [Fact] public void TheHeadGardenerHasThreePhases()
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 11, w.OnGround(0, 0)); var g = w.AddEnemy("enemy.head_gardener", 11, w.OnGround(0, -5), 1); var phases = new List<int>(); int most = 0;
        for (int t = 0; t < 2400; t++) { h.Health = h.MaxHealth; if (t == 200) g.Health = g.MaxHealth / 2; if (t == 1200) g.Health = g.MaxHealth / 5; w.Step(); foreach (var e in w.Events) if (e is PhaseBegan p) phases.Add(p.Phase); most = Math.Max(most, w.Context.Actors.Count(a => a is Enemy { Alive: true })); }
        Assert.Equal([2, 3], phases); Assert.True(most > 1, "nothing sprouted");
    }
}
