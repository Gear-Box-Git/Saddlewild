using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>The first field: rolling meadow, a river and woods. The terrain thread replaces it with the full Reach behind the same interface.
/// Pure and thread-safe. Heights use only arithmetic and integer hashing, so every machine builds the same land.</summary>
public sealed class FieldGenerator : IWorldGenerator
{
    public const int WaterCube = 20;                // water surface height, in cubes
    public const int Border = SimConst.ChunkCubes + 2;
    const int TreeCell = 11, TreeReach = 9;         // cubes

    static uint Hash(int x, int z, uint salt)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)z * 668265263u + salt * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u; h = (h ^ (h >> 16)) * 2654435761u;
            return h ^ (h >> 15);
        }
    }
    static float Unit(int x, int z, uint salt) => (Hash(x, z, salt) >> 8) * (1f / (1 << 24));
    static int Floor(float v) { int i = (int)v; return v < i ? i - 1 : i; }
    static float Smooth(float t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }

    static float Noise(float x, float z, uint salt)
    {
        int xi = Floor(x), zi = Floor(z);
        float fx = Smooth(x - xi), fz = Smooth(z - zi);
        float a = Unit(xi, zi, salt), b = Unit(xi + 1, zi, salt), c = Unit(xi, zi + 1, salt), d = Unit(xi + 1, zi + 1, salt);
        float ab = a + (b - a) * fx, cd = c + (d - c) * fx;
        return ab + (cd - ab) * fz;
    }

    /// <summary>Distance in cubes from the river's middle line.</summary>
    static float RiverDistance(uint seed, int x, int z)
    {
        float mid = 105 + (Noise(z / 150f, 7.5f, seed + 11) - 0.5f) * 170 + (Noise(z / 47f, 3.5f, seed + 12) - 0.5f) * 24;
        float d = x - mid; return d < 0 ? -d : d;
    }

    public int SurfaceCube(uint seed, int x, int z)
    {
        float h = 23 + Noise(x / 210f, z / 210f, seed + 1) * 20 + Noise(x / 70f, z / 70f, seed + 2) * 7 + Noise(x / 24f, z / 24f, seed + 3) * 1.6f;
        // A calm, almost level clearing around the campfire for the first fights.
        float r = (x * (float)x + z * (float)z) / (90f * 90f);
        float calm = 1 - Smooth(r - 0.2f);
        h += (31 - h) * calm * 0.8f;
        float bank = Smooth((RiverDistance(seed, x, z) - 11) / 26f);
        return Floor(12 + (h - 12) * bank);
    }

    static Cube SurfaceKind(int height) => height <= WaterCube ? Cube.Sand : Cube.Meadow;

    /// <summary>The tree rooted in one cell of the planting grid, if it has one.</summary>
    bool Tree(uint seed, int cellX, int cellZ, out int x, out int z, out int ground, out uint dice)
    {
        dice = Hash(cellX, cellZ, seed + 21);
        x = cellX * TreeCell + 2 + (int)(dice % (TreeCell - 4)); z = cellZ * TreeCell + 2 + (int)((dice >> 8) % (TreeCell - 4)); ground = 0;
        float woods = Noise(x / 95f, z / 95f, seed + 22);
        float chance = woods > 0.56f ? 0.62f : woods > 0.47f ? 0.16f : 0.012f;
        float r2 = x * (float)x + z * (float)z;
        if (r2 < 75 * 75) chance = 0;
        if (Unit(cellX, cellZ, seed + 23) >= chance) return false;
        ground = SurfaceCube(seed, x, z);
        return ground > WaterCube + 1;
    }

    public void FillChunk(uint seed, ChunkPos pos, Span<byte> cubes)
    {
        const int P = Border;
        int ox = pos.X * SimConst.ChunkCubes - 1, oy = pos.Y * SimConst.ChunkCubes - 1, oz = pos.Z * SimConst.ChunkCubes - 1;
        cubes.Clear();
        for (int z = 0; z < P; z++)
            for (int x = 0; x < P; x++)
            {
                int wx = ox + x, wz = oz + z, h = SurfaceCube(seed, wx, wz);
                int top = Math.Min(h - oy, P - 1);
                var kind = SurfaceKind(h);
                for (int y = 0; y <= top; y++)
                {
                    int depth = h - (oy + y);
                    cubes[x + z * P + y * P * P] = (byte)(depth == 0 ? kind : depth < 5 ? (kind == Cube.Sand ? Cube.Sand : Cube.Soil) : Cube.Stone);
                }
                int above = h + 1 - oy;
                if (kind == Cube.Meadow && above >= 0 && above < P)
                {
                    uint f = Hash(wx, wz, seed + 31);
                    if (f % 420 == 0) cubes[x + z * P + above * P * P] = (byte)(Cube.FlowerWhite + (byte)((f >> 12) % 3));
                }
            }
        int c0x = FloorDiv(ox - TreeReach, TreeCell), c1x = FloorDiv(ox + P + TreeReach, TreeCell);
        int c0z = FloorDiv(oz - TreeReach, TreeCell), c1z = FloorDiv(oz + P + TreeReach, TreeCell);
        for (int cz = c0z; cz <= c1z; cz++)
            for (int cx = c0x; cx <= c1x; cx++)
                if (Tree(seed, cx, cz, out int tx, out int tz, out int g, out uint dice)) Plant(cubes, seed, tx - ox, g + 1 - oy, tz - oz, dice, ox, oy, oz);
    }

    static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);

    static void Plant(Span<byte> cubes, uint seed, int x, int y, int z, uint dice, int ox, int oy, int oz)
    {
        const int P = Border;
        bool pine = (dice >> 16) % 100 < 34;
        int trunk = pine ? 6 : 8 + (int)((dice >> 20) % 2);
        for (int ty = -2; ty < trunk + 3; ty++)
            for (int a = 0; a < 2; a++)
                for (int b = 0; b < 2; b++) Set(cubes, x + a, y + ty, z + b, Cube.Wood);
        if (pine)
        {
            for (int tier = 0; tier < 4; tier++)
            {
                int radius = 7 - tier * 2 + (tier == 3 ? 1 : 0);
                for (int layer = 0; layer < 3; layer++)
                {
                    int r = Math.Max(1, radius - layer), ly = y + trunk + tier * 3 + layer;
                    if (ly < 0 || ly >= P) continue;
                    for (int dz = -r; dz <= r + 1; dz++)
                        for (int dx = -r; dx <= r + 1; dx++)
                        {
                            float ex = dx - 0.5f, ez = dz - 0.5f;
                            if (ex * ex + ez * ez <= (r + 0.3f) * (r + 0.3f)) Set(cubes, x + dx, ly, z + dz, Cube.Pine);
                        }
                }
            }
            return;
        }
        var leaf = (dice >> 24) % 100 < 36 ? Cube.LeafAutumn : Cube.LeafGreen;
        float rx = 5.6f + (dice >> 28) % 4 * 0.8f, ry = rx * 0.68f, cy = y + trunk + ry - 0.6f;
        for (int ly = Math.Max(0, (int)(cy - ry)); ly <= cy + ry && ly < P; ly++)
            for (int dz = -9; dz <= 9; dz++)
                for (int dx = -9; dx <= 9; dx++)
                {
                    float ex = (dx - 0.5f) / rx, ey = (ly - cy) / ry, ez = (dz - 0.5f) / rx;
                    float d = ex * ex + ey * ey + ez * ez;
                    if (d > 1) continue;
                    if (d > 0.74f && Hash(ox + x + dx, oz + z + dz, seed + (uint)(oy + ly)) % 100 < 26) continue;   // ragged edge
                    Set(cubes, x + dx, ly, z + dz, leaf);
                }
    }
    static void Set(Span<byte> cubes, int x, int y, int z, Cube c)
    {
        const int P = Border;
        if ((uint)x >= P || (uint)y >= P || (uint)z >= P) return;
        ref byte at = ref cubes[x + z * P + y * P * P];
        if (at == 0 || at >= (byte)Cube.FlowerWhite || c == Cube.Wood && at >= (byte)Cube.LeafGreen) at = (byte)c;
    }
}
