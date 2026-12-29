using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>For the screen: does this hero hold what this mount eats?</summary>
public static class MountFood { public static bool Any(Hero h, Mount m) => Pantry.Count(h, m.Kind.Food) > 0; }

static class Pantry
{
    public static int Count(Hero h, ContentId food) => h.Food.GetValueOrDefault(food);
    public static bool Take(Hero h, ContentId food) { int n = Count(h, food); if (n == 0) return false; h.Food[food] = n - 1; return true; }
    public static void Give(SimContext ctx, Hero h, ContentId food, int count, Vector3 at) => h.Food[food] = Count(h, food) + count;
}
