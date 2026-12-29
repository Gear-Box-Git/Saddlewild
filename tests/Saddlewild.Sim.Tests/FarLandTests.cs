using System.Numerics;
using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit;

public class FarLandTests
{
    const int P = ReachGenerator.Border;

    static void Walk(ReachGenerator g, uint seed, IEnumerable<(int Road, int X, int Z)> cubes, int lowest)
    {
        int last = -1, px = 0, pz = 0, ph = 0;
        foreach (var (road, x, z) in cubes)
        {
            if (road == last && x == px && z == pz) continue; int h = g.SurfaceCube(seed, x, z);
            if (road == last && x != px && z != pz) { int c = g.SurfaceCube(seed, x, pz), d = g.SurfaceCube(seed, px, z); Assert.True(Math.Abs(c - h) <= 1 && Math.Abs(c - ph) <= 1 || Math.Abs(d - h) <= 1 && Math.Abs(d - ph) <= 1, $"seed {seed}: corner step at {x / 2} {z / 2}"); }
            else if (road == last) Assert.True(Math.Abs(h - ph) <= 1, $"seed {seed}: step of {h - ph} at {x / 2} {z / 2}");
            Assert.True(h >= lowest, $"seed {seed}: under water at {x / 2} {z / 2}"); (last, px, pz, ph) = (road, x, z, h);
        }
    }

    [Fact] public void EveryTrailCanBeWalkedAndEveryPlaceIsDry()
    {
        var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 40, s =>
        {
            uint seed = (uint)(s * 977); var g = new ReachGenerator(); var far = g.Layout(seed).Far!;
            try
            {
                Walk(g, seed, g.Layout(seed).RoadCubes().Where(c => c.X > 2700), ReachGenerator.WaterCube + 2);
                foreach (var (i, j) in new[] { (0, 0), (0, 1), (1, 0), (0, -1), (s % 9 + 1, s % 13 - 6), (60 + s % 14, 70 - s * 3) })
                {
                    Walk(g, seed, far.TrailCubes(i, j), ReachGenerator.WaterCube - 2); var site = far.SiteOf(i, j); int x = (int)(site.Centre.X * 2), z = (int)(site.Centre.Y * 2), h = g.SurfaceCube(seed, x, z); Assert.True(h > ReachGenerator.WaterCube, $"seed {seed}: {i} {j} is wet");
                    for (int k = 0; k < 8; k++) { double a = k * Math.PI / 4; Assert.True(Math.Abs(g.SurfaceCube(seed, x + (int)(Math.Cos(a) * 40), z + (int)(Math.Sin(a) * 40)) - h) <= 1, $"seed {seed}: {i} {j} is not level"); }
                }
            }
            catch (Exception e) { bad.Add(e.Message.Split('\n')[0]); }
        });
        Assert.True(bad.IsEmpty, $"{bad.Count}: {string.Join("; ", bad.Take(8))}");
    }

    [Fact] public void NeighbouringChunksAgreeFarOutToo()
    {
        var a = new byte[P * P * P]; var b = new byte[P * P * P];
        foreach (var (cx, cz) in new[] { (96, 3), (104, 3), (105, 4), (106, 8), (130, 16), (1500, -900), (131, 0) }) for (int cy = 0; cy < 5; cy++)
        {   // a different machine, which came from the other side
            var one = new ReachGenerator(); var two = new ReachGenerator(); two.FillChunk(7, new(cx + 40, 0, cz + 30), b); one.FillChunk(7, new(cx, cy, cz), a); two.FillChunk(7, new(cx + 1, cy, cz), b);
            for (int y = 0; y < P; y++) for (int z = 0; z < P; z++) { Assert.Equal(a[P - 1 + z * P + y * P * P], b[1 + z * P + y * P * P]); Assert.Equal(a[P - 2 + z * P + y * P * P], b[z * P + y * P * P]); }
            two.FillChunk(7, new(cx, cy, cz), b); Assert.True(a.AsSpan().SequenceEqual(b));
        }
    }

    [Fact] public void TheLandGoesOnAsFarAsPlacesCanBeSentAndThenEnds()
    {
        var g = new ReachGenerator(); int dry = 0; for (int x = 4000; x < 60000; x += 500) if (g.SurfaceCube(7, x, 9000) >= ReachGenerator.WaterCube) dry++; Assert.InRange(dry, 80, 112);
        Assert.True(g.SurfaceCube(7, 61200, 400) < 16 && g.SurfaceCube(7, 9000, 61200) < 16 && g.SurfaceCube(7, 9000, -61200) < 16); Assert.True(FarLand.End / 2 < 32767);
        Assert.Equal(Region.FarReach, g.RegionAt(7, 1670, 60)); Assert.NotEqual(Region.FarReach, g.RegionAt(7, 1300, 130));
    }

    [Fact] public void CollisionStaysSoundAtTheEndOfTheWorld()
    {
        var g = new ReachGenerator(); var w = new VoxelWorld(g, 7, 10); var site = g.Layout(7).Far!.SiteOf(70, 60); var at = new Vector3(site.Centre.X + 5, 0, site.Centre.Y + 6); at.Y = w.GroundAt(at.X, at.Z); Assert.InRange(at.X, 29000, 30500);
        for (int i = 0; i < 600; i++) { float a = i * 0.05f; var r = w.Move(at, 0.35f, 1.8f, new(MathF.Cos(a) * 0.12f, -0.2f, MathF.Sin(a) * 0.12f), 0.55f); at = r.Feet; Assert.True(r.Grounded, $"lost the ground at step {i}"); Assert.False(w.Overlaps(at, 0.35f, 1.8f), $"stuck at step {i}"); }
    }
}
