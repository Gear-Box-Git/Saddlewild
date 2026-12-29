using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Quests; using Saddlewild.Sim.World;
using Xunit;

/// <summary>Everything the brief asks for is in the game, and none of it is a stand-in.</summary>
public class CountTests
{
    static readonly IContentDb Db = ContentDb.Load();
    static readonly Region[] Six = [Region.MarrowFord, Region.Fernreach, Region.Rustlands, Region.BelltideSea, Region.Whitehorn, Region.CopperholdKeep];
    static LocationDef[] Places => [.. Db.All<LocationDef>().Where(l => Six.Contains(l.Region))];

    [Fact] public void TheReachHoldsWhatTheBriefAsksFor()
    {
        Assert.Equal(70, Places.Length); Assert.Equal(8, Places.Count(l => l.Kind == LocationKind.Dungeon));
        var foes = Db.All<EnemyDef>(); Assert.Equal(7, foes.Count(e => e.Rank == EnemyRank.Boss));
        // The thirty kinds of the world document, by name. Four more are special to one dungeon or wreck.
        string[] kinds = ["snapper", "snapper_spitter", "snapper_bruiser", "fraught_hare", "fraught_boar", "reed_bandit", "thornling", "thornling_sower", "fraught_stag", "fraught_badger", "mushroom_drummer", "bramble_knight", "quarryfolk_hewer", "quarryfolk_slinger", "quarryfolk_foreman",
            "dust_skitter", "fraught_lizard", "finback", "wreck_crab", "drowned_deckhand", "fraught_seal", "tide_caller", "ice_shard", "fraught_wolf", "frost_archer", "snow_ogre", "keepguard_spear", "keepguard_crossbow", "keepguard_bell", "keepguard_captain"];
        Assert.Equal(30, kinds.Distinct().Count()); Assert.All(kinds, k => Assert.Contains(foes, e => e.Id.Value == "enemy." + k && e.Rank != EnemyRank.Boss));
        var quests = Db.All<QuestDef>(); Assert.Equal(Enumerable.Range(1, 20).Select(n => $"quest.main.{n:00}"), quests.Where(q => q.Main).Select(q => q.Id.Value).Order());
        // Six for each open region make the thirty. The keep has more of its own.
        foreach (string r in new[] { "marrow", "fernreach", "rustlands", "belltide", "whitehorn" }) Assert.Equal(6, quests.Count(q => !q.Main && q.Id.Value.StartsWith($"quest.{r}.")));
        var breeds = Db.All<BreedDef>(); Assert.Equal(16, breeds.Count); foreach (var kind in Enum.GetValues<MountKind>()) Assert.Equal(4, breeds.Count(b => b.Kind == kind));
    }

    [Fact] public void EveryKindOfEnemyIsMetSomewhereAndEveryRegionHasItsBoss()
    {
        var packs = Db.All<PackDef>(); var met = packs.SelectMany(p => p.Members).ToHashSet(); Assert.All(Db.All<EnemyDef>(), e => Assert.Contains(e.Id.Value, met));
        foreach (var r in Six) Assert.Contains(Db.All<EnemyDef>(), e => e.Region == r && e.Rank == EnemyRank.Boss);
        // No place is empty: each has somebody to meet, to fight or to rest beside.
        Assert.All(Places, l => Assert.True(packs.Any(p => p.Location == l.Id) || Db.All<SpotDef>().Any(s => s.Location == l.Id), $"nothing happens at {l.Id}"));
    }

    [Fact] public void NoPlaceIsAStandIn()
        => Assert.Empty(Structure.StandIns(new ReachGenerator().Layout(7)).Where(l => Six.Contains(l.Region)).Select(l => l.Id.Value));

    /// <summary>Roads run through the middle of a place. What stands there must leave them open to a rider.</summary>
    [Fact] public void NothingStandsOnARoadInTheValley()
    {
        var w = new SimWorld(7); var g = new ReachGenerator(); var land = g.Layout(7); var shut = new SortedSet<string>();
        string[] mine = ["clover_rest", "odiles_tower", "pinkstripe_den", "millers_rise", "reedbank_camp", "bandit_weir", "haywain_start", "hare_warren", "orchard_ruin", "ember_glade", "southwater_landing", "saltwind_point"];
        foreach (var (_, x, z) in land.RoadCubes())
        {
            var at = new Vector2(x * .5f + .25f, z * .5f + .25f); if (Places.FirstOrDefault(l => Vector2.Distance(l.Centre, at) < l.FlatRadius + 4) is not { } l || !mine.Contains(l.Id.Value[9..])) continue;
            float y = (g.SurfaceCube(7, x, z) + 1) * .5f; if (w.Terrain.Overlaps(new(at.X, y + .51f, at.Y), 1.4f, 2.4f)) shut.Add($"{l.Id.Value[9..]} at {(at - l.Centre) * 2}");
        }
        Assert.True(shut.Count == 0, string.Join("; ", shut));
    }

    /// <summary>Wick says he sees everything from the top. So can anyone who takes the stairs.</summary>
    [Theory] [InlineData(7u)] [InlineData(41u)] public void OdilesStairsGoAllTheWayUp(uint seed)
    {
        var w = new SimWorld(seed); var c = MarrowTests.Place("odiles_tower").Centre; var (foot, top) = (w.OnGround(c.X, c.Y), 0f);
        var seen = new HashSet<(int, int, int)>(); var todo = new Queue<(int X, int Y, int Z)>([((int)MathF.Floor(foot.X * 2), (int)MathF.Round(foot.Y * 2), (int)MathF.Floor(foot.Z * 2))]);
        bool Free(int x, int y, int z) => !w.Terrain.Overlaps(new(x * .5f + .25f, y * .5f + .01f, z * .5f + .25f), .4f, 1.7f);
        while (todo.TryDequeue(out var p))
        {
            top = MathF.Max(top, p.Y * .5f);
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int x = p.X + dx, z = p.Z + dz, y = p.Y + 1; if (Vector2.Distance(new(x * .5f, z * .5f), c) > 24 || !Free(x, y, z)) continue;
                while (y > p.Y - 4 && Free(x, y - 1, z)) y--; if (y > p.Y - 4 && seen.Add((x, y, z))) todo.Enqueue((x, y, z));
            }
        }
        Assert.InRange(top - foot.Y, 17.9f, 19.6f);
    }
}
