using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

public enum MountKind : byte { Emberjack, Cragram, Pondback, Hushwing }
/// <summary>Following = fighting beside the rider; Waiting = could not path, sitting nearby; Retreated = recovering, never dead.</summary>
public enum MountState : byte { Stabled, Following, Waiting, Ridden, Returning, Retreated }
public enum Medium : byte { Ground, Air, DeepWater }

public sealed record MountDef(ContentId Id, MountKind Kind, string NameKey, float RunSpeed, float SwimSpeed, float MeterSeconds,
    int Wingbeats, int Seats, ContentId SaddleSkill, ContentId Food) : Content.IContentDef;

/// <summary>Saved with the character.</summary>
public sealed record MountRecord(Guid Id, MountKind Kind, byte Breed, string Name, int Level, long Xp, int Bond, IReadOnlyList<Guid> Tack);

public static class MountRules
{
    public const int StableSize = 4, BreedsPerKind = 4, TrustParts = 4, HushwingBeats = 5;
    public const float EmberjackSpeed = 13f, OnFootSpeed = 6f, CragramGripSeconds = 12f;

    /// <summary>In the air only an owl may appear; in deep water only a swimmer or a flyer. Anywhere on land, all four.</summary>
    public static bool CanSwapTo(MountKind to, Medium at) => at switch
    {
        Medium.Air => to == MountKind.Hushwing,
        Medium.DeepWater => to is MountKind.Pondback or MountKind.Hushwing,
        _ => true,
    };

    /// <summary>Class skills usable from the saddle: one, plus one per Saddle Strike rank, up to all four.</summary>
    public static int MountedClassSkills(int saddleStrikeRank) => Math.Clamp(1 + saddleStrikeRank, 1, 4);
}

public sealed record MountMeterLow(uint Tick, EntityId Mount, float SecondsLeft) : ISimEvent;   // always sent before empty
public sealed record MountTamed(uint Tick, EntityId Player, MountRecord Mount) : ISimEvent;
public sealed record LeaptOff(uint Tick, EntityId Player, Vector3 Velocity) : ISimEvent;
