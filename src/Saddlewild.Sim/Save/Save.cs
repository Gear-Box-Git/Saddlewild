using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Save;

/// <summary>Versioned JSON, one file per character and one per world. Characters belong to players; worlds belong to the host.
/// Write: temp file, flush, rename over the old one; keep the last 5 good copies. Read: newest copy whose checksum passes.</summary>
public sealed record CharacterSave(int Version, Guid Id, string Name, Combat.HeroClass Class, int Specialisation, int Level, long Xp,
    IReadOnlyDictionary<string, int> SkillRanks, IReadOnlyList<Items.ItemInstance> Bag, IReadOnlyDictionary<string, Guid> Equipped,
    IReadOnlyList<Items.ItemInstance> OverflowChest, IReadOnlyList<Mounts.MountRecord> Stable, IReadOnlyDictionary<string, int> Facts, string LastCampfire);
public sealed record WorldSave(int Version, Guid Id, string Name, uint Seed, double TimeOfDay, IReadOnlyDictionary<string, int> Facts);

/// <summary>One per version step, applied in order. Migrations are never edited after release.</summary>
public interface ISaveMigration { int From { get; } System.Text.Json.Nodes.JsonObject Apply(System.Text.Json.Nodes.JsonObject save); }
public static class SaveVersions { public const int Character = 1, World = 1; }
