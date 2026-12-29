using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Save;

/// <summary>Versioned JSON. Characters belong to players; worlds belong to the host. <see cref="SaveFiles"/> says how they are kept on disk.
/// Every collection is a copy, so a save can be written on another thread while play goes on.
/// After a release, any change to these records needs a new version and a migration: a test holds their shape.</summary>
public sealed record CharacterSave(int Version, Guid Id, string Name, Combat.HeroClass Class, int Specialisation, int Level, long Xp,
    IReadOnlyDictionary<string, int> SkillRanks, IReadOnlyList<Items.ItemInstance> Bag, IReadOnlyDictionary<string, Guid> Equipped,
    IReadOnlyList<Items.ItemInstance> OverflowChest, IReadOnlyList<Mounts.MountRecord> Stable, IReadOnlyDictionary<string, int> Facts, string LastCampfire,
    int Potions = 3, Guid ActiveMount = default, string TrackedQuest = "", SavedPlace? Place = null, double PlayedSeconds = 0, DateTime SavedAt = default, string Meal = "", float MealLeft = 0)
{
    public static CharacterSave Fresh(string name, Combat.HeroClass kind) => new(SaveVersions.Character, Guid.NewGuid(), name, kind, 0, 1, 0,
        new Dictionary<string, int>(), [], new Dictionary<string, Guid>(), [], [], new Dictionary<string, int>(), "");
}
/// <summary>Where the character stood. Only used in the same world, and only if there is still room to stand there.</summary>
public sealed record SavedPlace(Guid World, Vector3 Feet, float Yaw, Vector3 Campfire);
/// <param name="TimeOfDay">In days since the world began, so 3.5 is noon of the fourth day. The weather follows from it.</param>
public sealed record WorldSave(int Version, Guid Id, string Name, uint Seed, double TimeOfDay, IReadOnlyDictionary<string, int> Facts, DateTime SavedAt = default)
{
    public static WorldSave Fresh(string name, uint seed) => new(SaveVersions.World, Guid.NewGuid(), name, seed, 0.35, new Dictionary<string, int>());
}

/// <summary>One per version step, applied in order. Migrations are never edited after release.</summary>
public interface ISaveMigration { int From { get; } System.Text.Json.Nodes.JsonObject Apply(System.Text.Json.Nodes.JsonObject save); }
public static class SaveVersions { public const int Character = 1, World = 1; }
