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
        // The clover by the camp, where the first fight is. The valley's own packs come with its other creatures.
        const string s = "enemy.snapper";
        w.AddPack(6, -26, 1, s, s); w.AddPack(-22, -30, 1, s, s); w.AddPack(38, -34, 2, s, s, s);
        var ruin = w.Context.Content.Get<World.LocationDef>(new("location.orchard_ruin")).Centre; w.AddPack(ruin.X, ruin.Y, 3, "enemy.snapper_bruiser", s);     // the one with the smith's crate
        if (h.Stable.Count == 0) { var glade = w.Context.Content.Get<World.LocationDef>(new("location.ember_glade")).Centre; RescueField.Place(w, glade.X, glade.Y, 2); }
        return (w, h);
    }

    /// <summary>The character played last and their world, or a new pair. Damaged or newer saves are left alone and reported in <paramref name="note"/>.</summary>
    public static (CharacterSave, WorldSave) Continue(SaveStore store, out string? note)
    {
        note = null; var found = store.Characters.List(); var last = found.Select(f => f.Found).Where(f => f.Save is not null).MaxBy(f => f.Save!.SavedAt);
        if (last is { Older: true }) note = "Your newest save was damaged, so this is the one before it.";
        else if (found.Any(f => f.Found.Trouble == SaveTrouble.TooNew)) note = "One character was saved by a newer version of the game and was left alone.";
        else if (last is null && found.Count > 0) note = "Your saves could not be read. They have been left where they are.";
        var character = last?.Save ?? CharacterSave.Fresh("Rider", Combat.HeroClass.Warden);
        var world = (character.Place is { } p ? store.Worlds.Read(p.World).Save : null) ?? store.Worlds.List().Select(f => f.Found.Save).OfType<WorldSave>().MaxBy(x => x.SavedAt) ?? WorldSave.Fresh("The Reach", FirstField.Seed);
        return (character, world);
    }
}
