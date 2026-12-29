using Saddlewild.Sim.Combat;
namespace Saddlewild.Sim.Core;

/// <summary>Sets up the first playable field: a hero, an Emberjack and packs of snappers.</summary>
public static class FirstField
{
    public const uint Seed = 7;
    public const int HeroLevel = 9;
    /// <summary>The first field starts with one rank of Saddle Strike, so the second skill can be tried from the saddle.</summary>
    public static void Gift(Actors.Hero h) => h.Skills?.Raise(new("riding.saddle_strike"), h.Level);
    public static (SimWorld World, Actors.Hero Hero, Actors.Mount Mount) Create(uint seed = Seed, string tuning = "tuning.ride.emberjack", bool packs = true, string heroTuning = "tuning.hero", HeroClass kind = HeroClass.Warden)
    {
        var w = new SimWorld(seed, heroTuning: heroTuning); var h = w.AddHero(kind, HeroLevel, w.OnGround(0, 4)); Gift(h); h.Facts.Hear("visited.location.clover_rest", 1); var m = w.AddMount("mount.emberjack", h, w.OnGround(2.6f, 3), tuning);
        if (packs)
        {
            const string s = "enemy.snapper", p = "enemy.snapper_spitter", b = "enemy.snapper_bruiser";
            w.AddPack(-3, -30, 8, s, s, s);
            w.AddPack(-34, -8, 8, s, s, p, s);
            w.AddPack(14, -62, 9, s, s, s, s, p);
            w.AddPack(-46, -66, 9, b, s, s, p);
            w.AddPack(-70, 30, 9, s, s, s, p, p);
            w.AddPack(-14, 66, 10, b, s, s, s, p);
            w.AddPacksFromData(d => d.Location.Value != "location.clover_rest");       // the field has its own, above
            w.AddWildFromData();
            RescueField.Place(w, 50, -22, 9);
            w.AddWild("mount.emberjack", 190, 60, 4); w.AddForage("forage.ember_pepper", 180, 52); w.AddForage("forage.ember_pepper", 199, 66);          // Ember Glade
            ShoreField.Wild(w);
        }
        return (w, h, m);
    }
}
