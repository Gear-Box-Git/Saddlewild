using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>The parts of the Reach that no seed changes: where places stand, which roads join them and where rivers run. All in metres.</summary>
public sealed class ReachPlan
{
    public IReadOnlyList<LocationDef> Locations { get; }
    /// <summary>Where the causeway comes ashore beyond the sea, and the place it leaves from. The Far Reach is no part of the plan of the Reach.</summary>
    public LocationDef? Landing { get; }
    public int CausewayFrom { get; }
    /// <summary>Pairs of places joined by a road. Together they connect every place that is not an isle.</summary>
    public IReadOnlyList<(int From, int To)> Roads { get; }
    /// <summary>Banks of sand that join isles to the shore, so that nobody needs a mount to reach them.</summary>
    public IReadOnlyList<SandbarDef> Sandbars { get; }
    /// <summary>River courses, from source to mouth.</summary>
    public IReadOnlyList<(float X, float Z)[]> Rivers { get; } =
    [
        [(380, -560), (300, -400), (190, -260), (90, -110), (94, 10), (108, 150), (170, 300), (300, 470), (380, 660)],
        [(-330, -430), (-270, -280), (-232, -120), (-232, 0), (-215, 120), (-110, 270), (40, 330), (170, 300)],
        [(-560, 180), (-640, 380), (-780, 520), (-1000, 640), (-1250, 720), (-1500, 760)],
        [(-480, -640), (-700, -580), (-950, -640), (-1200, -600), (-1500, -620)],
        [(1010, -380), (930, -200), (1010, 60), (970, 300), (860, 520), (760, 700)],
    ];

    static readonly Lazy<ReachPlan> Shared = new(() => new(ContentDb.Load()));
    public static ReachPlan Default => Shared.Value;

    public ReachPlan(IContentDb content)
    {
        var all = content.All<LocationDef>(); Locations = [.. all.Where(l => l.Region != Region.FarReach)]; Roads = Join(Locations); Sandbars = content.All<SandbarDef>(); Landing = all.FirstOrDefault(l => l.Region == Region.FarReach);
        if (Landing is { } shore) CausewayFrom = Enumerable.Range(0, Locations.Count).Where(i => !Locations[i].Isle).MinBy(i => System.Numerics.Vector2.DistanceSquared(Locations[i].Centre, shore.Centre));
    }

    /// <summary>The shortest set of roads that joins everything, then a few more so that journeys can be loops.</summary>
    static List<(int, int)> Join(IReadOnlyList<LocationDef> at)
    {
        var land = Enumerable.Range(0, at.Count).Where(i => !at[i].Isle).ToList(); var roads = new List<(int, int)>();
        if (land.Count == 0) return roads;
        float Gap(int a, int b) { var d = at[a].Centre - at[b].Centre; return d.X * d.X + d.Y * d.Y; }
        var joined = new List<int> { land[0] }; var left = land.Skip(1).ToList();
        while (left.Count > 0)
        {
            int from = 0, to = 0; float best = float.MaxValue;
            foreach (int a in joined) foreach (int b in left) if (Gap(a, b) < best) { best = Gap(a, b); (from, to) = (a, b); }
            roads.Add((from, to)); joined.Add(to); left.Remove(to);
        }
        // A pair gets its own road when no third place lies nearly between them.
        foreach (int a in land) foreach (int b in land)
            if (a < b && Gap(a, b) < 330 * 330 && !roads.Contains((a, b)) && !roads.Contains((b, a)) && !land.Exists(c => c != a && c != b && Gap(a, c) + Gap(c, b) < Gap(a, b) * 1.25f)) roads.Add((a, b));
        return roads;
    }
}
