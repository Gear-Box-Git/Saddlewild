using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Net;

/// <summary>Host decides everything except a player's own movement, which the client predicts and the host checks.
/// Solo play runs this same host in-process with a loopback transport: there is no separate offline path.</summary>
public static class Protocol
{
    public const ushort Version = 1;            // bump on any wire change; mismatched versions are refused with a clear message
    public const int DefaultPort = 28001;
    public const int SnapshotsPerSecond = 20;
    public const int InterpolationMs = 100, MaxRewindMs = 200, InputRedundancy = 4;
}
public enum Channel : byte { Input /* unreliable */, Snapshot /* unreliable, newest wins */, Events /* reliable ordered */, Bulk /* reliable, own order */ }

public interface ITransport : IDisposable
{
    void Send(int peer, Channel channel, ReadOnlySpan<byte> data);
    bool TryReceive(out int peer, out Channel channel, out ReadOnlyMemory<byte> data);
    event Action<int, bool> PeerChanged;        // (peer, joined)
}

public readonly record struct ActorState(EntityId Id, ContentId Def, Vector3 Feet, Vector3 Velocity, float Yaw, int Health, int MaxHealth,
    ushort ActionIndex, uint ActionTick, EntityId RidingOn, byte Seat);
public sealed record Snapshot(uint Tick, uint LastInputTick, IReadOnlyList<ActorState> Actors);

/// <summary>Sent on join. The client generates terrain itself and must report the same hash, or the join is refused.</summary>
public sealed record Welcome(ushort ProtocolVersion, uint WorldSeed, ulong TerrainHash, uint Tick, int YourPeer, Guid WorldId);
