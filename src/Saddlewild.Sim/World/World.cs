using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>Terrain cube. The value picks a colour ramp in the terrain shader; per-cube tint is a hash of position, not stored.</summary>
public enum Cube : byte { Air = 0, Meadow = 1, Soil = 2, Sand = 3, Stone = 4, Autumn = 5, Rust = 6, Snow = 7, Path = 8, Wood = 9, Plank = 10, Thatch = 11, Masonry = 12, Copper = 13, LeafGreen = 14, LeafAutumn = 15, Pine = 16, Moss = 17, Ice = 18,
    /// <summary>Small raised flowers. Drawn, but nothing collides with them.</summary>
    FlowerWhite = 19, FlowerOrange = 20, FlowerViolet = 21,
    RoofTeal = 22, RoofOrange = 23, Glow = 24, PalmLeaf = 25, Plaster = 26, Egg = 27, CaveGlow = 28, Water = 255 }

public static class Cubes { public static bool IsSolid(byte cube) => cube != 0 && cube != (byte)Cube.Water && !IsFlower(cube);
    public static bool IsLeaf(byte cube) => cube is >= (byte)Cube.LeafGreen and <= (byte)Cube.Pine or (byte)Cube.PalmLeaf;
    public static bool IsFlower(byte cube) => cube is >= (byte)Cube.FlowerWhite and <= (byte)Cube.FlowerViolet; }

public readonly record struct ChunkPos(int X, int Y, int Z);

/// <summary>Terrain is a pure function of (seed, position) and is never edited during play, so it is generated on every machine and never sent.
/// Destructible props are entities. Generation must use only + - * / and integer hashing, so results match on every CPU.</summary>
public interface IWorldGenerator
{
    /// <summary>Fills 34*34*34 cubes: the chunk plus a one-cube border. Index = x + z*34 + y*34*34. Thread-safe, allocation-free.</summary>
    void FillChunk(uint seed, ChunkPos pos, Span<byte> cubes);
    /// <summary>Top solid cube, for far terrain and spawn checks.</summary>
    int SurfaceCube(uint seed, int cubeX, int cubeZ);
    /// <summary>Like FillChunk, for drawing: each cell stands for 2^detail cubes a side, and positions count tiles of that size.
    /// The outside border is lowered, so a tile closes its own edges and never shows a gap beside a coarser one.
    /// Returns false when nothing in the tile can be seen.</summary>
    bool FillTile(uint seed, ChunkPos pos, int detail, Span<byte> cubes)
    {
        if (detail != 0) return false;
        FillChunk(seed, pos, cubes); return true;
    }
    /// <summary>How many tiles of this detail, counted up from the bottom of the world, hold anything at this place.</summary>
    int TileLayers(uint seed, int tileX, int tileZ, int detail) => detail == 0 ? 3 : 0;
}

/// <summary>All movement and hit tests go through this. Godot physics is not used for gameplay.</summary>
public interface IVoxelWorld
{
    Cube At(int cubeX, int cubeY, int cubeZ);
    float WaterLevel { get; }
    MoveResult Move(in Vector3 feet, float halfWidth, float height, in Vector3 delta, float stepUp);
    bool Raycast(in Vector3 from, in Vector3 dir, float maxDistance, out VoxelHit hit);
}
public readonly record struct MoveResult(Vector3 Feet, bool Grounded, bool HitWall, bool HitCeiling, Vector3 WallNormal);
public readonly record struct VoxelHit(Vector3 Point, Vector3 Normal, float Distance, Cube Cube);

/// <summary>A named place. Positions of landmarks are fixed; the seed only shapes the terrain between them.</summary>
/// <param name="Isle">Stands in the sea, so no road leads there.</param>
/// <param name="Height">Ground height in metres; 0 takes the height of the land around.</param>
/// <param name="Basin">Radius of a round pool in its middle, knee-deep, for whoever fights there; 0 for none.</param>
/// <param name="Yard">More level ground beside it, if it needs any.</param>
/// <param name="Doors">Where roads arrive, in metres from the centre, for a place with walls round it. Each road takes the door nearest to where it comes from. Without any, roads meet in the middle.</param>
public sealed record LocationDef(ContentId Id, string NameKey, Content.Region Region, LocationKind Kind, Vector2 Centre, float FlatRadius,
    int MinLevel, int MaxLevel, Mounts.MountKind? MountHint, bool Isle = false, float Height = 0, Yard? Yard = null, float Basin = 0, IReadOnlyList<Vector2>? Doors = null) : Content.IContentDef;
/// <summary>A bank of sand just above the water that can be walked from isle to isle. Points in metres; it winds a little between them.</summary>
/// <param name="Width">In metres.</param>
public sealed record SandbarDef(ContentId Id, IReadOnlyList<Vector2> Course, float Width = 9) : Content.IContentDef;
/// <summary>A second level area beside a place, at the same height: the ground under a dungeon. Offset from the centre of the place, in metres.</summary>
public sealed record Yard(Vector2 Offset, float Radius);

/// <summary>A fixed point inside a place where something stands: a campfire, a shop, a chest, a person. Yaw in degrees, 0 facing north.</summary>
/// <param name="To">For a passage: the spot it leads to.</param>
/// <param name="AskKey">For a passage: what the button says it does.</param>
public sealed record SpotDef(ContentId Id, ContentId Location, SpotKind Kind, Vector2 Centre, float Yaw = 0, ContentId? To = null, string? AskKey = null) : Content.IContentDef;
public enum SpotKind : byte { Campfire, Smith, Stable, Inn, Board, Market, Chest, Person, Nest, Passage }
public enum LocationKind : byte { Town, Camp, Dungeon, Landmark, Den, Shrine, Wreck, Ruin, RaceStart }
