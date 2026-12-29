using Xunit;
using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Tests;

public class MiniatureTests
{
    static readonly ReachGenerator Reach = new();

    [Theory] [InlineData(FirstField.Seed)] [InlineData(3u)] [InlineData(901u)]
    public void TheMapHoldsEveryPlaceInEveryWorld(uint seed)
    {
        var m = new Miniature(Reach, seed);
        foreach (var l in ContentDb.Load().All<LocationDef>()) { Assert.True(m.At(l.Centre.X, l.Centre.Y) is not null, $"{l.Id} is off the map"); if (l.Id.Value != "location.tidemaw_deep")     /* a boss in its own pool */ Assert.True(m.KindAt(l.Centre.X, l.Centre.Y) != Cube.Water, $"{l.Id} is under water on the map"); }
        Assert.InRange(m.Trees.Count, 500, 3000);
        // It is a cut-out: the corners are open, and nothing touches the border.
        for (int i = 0; i < Miniature.Across; i++) foreach (var (x, z) in new[] { (i, 0), (i, Miniature.Across - 1), (0, i), (Miniature.Across - 1, i) }) Assert.Equal(Miniature.Nothing, m.Top(x, z));
    }

    [Fact] public void TheMapShowsTheRealLand()
    {
        var m = new Miniature(Reach, FirstField.Seed); int snow = 0; for (int i = 0; i < 100; i++) if (m.KindAt(600 + i % 10 * 30, -1000 + i / 10 * 20) == Cube.Snow) snow++; Assert.InRange(snow, 60, 100); Assert.Equal(Cube.Water, m.KindAt(520, 700)); Assert.True(m.At(800, -960)!.Value.Y > m.At(-150, 0)!.Value.Y + 6);
        Assert.Contains(m.Trees, t => t.Kind == Cube.Pine); Assert.Contains(m.Trees, t => t.Kind == Cube.LeafAutumn && t.At.X * Miniature.Cell < -400 && t.At.Z > 0);
    }
}
