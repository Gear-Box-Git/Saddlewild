using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Net;

/// <summary>Host decides everything except a player's own movement, which the client predicts and the host checks.
/// Solo play runs this same host in-process with nobody connected: there is no separate offline path.</summary>
public static class Protocol
{
    public const ushort Version = 1;            // bump on any wire change; mismatched versions are refused with a clear message
    public const int DefaultPort = 28001;
    public const int SnapshotsPerSecond = 20;
    /// <summary>MaxRewindMs covers a 150 ms ping plus the 100 ms that others are drawn in the past, with room for jitter.</summary>
    public const int InterpolationMs = 100, MaxRewindMs = 350, InputRedundancy = 4;
    public const int TicksPerSnapshot = SimConst.TicksPerSecond / SnapshotsPerSecond;
    /// <summary>Unreliable messages stay under this, so no router has to split them.</summary>
    public const int MaxDatagram = 980;
    public const int MaxNameLength = 20;
    /// <summary>The largest saved character either side will read, and how often the host sends each player theirs.</summary>
    public const int MaxCharacterBytes = 4 * 1024 * 1024, KeepEverySeconds = 15, KeepGapSeconds = 2, KeepBytesPerSecond = 100_000;
}
public enum Channel : byte { Input /* unreliable */, Snapshot /* unreliable, newest wins */, Events /* reliable ordered */, Bulk /* reliable, own order */ }

public interface ITransport : IDisposable
{
    void Send(int peer, Channel channel, ReadOnlySpan<byte> data);
    /// <summary>Data is valid until the next call.</summary>
    bool TryReceive(out int peer, out Channel channel, out ReadOnlyMemory<byte> data);
    event Action<int, bool> PeerChanged;        // (peer, joined), raised from inside TryReceive
    /// <summary>Closes one connection after sending what is already queued.</summary>
    void Drop(int peer);
    /// <summary>Round trip in milliseconds, 0 while unknown.</summary>
    int PingMs(int peer);
}

[Flags]
public enum ActorFlags : ushort
{
    None = 0, Grounded = 1, InWater = 2, Staggered = 4, Reeling = 8, Tumbling = 16, Leaping = 32, Dodging = 64, Charging = 128, ChargeWindup = 256, Rallied = 512, Skidding = 1024, Wild = 2048, Hidden = 4096, Hawk = 8192, Raining = 16384,
    /// <summary>A hero riding behind someone else.</summary>
    SecondSeat = 32768,
    /// <summary>Of creatures, which do none of the things these bits mean for heroes.</summary>
    Guarding = Dodging, Roused = Rallied,
}
/// <param name="ActionIndex">0 for none; otherwise one more than the place in the sorted action list, or in the creature's own attacks.</param>
/// <param name="RidingOn">A hero's mount, or the hero a creature is after.</param>
public readonly record struct ActorState(EntityId Id, ContentId Def, Vector3 Feet, Vector3 Velocity, float Yaw, int Health, int MaxHealth,
    ushort ActionIndex, uint ActionTick, EntityId RidingOn, byte Seat)
{
    public ActorFlags Flags { get; init; }
    public byte Mood { get; init; }
    public byte Level { get; init; }
    /// <summary>Wild mounts only: trust in fiftieths of a part, and what it is doing. RidingOn is then whoever is winning it.</summary>
    public byte Trust { get; init; }
    public byte WildMood { get; init; }
}
public sealed record Snapshot(uint Tick, uint LastInputTick, IReadOnlyList<ActorState> Actors);

/// <summary>Sent on join. The client generates terrain itself and must report the same hash, or the join is refused.</summary>
public sealed record Welcome(ushort ProtocolVersion, uint WorldSeed, ulong TerrainHash, uint Tick, int YourPeer, Guid WorldId);

/// <summary>What a player asks for when joining. The host decides what they get.</summary>
/// <param name="Character">Who they bring, or null for someone the host makes up. Players own their characters, so the host checks that one is sound, not that it was earned.</param>
/// <param name="Key">The world's key, from an invite. 0 for none.</param>
public sealed record JoinRequest(string Name, HeroClass Class, Save.CharacterSave? Character = null, uint Key = 0);

/// <summary>Lets the rules allow for the delay of distant players. Null in solo play and on clients.</summary>
public interface ILagPolicy
{
    /// <summary>Called before a hero, or the mount they own, acts: puts creatures where that player saw them.</summary>
    void Enter(SimContext ctx, Actors.Hero hero);
    /// <summary>Called after: puts them back.</summary>
    void Leave(SimContext ctx, Actors.Hero hero);
    /// <summary>True if this hit on a distant player must wait until their dodge or brace has had time to arrive.</summary>
    bool Hold(SimContext ctx, in HitRequest hit);
}

public enum SessionState : byte { Connecting, Joining, Playing, Ended }

/// <summary>A running game, seen by the presentation layer. Hosting, solo and joined play look the same from here.</summary>
public interface ISession : IDisposable
{
    SessionState State { get; }
    /// <summary>Why the session ended, in words for the player.</summary>
    string? Ended { get; }
    /// <summary>Read actors, terrain and events from here. Only call the session's Step, never this world's. Null until joined.</summary>
    SimWorld? World { get; }
    Actors.Hero? Me { get; }
    /// <summary>Multiply real time by this before counting ticks. A client uses it to keep pace with the host.</summary>
    float Rate { get; }
    int PingMs { get; }
    void Step(in InputFrame input);
    /// <summary>Sends a choice to whoever runs the world, and returns its number. It has been handled once Me.LastCommand reaches that.</summary>
    uint Do(IHeroCommand command);
}
