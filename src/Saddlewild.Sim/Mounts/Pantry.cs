using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>For the screen: does this hero hold what this mount eats?</summary>
public static class MountFood { public static bool Any(Hero h, Mount m) => Pantry.Count(h, m.Kind.Food) > 0; }

static class Pantry
{
    public static int Count(Hero h, ContentId food) => h.Items?.Count(food) ?? 0;
    public static bool Take(Hero h, ContentId food) => h.Items?.Take(food, 1) ?? false;
    public static void Give(SimContext ctx, Hero h, ContentId food, int count, Vector3 at) => Items.LootSystem.Give(ctx, h, food, count, at);
}
