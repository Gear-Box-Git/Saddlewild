using System.Numerics;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>What the map says of a region.</summary>
public sealed record RegionFace(Region Region, Vector2 Middle, int From, int To, Mounts.MountKind Bring);

/// <summary>The whole Reach as a small model for the map: the real land of this seed in cells of 14 m, cut out along the coast, with its hills drawn taller.
/// Lengths are in cells, the middle of the world is at (0, 0), and the water lies at height 0. Pure, so it can be built on any thread.</summary>
public sealed class Miniature
{
    public const int Across = 280; public const float Cell = 14, Taller = 2.3f;
    public readonly record struct Tree(Vector3 At, Cube Kind, float Size, float Turn);

    public uint Seed { get; }
    /// <summary>Height of each cell in half steps, or Nothing where the model ends.</summary>
    readonly short[] _top = new short[Across * Across]; readonly byte[] _kind = new byte[Across * Across];
    public const short Nothing = short.MinValue;
    public IReadOnlyList<Tree> Trees { get; }

    public Miniature(ReachGenerator reach, uint seed)
    {
        Seed = seed; var l = reach.Layout(seed); const int per = (int)(Cell / SimConst.CubeSize);
        Parallel.For(0, Across, z =>
        {
            for (int x = 0; x < Across; x++)
            {
                int cx = (x - Across / 2) * per + per / 2, cz = (z - Across / 2) * per + per / 2; var (h, top) = ReachGenerator.Look(l, cx, cz); int i = x + z * Across;
                bool wet = h <= ReachGenerator.WaterCube; _kind[i] = (byte)(wet ? Cube.Water : top);
                _top[i] = (short)(wet ? 0 : Math.Max(1, MathF.Round((h - ReachGenerator.WaterCube) * SimConst.CubeSize * Taller / Cell * 2)));
            }
        });
        Cut(seed); Trees = Plant(l, seed);
    }

    /// <summary>Takes the open sea away. The Belltide stays, as a bay with an edge of its own.</summary>
    void Cut(uint seed)
    {
        // Of the Far Reach only the first shore is on any map; the rest has no edge to draw.
        for (int z = 0; z < Across; z++) for (int x = 0; x < Across; x++) if (FarLand.Holds((x - Across / 2) * Cell)) { float a = ((x - Across / 2) * Cell - 1690) / 150, b = ((z - Across / 2) * Cell - 60) / 210; if (a * a + b * b + (Noise.At(x, z, 9, seed + 73) - 0.5f) * 0.5f > 1) _top[x + z * Across] = Nothing; }
        var todo = new Stack<int>(); var sea = new bool[Across * Across];
        bool Bay(int x, int z) { float a = ((x - Across / 2) * Cell - 545) / 700, b = ((z - Across / 2) * Cell - 1010) / 480; return a * a + b * b + (Noise.At(x, z, 9, seed + 71) - 0.5f) * 0.16f < 1; }
        void Try(int x, int z) { if ((uint)x >= Across || (uint)z >= Across) return; int i = x + z * Across; if (sea[i] || _top[i] != Nothing && _kind[i] != (byte)Cube.Water || Bay(x, z)) return; sea[i] = true; todo.Push(i); }
        for (int i = 0; i < Across; i++) { Try(i, 0); Try(i, Across - 1); Try(0, i); Try(Across - 1, i); }
        while (todo.TryPop(out int i)) { int x = i % Across, z = i / Across; Try(x - 1, z); Try(x + 1, z); Try(x, z - 1); Try(x, z + 1); }
        for (int i = 0; i < sea.Length; i++) if (sea[i]) _top[i] = Nothing;
        // Only what hangs together with the middle stays, so that no crumbs float beside it.
        var keep = new bool[Across * Across]; void Hold(int x, int z) { if ((uint)x >= Across || (uint)z >= Across) return; int i = x + z * Across; if (keep[i] || _top[i] == Nothing) return; keep[i] = true; todo.Push(i); }
        Hold(Across / 2, Across / 2); Hold(Index(1670), Index(60)); while (todo.TryPop(out int i)) { int x = i % Across, z = i / Across; Hold(x - 1, z); Hold(x + 1, z); Hold(x, z - 1); Hold(x, z + 1); }
        for (int i = 0; i < keep.Length; i++) if (!keep[i]) _top[i] = Nothing;
    }

    /// <summary>One small tree stands for a clump of real ones, so woods on the map are woods in the world.</summary>
    List<Tree> Plant(ReachLayout l, uint seed)
    {
        const int block = 8, looks = 9; float metres = block * ReachGenerator.PlantingGrid * SimConst.CubeSize; int half = (int)(Across * Cell / 2 / metres); var rows = new List<Tree>[half * 2];
        Parallel.For(-half, half, bz =>
        {
            var row = rows[bz + half] = []; Span<int> counts = stackalloc int[256];
            for (int bx = -half; bx < half; bx++)
            {
                counts.Clear(); int all = 0; Cube kind = 0; uint dice = Noise.Hash(bx, bz, seed + 72);
                for (int k = 0; k < looks; k++) if (ReachGenerator.TreeIn(l, bx * block + k % 3 * 3 + 1, bz * block + k / 3 * 3 + 1) is { } t) { all++; if (++counts[(int)t] > counts[(int)kind]) kind = t; }
                if (all < 2 || all == 2 && dice % 3 != 0) continue;
                float x = (bx + 0.2f + (dice >> 4 & 63) / 105f) * metres, z = (bz + 0.2f + (dice >> 10 & 63) / 105f) * metres; if (At(x, z) is not { } at || KindAt(x, z) == Cube.Water) continue;
                row.Add(new(at, kind, 0.8f + (dice >> 16 & 31) / 70f, (dice >> 22 & 3) * MathF.PI / 2));
            }
        });
        return [.. rows.SelectMany(r => r)];
    }

    static readonly Region[] Lands = Enum.GetValues<Region>();
    /// <summary>The mount that helps most in a region.</summary>
    public static Mounts.MountKind Bring(Region r) => r switch { Region.Whitehorn => Mounts.MountKind.Cragram, Region.BelltideSea => Mounts.MountKind.Pondback, Region.Fernreach or Region.CopperholdKeep => Mounts.MountKind.Hushwing, _ => Mounts.MountKind.Emberjack };
    /// <summary>Every region that has places, with its middle in metres and its levels.</summary>
    /// <summary>The levels each region is made for. A place at its edge may lie a level outside them.</summary>
    static (int From, int To)? Meant(Region r) => r switch { Region.MarrowFord => (1, 8), Region.Fernreach => (8, 12), Region.Rustlands => (10, 15), Region.BelltideSea => (12, 18), Region.Whitehorn => (14, 20), Region.CopperholdKeep => (18, 20), _ => null };
    public static IReadOnlyList<RegionFace> Regions(IReadOnlyList<LocationDef> places) => [.. Lands.Select(r => (r, At: places.Where(p => p.Region == r).ToList())).Where(p => p.At.Count > 0)
        .Select(p => new RegionFace(p.r, new((p.At.Min(l => l.Centre.X) + p.At.Max(l => l.Centre.X)) / 2, (p.At.Min(l => l.Centre.Y) + p.At.Max(l => l.Centre.Y)) / 2), Meant(p.r)?.From ?? p.At.Min(l => l.MinLevel), Meant(p.r)?.To ?? p.At.Max(l => l.MaxLevel), Bring(p.r)))];

    /// <summary>In half cells; Nothing outside.</summary>
    public short Top(int x, int z) => (uint)x < Across && (uint)z < Across ? _top[x + z * Across] : Nothing;
    public Cube Kind(int x, int z) => (Cube)_kind[x + z * Across];
    static int Index(float metres) => Noise.Floor(metres / Cell) + Across / 2;
    public Cube? KindAt(float x, float z) => Top(Index(x), Index(z)) == Nothing ? null : Kind(Index(x), Index(z));
    /// <summary>Where a spot in the world, in metres, lies on the model; null where the model has no land or water.</summary>
    public Vector3? At(float x, float z) => Top(Index(x), Index(z)) is var t && t == Nothing ? null : new(x / Cell, t / 2f, z / Cell);
}
