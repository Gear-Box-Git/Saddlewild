using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>Where mount food is kept.</summary>
static class Pantry
{
    public static int Count(Hero h, ContentId food) => h.Food.GetValueOrDefault(food);
    public static bool Take(Hero h, ContentId food) { int n = Count(h, food); if (n == 0) return false; h.Food[food] = n - 1; return true; }
    public static void Give(SimContext ctx, Hero h, ContentId food, int count, Vector3 at) => h.Food[food] = Count(h, food) + count;
}
