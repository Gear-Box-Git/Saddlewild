using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
namespace Saddlewild.Sim.Core;

/// <summary>The first mount: a hero with none, an Emberjack in a snare, the snappers guarding it, and pepper bushes near by.</summary>
public static class RescueField
{
    public static (SimWorld World, Hero Hero, Mount Mount) Create(uint seed = FirstField.Seed, int level = 2)
    {
        var w = new SimWorld(seed); var h = w.AddHero(HeroClass.Warden, level, w.OnGround(0, 4)); return (w, h, Place(w, 2, -34, level));
    }
    /// <summary>Sets the scene anywhere: guards round the snare, and enough peppers within sight to finish the taming.</summary>
    public static Mount Place(SimWorld w, float x, float z, int level)
    {
        var m = w.AddRescue("mount.emberjack", x, z, level, "enemy.snapper", "enemy.snapper");
        w.AddForage("forage.ember_pepper", x + 9, z + 3); w.AddForage("forage.ember_pepper", x - 8, z + 6); w.AddForage("forage.ember_pepper", x + 3, z - 10); return m;
    }
}
