using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Save;
namespace Saddlewild.Sim.Core;

/// <summary>Starts or continues the real game, from Clover Rest at level 1.</summary>
public static class Story
{
    public static (SimWorld World, Hero Hero) Create(CharacterSave character, WorldSave world)
    {
        var w = new SimWorld(world.Seed); var h = w.AddHero(character.Class, character.Level, w.OnGround(0, 4)); HeroSave.Apply(h, character, w, world.Id);
        h.Facts.Hear("visited.location.clover_rest", 1);     // you wake there, so it is no discovery
        Fill(w, h.Stable.Count == 0); return (w, h);
    }

    /// <summary>The same world with nobody in it, for a server.</summary>
    public static SimWorld Open(uint seed) { var w = new SimWorld(seed); Fill(w, true); return w; }

    static void Fill(SimWorld w, bool snare)
    {
        w.AddPacksFromData();                                // the clover by the camp holds the first fight
        if (snare) { var glade = w.Context.Content.Get<World.LocationDef>(new("location.ember_glade")).Centre; RescueField.Place(w, glade.X, glade.Y, 2); }
        else { w.AddForage("forage.ember_pepper", 199, 63); w.AddForage("forage.ember_pepper", 182, 66); w.AddForage("forage.ember_pepper", 193, 50); }     // peppers grow there whether or not anyone is in a snare
        w.AddForage("forage.ember_pepper", 206, 74); w.AddForage("forage.ember_pepper", 176, 44); FlightField.Place(w);
        // Canyon Run is run by whoever turns up: a pair of wild Emberjacks and the peppers that keep them there.
        w.AddWild("mount.emberjack", -341, -628, 11); w.AddWild("mount.emberjack", -346, -622, 10); foreach (var (x, z) in new[] { (-344f, -633f), (-337f, -634f), (-350f, -627f) }) w.AddForage("forage.ember_pepper", x, z);
    }

    /// <summary>The character of that class played last and their world, or a new pair. With no class, whoever was played last. Damaged or newer saves are left alone and reported in <paramref name="note"/>.</summary>
    public static (CharacterSave, WorldSave) Continue(SaveStore store, out string? note, Combat.HeroClass? kind = null)
    {
        note = null; var found = store.Characters.List(); var last = found.Select(f => f.Found).Where(f => f.Save is { } s && (kind ?? s.Class) == s.Class).MaxBy(f => f.Save!.SavedAt);
        if (last is { Older: true }) note = "Your newest save was damaged, so this is the one before it.";
        else if (found.Any(f => f.Found.Trouble == SaveTrouble.TooNew)) note = "One character was saved by a newer version of the game and was left alone.";
        else if (found.Count > 0 && found.All(f => f.Found.Save is null)) note = "Your saves could not be read. They have been left where they are.";
        var character = last?.Save ?? CharacterSave.Fresh("Rider", kind ?? default);
        var world = (character.Place is { } p ? store.Worlds.Read(p.World).Save : null) ?? store.Worlds.List().Select(f => f.Found.Save).OfType<WorldSave>().MaxBy(x => x.SavedAt) ?? WorldSave.Fresh("The Reach", FirstField.Seed);
        return (character, world);
    }
}
