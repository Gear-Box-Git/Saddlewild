using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>The Reach: six regions, rivers, roads, woods and the buildings of every place, at full size or in coarser cubes for the distance.
/// Pure and thread-safe. The layout of the last seed is kept; each thread keeps the columns it worked out last, so stacked chunks are cheap.</summary>
public sealed class ReachGenerator(ReachPlan? plan = null) : IWorldGenerator
{
    public const int WaterCube = 20, Border = SimConst.ChunkCubes + 2, CoarsestDetail = 3;
    const int P = Border, TreeCell = 13, TreeReach = 12, TreeTall = 34;
    const float OpenGround = 152;                                       // cubes around the start without trees

    readonly ReachPlan _plan = plan ?? ReachPlan.Default;
    ReachLayout? _layout;

    enum Growth : byte { Round, Autumn, Pine, SnowPine, Palm, Boulder, RedBoulder }
    struct Tree { public int X, Z, Ground, Trunk; public float Wide; public Growth Kind; public uint Dice; }
    sealed class Scratch
    {
        public ReachLayout? For; public int X, Z, Detail, Low, High, Count;
        public readonly short[] Height = new short[P * P]; public readonly byte[] Kind = new byte[P * P], Under = new byte[P * P], Bare = new byte[P * P];
        public Tree[] Trees = new Tree[64];
    }
    [ThreadStatic] static Scratch? _scratch;

    public ReachLayout Layout(uint seed)
    {
        var l = Volatile.Read(ref _layout);
        if (l is null || l.Seed != seed) lock (_plan) { l = _layout; if (l is null || l.Seed != seed) Volatile.Write(ref _layout, l = new(_plan, seed)); }
        return l;
    }

    public int SurfaceCube(uint seed, int x, int z) => Noise.Floor(Layout(seed).At(x, z).Height);

    /// <summary>Height and top cube of one column, for the map. Positions in cubes.</summary>
    internal static (int Height, Cube Top) Look(ReachLayout l, int x, int z) { var c = l.At(x, z); int h = Noise.Floor(c.Height); return (h, Ground(l.Seed, x, z, h, c).Top); }
    /// <summary>The kind of tree in one square of the planting grid, or null. Rocks do not count.</summary>
    internal static Cube? TreeIn(ReachLayout l, int cellX, int cellZ) => Grow(l, cellX, cellZ, out var t) ? t.Kind switch { Growth.Autumn => Cube.LeafAutumn, Growth.Pine => Cube.Pine, Growth.SnowPine => Cube.Snow, Growth.Palm => Cube.PalmLeaf, Growth.Round => Cube.LeafGreen, _ => null } : null;
    internal const int PlantingGrid = TreeCell;

    /// <summary>The region a place in the world belongs to, in metres.</summary>
    public Region RegionAt(uint seed, float x, float z)
    {
        if (FarLand.Holds(x)) return Region.FarReach;
        var keep = new System.Numerics.Vector2(x - 750, z - 50); if (keep.LengthSquared() < 330 * 330) return Region.CopperholdKeep;
        var c = Layout(seed).At(Noise.Floor(x * 2), Noise.Floor(z * 2));
        if (c.White > 0.5f) return Region.Whitehorn; if (c.Rust > 0.5f) return Region.Rustlands; if (c.Fern > 0.5f) return Region.Fernreach;
        float a = (x - 540) / 760, b = (z - 1090) / 680; return a * a + b * b < 1 ? Region.BelltideSea : Region.MarrowFord;
    }

    static (Cube Top, Cube Under) Ground(uint seed, int x, int z, int h, in ReachLayout.Column c)
    {
        float loose = Noise.At(x, z, 9, seed + 61) * 0.7f + Noise.Unit(x, z, seed + 62) * 0.3f - 0.5f;      // frays every edge
        var under = c.Rust > 0.5f ? Cube.Rust : c.White > 0.25f ? Cube.Stone : Cube.Soil;
        if (c.Road >= 1) return (h < WaterCube ? Cube.Stone : Cube.Path, under);
        if (c.Sand == 3 && h < WaterCube) return (Noise.At(x, z, 14, seed + 67) + loose * 0.4f > 0.52f ? Cube.Moss : Cube.Stone, Cube.Stone);
        if (c.Sand > 0 && h < WaterCube + 8 || h <= WaterCube + (loose > 0.12f ? 1 : 0)) return (Cube.Sand, Cube.Sand);
        if (c.Rust + loose * 0.5f > 0.5f) return (Noise.At(x, z, 40, seed + 63) + loose * 0.3f > 0.72f && h < 40 ? Cube.Meadow : Cube.Rust, under);
        if (c.White > 0.05f)
        {
            // Snow lies thinner the lower you are, and even high up the grass shows through in places.
            float cold = Math.Min((h - 50) / 40f, 0.40f) + c.White * 0.55f - 0.5f + (Noise.At(x, z, 26, seed + 64) - 0.5f) * 1.1f + loose * 0.2f;
            if (cold > 0.1f) return (Cube.Snow, under);
        }
        if (c.Fern + loose * 0.4f > 0.5f) return (Noise.At(x, z, 46, seed + 65) + loose * 0.25f > 0.60f ? Cube.Meadow : Cube.Autumn, under);
        return (Cube.Meadow, under);
    }

    // ---- columns and trees of one tile, shared by all its layers ----

    Scratch Columns(ReachLayout l, int tx, int tz, int detail)
    {
        var s = _scratch ??= new(); if (s.For == l && s.X == tx && s.Z == tz && s.Detail == detail) return s;
        (s.For, s.X, s.Z, s.Detail) = (l, tx, tz, detail); int size = 1 << detail, mid = size >> 1; s.Low = int.MaxValue; s.High = int.MinValue;
        for (int z = 0; z < P; z++) for (int x = 0; x < P; x++)
        {
            int wx = (tx * SimConst.ChunkCubes + x - 1) * size + mid, wz = (tz * SimConst.ChunkCubes + z - 1) * size + mid; var c = l.At(wx, wz); int h = Noise.Floor(c.Height), i = x + z * P;
            var (top, under) = Ground(l.Seed, wx, wz, h, c); s.Kind[i] = (byte)top; s.Under[i] = (byte)under; s.Bare[i] = (byte)(c.Road > 0.3f || c.Pad > 0.9f ? 1 : 0);
            int cell = detail == 0 ? h : Noise.FloorDiv(h + 1 + mid, size) - 1; s.Height[i] = (short)cell; s.Low = Math.Min(s.Low, cell); s.High = Math.Max(s.High, cell);
        }
        // Snow cannot lie on a cliff: where a column drops steeply its top is bare rock, and only the ledges stay white.
        int sheer = detail == 0 ? 3 : 2;
        for (int z = 1; z < P - 1; z++) for (int x = 1; x < P - 1; x++)
        {
            int i = x + z * P; if (s.Kind[i] != (byte)Cube.Snow) continue; int h = s.Height[i];
            if (h - Math.Min(Math.Min(s.Height[i - 1], s.Height[i + 1]), Math.Min(s.Height[i - P], s.Height[i + P])) >= sheer) s.Kind[i] = s.Under[i];
        }
        s.Count = 0; int x0 = (tx * SimConst.ChunkCubes - 1) * size, z0 = (tz * SimConst.ChunkCubes - 1) * size, span = P * size;
        for (int cz = Noise.FloorDiv(z0 - TreeReach, TreeCell); cz <= Noise.FloorDiv(z0 + span + TreeReach, TreeCell); cz++)
            for (int cx = Noise.FloorDiv(x0 - TreeReach, TreeCell); cx <= Noise.FloorDiv(x0 + span + TreeReach, TreeCell); cx++)
                if (Grow(l, cx, cz, out var t))
                {
                    if (s.Count == s.Trees.Length) Array.Resize(ref s.Trees, s.Count * 2);
                    s.Trees[s.Count++] = t; s.High = Math.Max(s.High, (t.Ground + TreeTall) / size);
                }
        foreach (var b in Buildings(l, x0, z0, span)) if (b.Touches(x0, z0, x0 + span, z0 + span)) { s.High = Math.Max(s.High, b.Top / size + 1); s.Low = Math.Min(s.Low, b.Bottom / size - 1); }
        return s;
    }

    static Structure[] Buildings(ReachLayout l, int x, int z, int span) => x + span >= FarLand.FirstX && l.Far is { } far ? far.BuildingsNear(x, z, x + span, z + span) : l.Structures;

    /// <summary>The tree rooted in one square of the planting grid, if it has one.</summary>
    static bool Grow(ReachLayout l, int cellX, int cellZ, out Tree t)
    {
        uint seed = l.Seed, dice = Noise.Hash(cellX, cellZ, seed + 21); t = default;
        int x = cellX * TreeCell + 1 + (int)(dice % (TreeCell - 2)), z = cellZ * TreeCell + 1 + (int)((dice >> 8) % (TreeCell - 2));
        float woods = Noise.At(x, z, 95, seed + 22), roll = Noise.Unit(cellX, cellZ, seed + 23); if (roll > 0.75f) return false;
        if (x * (float)x + z * (float)z < OpenGround * OpenGround) return false;
        var c = l.At(x, z); int h = Noise.Floor(c.Height); if (c.Road > 0.25f || c.Pad > 0.9f || c.Sand == 1 || h <= WaterCube + 1) return false;
        float thick = woods > 0.56f ? 0.62f : woods > 0.47f ? 0.18f : 0.02f; uint pick = (dice >> 16) % 100; Growth kind;
        if (c.Rust > 0.5f) { thick = h < 42 ? 0.16f : 0.05f; kind = pick < (h < 42 ? 70 : 25) ? Growth.Palm : Growth.RedBoulder; }
        else if (c.White > 0.4f)
        {
            thick = h > 135 ? 0.03f : thick * 0.7f + 0.05f; kind = pick < 14 || h > 135 ? Growth.Boulder : h > 62 ? Growth.SnowPine : Growth.Pine;
            // Trees do not stand on the lip of a cliff.
            if (l.At(x + 5, z).Height < h - 5 || l.At(x - 5, z).Height < h - 5 || l.At(x, z + 5).Height < h - 5 || l.At(x, z - 5).Height < h - 5) return false;
        }
        else if (c.Fern > 0.5f) { thick = woods > 0.42f ? 0.66f : 0.22f; kind = pick < 62 ? Growth.Autumn : pick < 82 ? Growth.Round : Growth.Pine; }
        else if (h < 34 && x > -200 && z > 1000) { thick = c.Sand == 2 ? 0.14f : 0.24f; kind = pick < (z > 1250 ? 88 : 60) ? Growth.Palm : Growth.Round; }
        else kind = pick < 58 ? Growth.Round : pick < 86 ? Growth.Pine : pick < 98 ? Growth.Autumn : Growth.Boulder;
        if (roll >= thick) return false;
        float wide = (dice >> 28) / 15f;
        t = new() { X = x, Z = z, Ground = h, Kind = kind, Dice = dice };
        (t.Trunk, t.Wide) = kind switch
        {
            Growth.Pine or Growth.SnowPine => (4 + (int)((dice >> 20) % 3), 7 + wide * 2.5f), Growth.Palm => (13 + (int)((dice >> 20) % 6), 8),
            Growth.Boulder or Growth.RedBoulder => (0, 2 + wide * 3), _ => (8 + (int)((dice >> 20) % 4), 6.2f + wide * 4),
        };
        return true;
    }

    // ---- cubes ----

    public void FillChunk(uint seed, ChunkPos pos, Span<byte> cubes) => Fill(seed, pos, 0, false, cubes);
    public bool FillTile(uint seed, ChunkPos pos, int detail, Span<byte> cubes) => Fill(seed, pos, detail, true, cubes);
    public int TileLayers(uint seed, int tileX, int tileZ, int detail) => Math.Max(0, Columns(Layout(seed), tileX, tileZ, detail).High) / SimConst.ChunkCubes + 1;

    bool Fill(uint seed, ChunkPos pos, int detail, bool drawing, Span<byte> cubes)
    {
        var l = Layout(seed); var s = Columns(l, pos.X, pos.Z, detail); int size = 1 << detail, oy = pos.Y * SimConst.ChunkCubes - 1, drop = Math.Max(3, 8 >> detail);
        if (oy > s.High || drawing && oy + P + drop < s.Low) { cubes[..(P * P * P)].Fill(oy > s.High ? (byte)0 : (byte)Cube.Stone); return false; }
        cubes.Clear(); int ox = (pos.X * SimConst.ChunkCubes - 1) * size, oz = (pos.Z * SimConst.ChunkCubes - 1) * size;
        for (int z = 0; z < P; z++) for (int x = 0; x < P; x++)
        {
            int i = x + z * P, h = s.Height[i], cut = drawing && (x == 0 || z == 0 || x == P - 1 || z == P - 1) ? drop : 0; byte top = s.Kind[i], under = s.Under[i];
            int full = Math.Min(h - cut - oy, P - 1), soil = under == (byte)Cube.Rust ? 9999 : under == (byte)Cube.Sand ? 6 : 4;
            for (int y = 0, at = i; y <= full; y++, at += P * P) { int deep = h - oy - y; cubes[at] = deep == 0 ? top : deep * size < soil ? under : (byte)Cube.Stone; }
            int above = h + 1 - oy;
            if (detail == 0 && above >= 0 && above < P && s.Bare[i] == 0 && top is (byte)Cube.Meadow or (byte)Cube.Autumn)
            { uint f = Noise.Hash(ox + x, oz + z, seed + 31); if (above >= 0 && above < P && f % 420 == 0) cubes[i + above * P * P] = (byte)((byte)Cube.FlowerWhite + (f >> 12) % 3); }
        }
        for (int i = 0; i < s.Count; i++) Plant(cubes, seed, s.Trees[i], ox, oy, oz, detail);
        foreach (var b in Buildings(l, ox, oz, P * size)) if (b.Touches(ox, oz, ox + P * size, oz + P * size)) b.Fill(cubes, ox, oy * size, oz, detail);
        return true;
    }

    static void Plant(Span<byte> cubes, uint seed, in Tree t, int ox, int oy, int oz, int detail)
    {
        int size = 1 << detail, mid = size >> 1, bottom = oy * size; if (t.Ground - 4 >= bottom + P * size || t.Ground + TreeTall < bottom) return;
        bool rock = t.Kind is Growth.Boulder or Growth.RedBoulder; int reach = Math.Min(TreeReach, (int)t.Wide + 2);
        if (!rock)
        {
            int thick = t.Kind == Growth.Palm || t.Wide < 7 ? 2 : 3;      // cubes
            for (int y = Math.Max(0, Noise.FloorDiv(t.Ground - 2 - bottom, size)); y < P && y * size + bottom <= t.Ground + t.Trunk + 3; y++)
                for (int z = Noise.FloorDiv(t.Z - oz, size); z <= Noise.FloorDiv(t.Z + (detail == 0 ? thick - 1 : 0) - oz, size); z++)
                    for (int x = Noise.FloorDiv(t.X - ox, size); x <= Noise.FloorDiv(t.X + (detail == 0 ? thick - 1 : 0) - ox, size); x++) Set(cubes, x, y, z, Cube.Wood);
        }
        int x0 = Math.Max(0, Noise.FloorDiv(t.X - reach - ox, size)), x1 = Math.Min(P - 1, Noise.FloorDiv(t.X + reach + 1 - ox, size)), z0 = Math.Max(0, Noise.FloorDiv(t.Z - reach - oz, size)), z1 = Math.Min(P - 1, Noise.FloorDiv(t.Z + reach + 1 - oz, size));
        if (x0 > x1 || z0 > z1) return;
        int first = rock ? -2 : t.Kind is Growth.Pine or Growth.SnowPine ? t.Trunk : t.Kind == Growth.Palm ? t.Trunk - 3 : t.Trunk - 1;
        for (int y = Math.Max(0, Noise.FloorDiv(t.Ground + first - bottom, size)); y < P; y++)
        {
            int up = y * size + mid + bottom - t.Ground; if (up > TreeTall) break;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                var c = Leaf(t, seed, x * size + mid + ox - t.X, up, z * size + mid + oz - t.Z, detail); if (c != Cube.Air) Set(cubes, x, y, z, c);
            }
        }
    }

    static Cube Leaf(in Tree t, uint seed, int dx, int up, int dz, int detail)
    {
        float ex = dx - 0.5f, ez = dz - 0.5f, flat = ex * ex + ez * ez;
        switch (t.Kind)
        {
            case Growth.Pine or Growth.SnowPine:
            {
                int y = up - t.Trunk, tier = y / 4, layer = y % 4; if (y < 0 || tier > 4 || tier == 4 && layer > 0) return Cube.Air;
                float r = t.Wide * (1 - tier * 0.20f) - layer * 0.95f; if (tier == 4) r = 0.8f; else r = Math.Max(r, 0.8f); r += detail * 0.5f;
                if (r < 0.7f || flat > r * r) return Cube.Air;
                return t.Kind == Growth.SnowPine && (detail > 0 ? layer >= 2 : layer == 3 || flat > (r - 1.6f) * (r - 1.6f) && layer > 0) ? Cube.Snow : Cube.Pine;
            }
            case Growth.Palm:
            {
                float a = ex < 0 ? -ex : ex, b = ez < 0 ? -ez : ez, skew = a - b; skew = skew < 0 ? -skew : skew; bool frond = a < 1.2f || b < 1.2f || skew < 1.2f; if (detail > 0) frond |= flat < 34;
                if (!frond || flat > 72) return Cube.Air;
                float droop = t.Trunk + 3 - flat * 0.075f; return up <= droop + detail && up > droop - 1.8f - detail ? Cube.PalmLeaf : Cube.Air;
            }
            case Growth.Boulder or Growth.RedBoulder:
            { float r = t.Wide, u = up / (r * 0.8f); return flat / (r * r) + u * u < 1 ? t.Kind == Growth.Boulder ? Cube.Stone : Cube.Rust : Cube.Air; }
            default:
            {
                // One broad crown with a smaller one leaning out of it.
                float r = t.Wide + detail * 0.5f, tall = r * 0.66f, y = (up - t.Trunk - tall + 0.8f) / tall, d = flat / (r * r) + y * y;
                float lx = ex - ((int)(t.Dice >> 5 & 7) - 3.5f) * 0.9f, lz = ez - ((int)(t.Dice >> 9 & 7) - 3.5f) * 0.9f, r2 = r * 0.62f, y2 = (up - t.Trunk - tall * 1.75f) / (r2 * 0.72f); d = Math.Min(d, (lx * lx + lz * lz) / (r2 * r2) + y2 * y2);
                if (d > 1 || detail == 0 && d > 0.76f && Noise.Hash(t.X + dx, t.Z + dz, seed + (uint)(t.Ground + up)) % 100 < 26) return Cube.Air;
                return t.Kind == Growth.Autumn ? Cube.LeafAutumn : Cube.LeafGreen;
            }
        }
    }

    static void Set(Span<byte> cubes, int x, int y, int z, Cube c)
    {
        if ((uint)x >= P || (uint)y >= P || (uint)z >= P) return;
        ref byte at = ref cubes[x + z * P + y * P * P];
        if (at == 0 || Cubes.IsFlower(at) || c == Cube.Wood && at is (byte)Cube.LeafGreen or (byte)Cube.LeafAutumn or (byte)Cube.Pine or (byte)Cube.PalmLeaf) at = (byte)c;
    }
}
