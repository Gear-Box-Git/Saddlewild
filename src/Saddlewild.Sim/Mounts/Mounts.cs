using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

public enum MountKind : byte { Emberjack, Cragram, Pondback, Hushwing }
/// <summary>Following = fighting beside the rider; Waiting = could not path, sitting nearby; Retreated = recovering, never dead.
/// Wild and Trapped have no owner yet.</summary>
public enum MountState : byte { Stabled, Following, Waiting, Ridden, Returning, Retreated, Wild, Trapped }
/// <summary>Something only some kinds do, for others to see. A kit sets it.</summary>
public enum MountDoing : byte { None, Climbing, Gliding, Diving, Shelled, Dropping }
public enum Medium : byte { Ground, Air, DeepWater }

/// <param name="Draught">How deep it sits in the water when afloat, in metres. 0 is a little over half its height.</param>
public sealed record MountDef(ContentId Id, MountKind Kind, string NameKey, float RunSpeed, float SwimSpeed, float MeterSeconds,
    int Wingbeats, int Seats, ContentId SaddleSkill, ContentId Food, float BodyHalfWidth = 0.55f, float BodyHeight = 2.3f, float Draught = 0) : Content.IContentDef
{
    /// <summary>At home in the water: it follows its hero there and can be called there.</summary>
    public bool Swims => SwimSpeed > RunSpeed;
}

/// <summary>One of the four breeds of a kind. It changes how a mount looks and where it lives, never what it can do, so nobody has to ride the one they like less.</summary>
/// <param name="Number">0 to 3, as saved in MountRecord. 0 is the common breed, which the model's own colours show.</param>
/// <param name="Region">Where a wild one lives. The map tells it.</param>
/// <param name="Colours">Replaces the model's palette colours by name. The model's box group "breed.N" is its own shape.</param>
public sealed record BreedDef(ContentId Id, MountKind Kind, byte Number, Content.Region Region, IReadOnlyDictionary<string, string> Colours) : Content.IContentDef { public string NameKey => Id.Value; public string AboutKey => Id.Value + ".about"; }

/// <summary>Saved with the character.</summary>
public sealed record MountRecord(Guid Id, MountKind Kind, byte Breed, string Name, int Level, long Xp, int Bond, IReadOnlyList<Guid> Tack);

public static class MountRules
{
    /// <summary>The order mounts stand in on screen and are swapped through: by kind, then by when they joined.</summary>
    public static IEnumerable<MountRecord> InOrder(IEnumerable<MountRecord> stable) => stable.OrderBy(r => r.Kind);
    public const int StableSize = 4, BreedsPerKind = 4, TrustParts = 4, HushwingBeats = 5;
    public const float RetreatSeconds = 15;
    public const float EmberjackSpeed = 13f, OnFootSpeed = 6f, CragramGripSeconds = 12f;

    /// <summary>In the air only an owl may appear; in deep water only a swimmer or a flyer. Anywhere on land, all four.</summary>
    public static bool CanSwapTo(MountKind to, Medium at) => at switch
    {
        Medium.Air => to == MountKind.Hushwing,
        Medium.DeepWater => to is MountKind.Pondback or MountKind.Hushwing,
        _ => true,
    };

    /// <summary>Tougher than its rider, because it cannot dodge.</summary>
    public static int Health(int level) => Progression.Formulas.PlayerHealth(level) * 3 / 2;
    /// <summary>The same with bond and tack counted.</summary>
    public static int HealthOf(Actors.Mount m) => (int)(Health(m.Level) * (1 + m.Gear.Health));

    /// <summary>A mount that nobody owns yet. The caller adds it to the world.</summary>
    public static Actors.Mount Create(SimContext ctx, ContentId def, int level, Vector3 at, float yaw, string? tuning = null, int breed = 0)
    {
        var kind = ctx.Content.Get<MountDef>(def); int health = Health(level);
        var m = new Actors.Mount { Id = ctx.NewId(), Def = def, Breed = (byte)breed, Kind = kind, Tuning = ctx.Content.Get<Content.RideTuning>(new(tuning ?? "tuning.ride." + def.Value["mount.".Length..])), Level = level, HalfWidth = kind.BodyHalfWidth, Height = kind.BodyHeight, Health = health, MaxHealth = health, Wingbeats = kind.Wingbeats };
        m.Place(at, yaw); m.Grounded = true; return m;
    }

    /// <summary>Null for a kind this version does not have.</summary>
    public static MountDef? DefOf(Content.IContentDb content, MountKind kind) { foreach (var d in content.All<MountDef>()) if (d.Kind == kind) return d; return null; }

    /// <summary>The common breed for a number this version does not have.</summary>
    public static BreedDef BreedOf(Content.IContentDb content, MountKind kind, int number) { BreedDef? common = null; foreach (var b in content.All<BreedDef>()) if (b.Kind == kind) { if (b.Number == number) return b; if (b.Number == 0) common = b; } return common!; }

    /// <summary>Drawn from the world's own random numbers, so the same play gives the same world.</summary>
    internal static Guid NewGuid(ref SimRandom r) { Span<byte> b = stackalloc byte[16]; BitConverter.TryWriteBytes(b, r.NextULong()); BitConverter.TryWriteBytes(b[8..], r.NextULong()); return new(b); }

    /// <summary>Class skills usable from the saddle: one, plus one per Saddle Strike rank, up to all four.</summary>
    public static int MountedClassSkills(int saddleStrikeRank) => Math.Clamp(1 + saddleStrikeRank, 1, 4);
}

public sealed record MountMeterLow(uint Tick, EntityId Mount, float SecondsLeft) : ISimEvent;   // always sent before empty
public sealed record MountTamed(uint Tick, EntityId Player, MountRecord Mount) : ISimEvent;
public sealed record LeaptOff(uint Tick, EntityId Player, Vector3 Velocity) : ISimEvent;
