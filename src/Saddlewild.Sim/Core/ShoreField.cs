using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.Core;

/// <summary>The beach below Belltide Harbour, for trying the Pondback: one saddled and ready, open sea to the south, and snappers up the beach.</summary>
public static class ShoreField
{
    public const float X = 530, Shore = 513;
    public static (SimWorld World, Hero Hero, Mount Mount) Create(uint seed = FirstField.Seed, HeroClass kind = HeroClass.Warden, int level = FirstField.HeroLevel, bool packs = true)
    {
        var w = new SimWorld(seed); var h = w.AddHero(kind, level, w.OnGround(X, Shore), MathF.PI); FirstField.Gift(h); var m = w.AddMount("mount.pondback", h, w.OnGround(X + 3, Shore + 1));
        h.Stable.Add(new MountRecord(MountRules.NewGuid(ref w.Context.Random), MountKind.Emberjack, 0, "", level, 0, 0, []));
        if (packs) { w.AddPack(X - 26, Shore - 12, level, "enemy.snapper", "enemy.snapper", "enemy.snapper_spitter"); Wild(w); }
        return (w, h, m);
    }

    /// <summary>Where Pondbacks live: the harbour beach, Turtle Strand, and out at sea Lantern Shoals and Sunkbell Isle. Each keeps to the nearest shore, wherever this world has put it.</summary>
    static readonly (Vector2 Near, int Level, int Breed)[] Homes = [(new(592, 506), 11, 0), (new(1230, 800), 13, 2), (new(650, 830), 12, 1), (new(430, 960), 14, 3)];
    public static void Wild(SimWorld w)
    {
        foreach (var (near, level, breed) in Homes)
        {
            var at = Beach(w, near, 320) ?? near; w.AddWild("mount.pondback", at.X, at.Y, level, breed); int lilies = 0;
            for (int i = 0; i < 24 && lilies < 4; i++)
            {
                var to = at + new Vector2(MathF.Cos(i * 2.4f), MathF.Sin(i * 2.4f)) * (6 + i * 0.5f); float up = w.Terrain.GroundAt(to.X, to.Y) - w.Terrain.WaterLevel; if (up is < 0 or > 5) continue;
                w.AddForage("forage.lantern_lily", to.X, to.Y); lilies++;
            }
        }
    }

    /// <summary>The nearest low ground with water deep enough to swim in beside it, or null if there is none within reach. Never under a steep bank, where a turtle could not come to whoever feeds it.</summary>
    public static Vector2? Beach(SimWorld w, Vector2 near, float reach)
    {
        float Up(Vector2 p) => w.Terrain.GroundAt(p.X, p.Y) - w.Terrain.WaterLevel;
        for (float out_ = 0; out_ <= reach; out_ += 4)
            for (int i = 0, n = 1 + (int)(out_ * 2); i < n; i++)
            {
                float a = MathF.Tau * i / n; var p = near + new Vector2(MathF.Cos(a), MathF.Sin(a)) * out_; if (Up(p) is < 0.1f or > 1.4f) continue;
                bool bank = false; for (int k = 0; k < 8 && !bank; k++) bank = Up(p + new Vector2(MathF.Cos(k * MathF.PI / 4), MathF.Sin(k * MathF.PI / 4)) * 5) > Up(p) + 2; if (bank) continue;
                for (int k = 0; k < 8; k++) if (Up(p + new Vector2(MathF.Cos(k * MathF.PI / 4), MathF.Sin(k * MathF.PI / 4)) * 9) < -2) return p;
            }
        return null;
    }
}
