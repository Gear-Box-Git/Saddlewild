using System.Numerics;
namespace Saddlewild.Sim.World;

/// <summary>Finds a way on foot, or swimming where there is no bridge, round walls, trees and cliffs, by trying real steps and, if asked, up walls no higher than <c>climb</c>. It goes a long way round whatever it is told to <c>shun</c>. For scripted players; too slow to ask for every tick.</summary>
public static class Footpath
{
    const float Pace = 2, Hop = 1.05f;
    static readonly (int X, int Z)[] Ways = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    /// <summary>Points two metres apart, ending near the goal or, if it cannot be reached, as near as was found. One place can be passed on two floors: a landing, and the ground under it.</summary>
    public static List<Vector3> Find(IVoxelWorld w, Vector3 from, Vector3 to, float halfWidth = .45f, float height = 1.8f, int most = 20000, float climb = 0, Func<Vector3, bool>? shun = null)
    {
        static int Floor(float y) => (int)MathF.Floor(y / 4); var start = (0, 0, Floor(from.Y));
        var came = new Dictionary<(int, int, int), (int, int, int)>(); var feet = new Dictionary<(int, int, int), Vector3> { [start] = from }; var cost = new Dictionary<(int, int, int), float> { [start] = 0 };
        var open = new PriorityQueue<(int X, int Z, int), float>(); open.Enqueue(start, 0); var best = start; float nearest = float.MaxValue; var done = new HashSet<(int, int, int)>(); float afloat = w.WaterLevel - height * .62f;
        float Left(Vector3 p) => new Vector2(p.X - to.X, p.Z - to.Z).Length() + MathF.Max(0, MathF.Abs(p.Y - to.Y) - 3);
        while (open.TryDequeue(out var at, out _) && done.Count < most)
        {
            if (!done.Add(at)) continue;
            var p = feet[at]; float left = Left(p); if (left < nearest) (nearest, best) = (left, at); if (left < Pace) break;
            foreach (var (x, z) in Ways)
            {
                float up = 0; var m = w.Move(p, halfWidth, height, new(x * Pace, 0, z * Pace), Hop);
                while (m.HitWall && up < climb) { up += 1; if (w.Move(p, halfWidth, height, new(0, up, 0), 0).Feet.Y < p.Y + up - .1f) break; m = w.Move(p + new Vector3(0, up, 0), halfWidth, height, new(x * Pace, 0, z * Pace), Hop); }
                if (m.HitWall) continue;
                var q = w.Move(m.Feet, halfWidth, height, new(0, -4, 0), 0).Feet; bool swim = q.Y < afloat; if (swim) q.Y = afloat; else if (m.Feet.Y - q.Y > 3.9f) continue;
                var next = (at.X + x, at.Z + z, Floor(q.Y)); if (done.Contains(next)) continue;
                float c = cost[at] + Pace + MathF.Abs(q.Y - p.Y) + (swim ? 4 : 0) + up * 6 + (shun?.Invoke(q) == true ? 12 : 0); if (cost.TryGetValue(next, out float was) && was <= c) continue;
                cost[next] = c; came[next] = at; feet[next] = q; open.Enqueue(next, c + Left(q) * 1.4f);
            }
        }
        var way = new List<Vector3>(); for (var n = best; ; n = came[n]) { way.Add(feet[n]); if (!came.ContainsKey(n)) break; }
        way.Reverse(); return way;
    }
}
