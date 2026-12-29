using System.Numerics;
using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.World;
using Xunit;

public class ReachPlanTests
{
    static readonly ReachPlan Plan = ReachPlan.Default;
    [Fact] public void ThereAreSeventyPlacesAndEightDungeons()
    {
        int[] want = [14, 13, 12, 13, 12, 6];
        for (int r = 0; r < 6; r++) Assert.Equal(want[r], Plan.Locations.Count(l => l.Region == (Region)r));
        Assert.Equal(8, Plan.Locations.Count(l => l.Kind == LocationKind.Dungeon)); Assert.Single(Plan.Locations, l => l.Kind == LocationKind.Town);
    }
    [Fact] public void EveryPlaceHasANameAndSensibleLevels()
    {
        var db = ContentDb.Load(); foreach (var l in Plan.Locations) { Assert.NotEmpty(db.Get<TextDef>(new(l.NameKey)).Text); Assert.InRange(l.MinLevel, 1, l.MaxLevel); Assert.InRange(l.MaxLevel, l.MinLevel, 20); }
        Assert.Equal(70, Plan.Locations.Select(l => db.Get<TextDef>(new(l.NameKey)).Text).Distinct().Count());
    }
    [Fact] public void PlacesDoNotCrowdEachOther()
    { foreach (var a in Plan.Locations) foreach (var b in Plan.Locations) if (a != b) Assert.True(Vector2.Distance(a.Centre, b.Centre) > a.FlatRadius + b.FlatRadius + 35, $"{a.Id} and {b.Id}"); }
    [Fact] public void RoadsReachEveryPlaceThatIsNotAnIsle()
    {
        var seen = new HashSet<int>(); var open = new Stack<int>(); open.Push(Enumerable.Range(0, 70).First(i => Plan.Locations[i].Id.Value == "location.marrow_ford"));
        while (open.TryPop(out int i)) if (seen.Add(i)) foreach (var (a, b) in Plan.Roads) { if (a == i) open.Push(b); if (b == i) open.Push(a); }
        for (int i = 0; i < 70; i++) Assert.True(seen.Contains(i) != Plan.Locations[i].Isle, Plan.Locations[i].Id.Value);
    }
}

public class ReachTests
{
    const int P = ReachGenerator.Border;

    /// <summary>What must hold for any seed a player can type.</summary>
    static void Check(uint seed)
    {
        var g = new ReachGenerator(); var l = g.Layout(seed); var plan = l.Plan;
        // Roads can be walked in both directions, one cube up or down at a time, and never go under deep water.
        int last = -1, px = 0, pz = 0, ph = 0, wet = 0, all = 0;
        foreach (var (road, x, z) in l.RoadCubes())
        {
            if (road == last && x == px && z == pz) continue; int h = g.SurfaceCube(seed, x, z);
            if (road == last && x != px && z != pz) { int c = g.SurfaceCube(seed, x, pz), d = g.SurfaceCube(seed, px, z); Assert.True(Math.Abs(c - h) <= 1 && Math.Abs(c - ph) <= 1 || Math.Abs(d - h) <= 1 && Math.Abs(d - ph) <= 1, $"seed {seed}: corner step on a road at {x / 2} {z / 2}"); }
            else if (road == last) Assert.True(Math.Abs(h - ph) <= 1, $"seed {seed}: step of {h - ph} on a road at {x / 2} {z / 2}");
            Assert.True(h >= ReachGenerator.WaterCube - 2, $"seed {seed}: road under water at {x / 2} {z / 2}"); (last, px, pz, ph) = (road, x, z, h); all++; if (h < ReachGenerator.WaterCube) wet++;
        }
        Assert.True(wet < all * 0.06f, $"seed {seed}: {wet} of {all} road cubes are wet");
        for (int i = 0; i < plan.Locations.Count; i++)
        {
            var p = plan.Locations[i]; int x = (int)(p.Centre.X * 2), z = (int)(p.Centre.Y * 2), h = l.PlaceCube(i);
            if (p.Basin > 0) { Assert.True(h is ReachGenerator.WaterCube - 2 or ReachGenerator.WaterCube - 1, $"seed {seed}: nobody can stand in {p.Id}, at {h}"); continue; }
            Assert.True(h > ReachGenerator.WaterCube && h < 210, $"seed {seed}: {p.Id} stands at {h}");
            for (int k = 0; k < 8; k++) { int r = (int)(p.FlatRadius * 1.6f), a = g.SurfaceCube(seed, x + (k % 3 - 1) * r, z + (k / 3 - 1) * r); Assert.True(a > ReachGenerator.WaterCube - 1 || Math.Abs(a - h) <= 2, $"seed {seed}: {p.Id} is flooded"); }
            if (p.Region is Region.Rustlands or Region.Whitehorn or Region.Fernreach) Assert.True(g.RegionAt(seed, p.Centre.X, p.Centre.Y) == p.Region, $"seed {seed}: {p.Id} lies in {g.RegionAt(seed, p.Centre.X, p.Centre.Y)}");
        }
        // Open water all round, so the land has an end but no wall.
        for (int k = -3000; k <= 3000; k += 250) foreach (var (x, z) in new[] { (k, -3000), (k, 3000), (-3000, k), (3000, k) }) Assert.True(g.SurfaceCube(seed, x, z) < ReachGenerator.WaterCube - 4, $"seed {seed}: land at the edge {x} {z}");
        // The first field stays calm and open.
        for (int z = -80; z <= 80; z += 8) for (int x = -80; x <= 80; x += 8) { int h = g.SurfaceCube(seed, x, z); Assert.True(h is >= 26 and <= 38, $"seed {seed}: the clearing is at {h}"); }
        // The high tower can be seen from the edge of the town.
        var keep = plan.Locations.First(p => p.Id.Value == "location.copperhold_keep"); float eye = (g.SurfaceCube(seed, -180, 0) + 1) * 0.5f + 1.6f, top = 32 + 50;
        for (float t = 0.05f; t < 0.93f; t += 0.01f) Assert.True((g.SurfaceCube(seed, (int)(-180 + (keep.Centre.X * 2 + 180) * t), (int)(keep.Centre.Y * 2 * t)) + 1) * 0.5f < eye + (top - eye) * t, $"seed {seed}: the keep is hidden");
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void AThousandSeedsAllMakeASoundWorld(int part)
    {
        var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(part * 250, part * 250 + 250, s => { uint seed = s < 500 ? (uint)s : Noise(s); try { Check(seed); } catch (Exception e) { bad.Add(e.Message.Split('\n')[0]); } });
        Assert.True(bad.IsEmpty, $"{bad.Count} seeds failed: {string.Join("; ", bad.Take(8))} ... {string.Join(", ", bad.GroupBy(b => System.Text.RegularExpressions.Regex.Replace(b, "[-0-9]+", "#")).OrderByDescending(k => k.Count()).Take(12).Select(k => k.Count() + "x " + k.Key))}");
        static uint Noise(int s) => (uint)new SimRandom((ulong)s).NextULong();
    }

    /// <summary>Slopes, trees and water fall differently on every seed. Whoever wakes, stands or waits somewhere must still have room there.</summary>
    [Fact] public void CampfiresPeopleAndPacksHaveRoomOnEverySeed()
    {
        var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(Enumerable.Range(0, 24).Select(s => s == 0 ? 7u : (uint)(s * 7 + (s % 3 == 0 ? 61 : 12))).Concat([82u, 130u, 33u]), seed =>
        {
            var w = new SimWorld(seed); var db = w.Context.Content; var land = w.Terrain;
            void Stand(Vector3 at, string who) { if (land.Overlaps(at, .3f, 1.7f)) bad.Add($"seed {seed}: {who} is inside something"); if (!land.Overlaps(at - new Vector3(0, .6f, 0), .35f, 1.7f)) bad.Add($"seed {seed}: {who} hangs in the air"); if (at.Y < land.WaterLevel - .6f) bad.Add($"seed {seed}: {who} is under water"); }
            foreach (var s in db.All<SpotDef>()) if (s.Kind == SpotKind.Campfire) Stand(land.StandingAt(s.Centre.X + 2.2f, s.Centre.Y + 1.4f), s.Id.Value);
            foreach (var n in db.All<Saddlewild.Sim.Quests.NpcDef>()) Stand(Saddlewild.Sim.Quests.TalkSystem.PlaceOf(w.Context, n), n.Id.Value);
            foreach (var p in db.All<PackDef>())
            {
                w.Context.Actors.Clear(); w.Place(p.Members, p.Level, w.OnGround(p.Centre.X, p.Centre.Y), 1);
                foreach (var a in w.Context.Actors) if (a is Saddlewild.Sim.Actors.Enemy e)
                {
                    if (land.Overlaps(e.Feet + new Vector3(0, .02f, 0), e.HalfWidth - .02f, e.Height)) bad.Add($"seed {seed}: {e.Def} of {p.Id} is inside something");
                    if (e.Kind.Swims != e.Feet.Y < land.WaterLevel - 1.4f) bad.Add($"seed {seed}: {e.Def} of {p.Id} is {(e.Kind.Swims ? "ashore" : "under water")}");
                }
            }
        });
        Assert.True(bad.IsEmpty, string.Join("\n", bad.Order().Take(20)));
    }

    static readonly (int X, int Z)[] Spots = [(-10, 0), (0, 0), (46, 3), (43, -55), (-55, -58), (-54, 44), (27, 60), (40, -53), (93, 0), (-20, 8), (4, -7)];
    [Fact] public void NeighbouringChunksAgreeOnTheirSharedBorder()
    {
        var g = new ReachGenerator(); var a = new byte[P * P * P]; var b = new byte[P * P * P];
        foreach (var (cx, cz) in Spots) for (int cy = 0; cy < 7; cy++)
        {
            g.FillChunk(7, new(cx, cy, cz), a); g.FillChunk(7, new(cx + 1, cy, cz), b);
            for (int y = 0; y < P; y++) for (int z = 0; z < P; z++) { Assert.Equal(a[P - 1 + z * P + y * P * P], b[1 + z * P + y * P * P]); Assert.Equal(a[P - 2 + z * P + y * P * P], b[z * P + y * P * P]); }
            g.FillChunk(7, new(cx, cy, cz + 1), b); for (int y = 0; y < P; y++) for (int x = 0; x < P; x++) Assert.Equal(a[x + (P - 1) * P + y * P * P], b[x + P + y * P * P]);
            g.FillChunk(7, new(cx, cy + 1, cz), b); for (int i = 0; i < P * P; i++) Assert.Equal(a[i + (P - 1) * P * P], b[i + P * P]);
        }
    }
    [Fact] public void DrawnTilesMatchTheLandPlayersStandOn()
    {
        var g = new ReachGenerator(); var a = new byte[P * P * P]; var b = new byte[P * P * P];
        foreach (var (cx, cz) in Spots)
        {
            int layers = g.TileLayers(7, cx, cz, 0);
            for (int cy = 0; cy < 8; cy++)
            {
                g.FillChunk(7, new(cx, cy, cz), a); bool seen = g.FillTile(7, new(cx, cy, cz), 0, b);
                if (cy >= layers) Assert.True(a.AsSpan().IndexOfAnyExcept((byte)0) < 0, "a tile above the last layer holds something");
                if (seen) for (int y = 1; y < P - 1; y++) for (int z = 1; z < P - 1; z++) for (int x = 1; x < P - 1; x++) Assert.Equal(a[x + z * P + y * P * P], b[x + z * P + y * P * P]);
            }
        }
    }
    [Fact] public void CoarseLandKeepsItsHeight()
    {
        var g = new ReachGenerator(); var c = new byte[P * P * P];
        for (int detail = 1; detail <= ReachGenerator.CoarsestDetail; detail++)
        {
            int size = 1 << detail; Assert.True(g.FillTile(7, new(-4 >> detail, 0, -4 >> detail), detail, c));
            for (int z = 1; z < 33; z += 3) for (int x = 1; x < 33; x += 3)
            {
                int wx = ((-4 >> detail) * 32 + x - 1) * size + size / 2, wz = ((-4 >> detail) * 32 + z - 1) * size + size / 2, h = g.SurfaceCube(7, wx, wz), top = 33;
                while (top > 0 && c[x + z * P + top * P * P] is 0 or >= 9) top--;
                Assert.True(top * size - (h + 1) <= size && h + 1 - top * size <= size, $"detail {detail}: {top * size} against {h + 1}");
            }
        }
    }
    [Fact] public void FillingALandAlreadyKnownAllocatesNothing()
    {
        var g = new ReachGenerator(); var c = new byte[P * P * P]; void All() { for (int i = -6; i < 6; i++) for (int y = 0; y < 3; y++) g.FillChunk(7, new(i * 7, y, i), c); }
        All(); long before = GC.GetAllocatedBytesForCurrentThread(); All(); Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 2000);
    }
    [Fact] public void TheKnownSeedStaysTheSame()
    {
        // Every machine must build the same land. If a change to the generator is meant, update the number.
        var g = new ReachGenerator(); var c = new byte[P * P * P]; ulong h = 14695981039346656037;
        foreach (var (cx, cz) in Spots) for (int cy = 0; cy < 6; cy++) { g.FillChunk(7, new(cx, cy, cz), c); foreach (byte b in c) h = (h ^ b) * 1099511628211; }
        Assert.Equal(Known, h);
    }
    const ulong Known = 7785929330045718451;
}
