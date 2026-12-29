using System.Numerics;
namespace Saddlewild.Sim.Core;

/// <summary>Fixed simulation constants. Units are metres and seconds. X east, Y up, Z south; yaw 0 faces north (-Z).</summary>
public static class SimConst
{
    public const int TicksPerSecond = 60;
    public const float Dt = 1f / TicksPerSecond;
    public const float CubeSize = 0.5f;
    public const int ChunkCubes = 32;          // one chunk is 16 m on a side
    public const int WorldMetres = 3000;       // the Reach, centred on the origin
    public const int MaxPlayers = 4;
}

/// <summary>Runtime handle, assigned by the host. Never saved.</summary>
public readonly record struct EntityId(uint Value) { public static readonly EntityId None = new(0); }

/// <summary>Stable text id for content, e.g. "enemy.snapper". Saved and sent; never renamed after release without a migration.</summary>
public readonly record struct ContentId(string Value) { public override string ToString() => Value; }

/// <summary>Logical buttons for one tick. Devices are mapped to these in the client; the sim never sees a key or pad.
/// Pad defaults: A Jump, X Attack, Y Skill1, B Skill2, RB Skill3, RT Skill4, LB Dodge, LT AltSkill,
/// D-pad up Whistle, left/right SwapPrev/SwapNext, down tap Interact, down hold Potion.</summary>
[Flags]
public enum Buttons : ushort
{
    None = 0, Jump = 1, Attack = 2, Skill1 = 4, Skill2 = 8, Skill3 = 16, Skill4 = 32, Dodge = 64, AltSkill = 128,
    Whistle = 256, SwapPrev = 512, SwapNext = 1024, Interact = 2048, Potion = 4096, Walk = 8192, LockOn = 16384,
}

/// <summary>One player's intent for one tick. Move is camera-relative, already rotated to world XZ, length 0..1.</summary>
public readonly record struct InputFrame(uint Tick, Buttons Held, Vector2 Move, float AimYaw, float AimPitch)
{
    /// <summary>Which way and how far an attack on foot would go on a distant player's own screen. Null leaves the rules to choose.</summary>
    public Facing? Facing { get; init; }
}
/// <param name="Gap">Metres to lunge to stand before the creature aimed at, or negative if there is none.</param>
public readonly record struct Facing(float Yaw, float Gap);

/// <summary>Seeded random. Use this, never System.Random, in anything the host decides or the world generates.</summary>
public struct SimRandom(ulong seed)
{
    private ulong _s = seed;
    public ulong NextULong() { ulong z = _s += 0x9E3779B97F4A7C15UL; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return z ^ (z >> 31); }
    public float NextFloat() => (NextULong() >> 40) * (1f / (1 << 24));
    public int Range(int minInclusive, int maxExclusive) => minInclusive + (int)(NextULong() % (ulong)(maxExclusive - minInclusive));
}

/// <summary>Everything the presentation layer reacts to: animation, sound, particles, captions, numbers.
/// Systems append events; they never call the client. Add new event types here, additively.</summary>
public interface ISimEvent { uint Tick { get; } }
/// <summary>An event only one player is told about: the hero named by its first EntityId.</summary>
public interface IPersonalEvent : ISimEvent;

/// <summary>A choice that buttons cannot carry, such as equipping an item or answering in a conversation. Make it a small record with the same kinds of field as events.
/// Send it with ISession.Do; systems find it in SimContext.Commands. It may come from a stranger's machine, so check everything against the rules.</summary>
public interface IHeroCommand;

/// <summary>A gameplay system. Order is fixed in one place (SimWorld) and is part of the contract:
/// Input, Mounts, Movement, Skills, Combat, Ai, Taming, Loot, Progression, Quests, World.</summary>
public interface ISimSystem { void Step(SimContext ctx); }

public sealed class SimContext
{
    public uint Tick { get; set; }
    public required World.IVoxelWorld World { get; init; }
    public required Content.IContentDb Content { get; init; }
    /// <summary>Time of day and weather. Now is the time in days.</summary>
    public required World.WorldSky Sky { get; init; }
    public double Now => Sky.At(Tick);
    public SimRandom Random;                    // field on purpose: SimRandom is a mutable struct
    /// <summary>Kept apart from Random, so that a roll for loot never changes how a creature moves.</summary>
    public SimRandom Loot;
    public List<ISimEvent> Events { get; } = [];
    public List<Actors.Actor> Actors { get; } = [];
    public List<Actors.Projectile> Projectiles { get; } = [];
    public List<Actors.Hazard> Hazards { get; } = [];
    public List<Actors.Ring> Rings { get; } = [];
    public List<Actors.Pool> Pools { get; } = [];
    /// <summary>What players have chosen this tick, in order. Cleared when the tick ends.</summary>
    public List<(Actors.Hero Hero, IHeroCommand Command)> Commands { get; } = [];
    /// <summary>Allows for the delay of distant players. Null unless someone has joined over a network.</summary>
    public Net.ILagPolicy? Lag { get; set; }
    /// <summary>True on a joined machine, which shows its own hits early but leaves everything that follows from them to the host.</summary>
    public bool Guessing { get; init; }
    uint _nextId = 1, _nextHit = 1;
    /// <summary>Where new ids start. A joined game counts its own guesses from high up, clear of the host's.</summary>
    public uint FirstId { init => _nextId = value; }
    public EntityId NewId() => new(_nextId++);
    public uint NewHit() => _nextHit++;
    public Actors.Actor? Find(EntityId id)
    {
        foreach (var a in Actors) if (a.Id == id) return a;
        return null;
    }
}
