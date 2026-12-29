using System;
using System.Collections.Generic;
using System.Numerics;
using Saddlewild.Sim.Content;

namespace Saddlewild.Sim.World;

/// <summary>Which places a traveller sees a sign over, and what it says. Pure, so it can be checked without drawing.</summary>
public static class PlaceSigns
{
    /// <summary>A sign goes away once you stand in the place.</summary>
    public const float Arrived = 1.25f;

    /// <summary>How far off a sign can be read, in metres. Towns and dungeons carry far, so that their level is known long before you are there.</summary>
    public static float Reach(LocationDef p, bool found) => p.Region == Region.CopperholdKeep && p.Kind == LocationKind.Dungeon ? 1400 : p.Kind switch
    {
        LocationKind.Town => 900, LocationKind.Dungeon => 650, _ => (found ? 260 : 190) + (p.Isle ? 220 : 0),
    };

    /// <summary>1 or more when the sign should show; higher for places that matter more. 0 when it should not.</summary>
    public static float Weight(LocationDef p, bool found, float metres)
    {
        float reach = Reach(p, found); if (metres > reach || metres < p.FlatRadius * Arrived + 6) return 0;
        return 1 + (1 - metres / reach) + (p.Kind is LocationKind.Town or LocationKind.Dungeon ? 1 : 0);
    }

    /// <summary>Towns and dungeons are known by name to everyone. Other places have to be found first.</summary>
    public static bool Named(LocationDef p, bool found) => found || p.Kind is LocationKind.Town or LocationKind.Dungeon;

    public static string Levels(int from, int to) => from == to ? $"Level {from}" : $"Level {from} to {to}";

    /// <summary>The second line. A rider on a flyer is told about the roof of the keep.</summary>
    /// <param name="fire">Whether there is a campfire to rest at. Not every camp is a friendly one.</param>
    public static string Line(IContentDb db, LocationDef p, bool flying, bool fire = false) => p.Kind switch
    {
        LocationKind.Town => db.Text("sign.town"),
        LocationKind.Dungeon when flying && p.Region == Region.CopperholdKeep => db.Text("sign.roof"),
        LocationKind.Dungeon => $"{Levels(p.MinLevel, p.MaxLevel)} {db.Text("sign.dungeon")}",
        _ when fire => db.Text("sign.camp"),
        _ => Levels(p.MinLevel, p.MaxLevel),
    };

    /// <summary>The best few, best first.</summary>
    public static void Choose(IReadOnlyList<LocationDef> places, Func<LocationDef, bool> found, Vector2 from, int most, List<LocationDef> into)
    {
        into.Clear(); Span<float> best = stackalloc float[most];
        foreach (var p in places)
        {
            float d = Vector2.Distance(p.Centre, from); if (d > 1400) continue; float w = Weight(p, found(p), d); if (w <= 0) continue;
            int at = into.Count; while (at > 0 && best[at - 1] < w) at--; if (at >= most) continue;
            if (into.Count == most) into.RemoveAt(most - 1); for (int i = into.Count; i > at; i--) best[i] = best[i - 1]; into.Insert(at, p); best[at] = w;
        }
    }
}
