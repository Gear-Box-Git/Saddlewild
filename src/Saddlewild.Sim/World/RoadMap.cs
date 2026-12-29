using System.Numerics;
namespace Saddlewild.Sim.World;

/// <summary>The way between two far places along the roads, which everyone can walk. For scripted players: straight across country the canyons are a maze.</summary>
public sealed class RoadMap
{
    readonly List<Vector2>[] _roads; readonly ReachPlan _plan;

    public RoadMap(ReachGenerator land, uint seed, ReachPlan plan)
    {
        _plan = plan; _roads = [.. plan.Roads.Select(_ => new List<Vector2>())];
        foreach (var s in land.Layout(seed).Roads) { if (s.Road >= _roads.Length) continue; /* the causeway to the Far Reach */ var r = _roads[s.Road]; if (r.Count == 0) r.Add(new Vector2(s.Ax, s.Az) / 2); r.Add(new Vector2(s.Ax + s.Dx, s.Az + s.Dz) / 2); }
    }

    /// <summary>From the nearest bit of road to the place nearest the goal, a point every seven metres. Empty if both are nearest the same place, unless it is asked for all the same.</summary>
    public List<Vector2> Route(Vector2 from, Vector2 to, bool always = false)
    {
        int goal = Nearest(to), road = 0, on = 0; float best = float.MaxValue; int here = Nearest(from); if (goal == here && !always) return [];
        // Out of a dungeon by its gate, whatever road runs past the back of it.
        var home = _plan.Locations[here]; if (home.Yard is { } yard && Vector2.Distance(from, home.Centre + yard.Offset) < yard.Radius + 6) from = home.Centre;
        for (int r = 0; r < _roads.Length; r++) for (int i = 0; i < _roads[r].Count; i++) if (Vector2.DistanceSquared(_roads[r][i], from) is var d && d < best) (best, road, on) = (d, r, i);
        // Shortest way from the goal back to every place, then down the road we stand on by whichever end is nearer.
        var left = new Dictionary<int, (float Far, int Road, int Next)> { [goal] = (0, -1, goal) }; var open = new PriorityQueue<int, float>(); open.Enqueue(goal, 0);
        while (open.TryDequeue(out int at, out float far))
        {
            if (far > left[at].Far) continue;
            for (int r = 0; r < _roads.Length; r++)
            {
                var (a, b) = _plan.Roads[r]; if (a != at && b != at) continue; int next = a == at ? b : a; float all = far + Length(r);
                if (!left.TryGetValue(next, out var was) || all < was.Far) { left[next] = (all, r, at); open.Enqueue(next, all); }
            }
        }
        var (p, q) = _plan.Roads[road]; float byP = left.TryGetValue(p, out var lp) ? lp.Far + Length(road) * on / _roads[road].Count : float.MaxValue, byQ = left.TryGetValue(q, out var lq) ? lq.Far + Length(road) * (1 - (float)on / _roads[road].Count) : float.MaxValue; if (byP == float.MaxValue && byQ == float.MaxValue) return [];
        var way = new List<Vector2>(); int now; if (byQ < byP) { way.AddRange(_roads[road].Skip(on)); now = q; } else { way.AddRange(_roads[road].Take(on + 1).Reverse()); now = p; }
        while (now != goal) { var (_, r, next) = left[now]; way.AddRange(_plan.Roads[r].From == now ? _roads[r] : Enumerable.Reverse(_roads[r])); now = next; }
        return way;
    }
    int Nearest(Vector2 at) { int best = 0; for (int i = 1; i < _plan.Locations.Count; i++) if (Vector2.DistanceSquared(_plan.Locations[i].Centre, at) < Vector2.DistanceSquared(_plan.Locations[best].Centre, at)) best = i; return best; }
    float Length(int road) => _roads[road].Count * 7f;
}
