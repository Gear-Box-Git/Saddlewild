using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>Collision and rays against generated terrain. Keeps recently used chunks. Used from one thread.</summary>
public sealed class VoxelWorld(IWorldGenerator generator, uint seed, float waterLevel, int maxChunks = 768) : IVoxelWorld
{
    const int N = SimConst.ChunkCubes, P = N + 2;
    const float Cs = SimConst.CubeSize, MaxStep = 0.4f;

    sealed class Chunk { public ChunkPos Pos; public long Used; public readonly byte[] Cubes = new byte[P * P * P]; }
    readonly Dictionary<ChunkPos, Chunk> _chunks = [];
    Chunk? _last;
    long _clock;

    public uint Seed => seed;
    public float WaterLevel => waterLevel;
    public IWorldGenerator Generator => generator;

    public Cube At(int x, int y, int z) => (Cube)Raw(x, y, z);

    byte Raw(int x, int y, int z)
    {
        var pos = new ChunkPos(x >> 5, y >> 5, z >> 5);
        var c = _last;
        if (c is null || c.Pos != pos) c = _last = Find(pos);
        return c.Cubes[(x & 31) + 1 + ((z & 31) + 1) * P + ((y & 31) + 1) * P * P];
    }

    Chunk Find(ChunkPos pos)
    {
        if (!_chunks.TryGetValue(pos, out var c))
        {
            if (_chunks.Count >= maxChunks)
            {
                Chunk? oldest = null;
                foreach (var k in _chunks.Values) if (oldest is null || k.Used < oldest.Used) oldest = k;
                c = oldest!; _chunks.Remove(c.Pos);
            }
            else c = new Chunk();
            c.Pos = pos; generator.FillChunk(seed, pos, c.Cubes); _chunks.Add(pos, c);
        }
        c.Used = ++_clock;
        return c;
    }

    /// <summary>The gap kept from walls. Far from the middle of the world numbers are coarser, so the gap has to grow with them.</summary>
    static float SkinAt(in Vector3 p) => MathF.Max(0.001f, MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) * (1f / (1 << 21)));
    static int Cell(float v) => (int)MathF.Floor(v / Cs);

    public bool Overlaps(in Vector3 feet, float halfWidth, float height)
    {
        float skin = SkinAt(feet); int x0 = Cell(feet.X - halfWidth + skin), x1 = Cell(feet.X + halfWidth - skin);
        int y0 = Cell(feet.Y + skin), y1 = Cell(feet.Y + height - skin);
        int z0 = Cell(feet.Z - halfWidth + skin), z1 = Cell(feet.Z + halfWidth - skin);
        for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            if (Cubes.IsSolid(Raw(x, y, z))) return true;
        return false;
    }

    public MoveResult Move(in Vector3 feet, float halfWidth, float height, in Vector3 delta, float stepUp)
    {
        float skin = SkinAt(feet); var p = feet; bool grounded = false, wall = false, ceiling = false; var normal = Vector3.Zero;
        float longest = MathF.Max(MathF.Abs(delta.X), MathF.Max(MathF.Abs(delta.Y), MathF.Abs(delta.Z)));
        int steps = Math.Max(1, (int)MathF.Ceiling(longest / MaxStep));
        var d = delta / steps;
        for (int i = 0; i < steps; i++)
        {
            if (d.X != 0) Slide(ref p, new(d.X, 0, 0), halfWidth, height, stepUp, ref wall, ref normal);
            if (d.Z != 0) Slide(ref p, new(0, 0, d.Z), halfWidth, height, stepUp, ref wall, ref normal);
            if (d.Y != 0)
            {
                var q = p with { Y = p.Y + d.Y };
                if (!Overlaps(q, halfWidth, height)) p = q;
                else if (d.Y < 0) { p.Y = MathF.Min(p.Y, (Cell(q.Y + skin) + 1) * Cs); grounded = true; }
                else { p.Y = MathF.Max(p.Y, Cell(q.Y + height - skin) * Cs - height); ceiling = true; }
            }
        }
        return new(p, grounded, wall, ceiling, normal);
    }

    void Slide(ref Vector3 p, in Vector3 d, float hw, float height, float stepUp, ref bool wall, ref Vector3 normal)
    {
        float skin = SkinAt(p); var q = p + d;
        if (!Overlaps(q, hw, height)) { p = q; return; }
        int baseCell = Cell(p.Y + skin);
        for (int up = 1; up * Cs <= stepUp + skin; up++)
        {
            float y = (baseCell + up) * Cs;
            if (y - p.Y > stepUp + skin) break;
            if (Overlaps(p with { Y = y }, hw, height)) break;              // no headroom
            if (!Overlaps(q with { Y = y }, hw, height)) { p = q with { Y = y }; return; }
        }
        wall = true;
        if (d.X > 0) { p.X = MathF.Max(p.X, Cell(q.X + hw - skin) * Cs - hw); normal = -Vector3.UnitX; }
        else if (d.X < 0) { p.X = MathF.Min(p.X, (Cell(q.X - hw + skin) + 1) * Cs + hw); normal = Vector3.UnitX; }
        else if (d.Z > 0) { p.Z = MathF.Max(p.Z, Cell(q.Z + hw - skin) * Cs - hw); normal = -Vector3.UnitZ; }
        else { p.Z = MathF.Min(p.Z, (Cell(q.Z - hw + skin) + 1) * Cs + hw); normal = Vector3.UnitZ; }
    }

    public bool Raycast(in Vector3 from, in Vector3 dir, float maxDistance, out VoxelHit hit) => Raycast(from, dir, maxDistance, false, out hit);

    /// <param name="throughLeaves">For cameras, which look through tree tops.</param>
    public bool Raycast(in Vector3 from, in Vector3 dir, float maxDistance, bool throughLeaves, out VoxelHit hit)
    {
        hit = default;
        if (dir.LengthSquared() < 1e-12f) return false;
        var u = Vector3.Normalize(dir);
        int x = Cell(from.X), y = Cell(from.Y), z = Cell(from.Z);
        int sx = u.X > 0 ? 1 : -1, sy = u.Y > 0 ? 1 : -1, sz = u.Z > 0 ? 1 : -1;
        float Boundary(float o, float v, int c, int s) => v == 0 ? float.PositiveInfinity : ((c + (s > 0 ? 1 : 0)) * Cs - o) / v;
        float tx = Boundary(from.X, u.X, x, sx), ty = Boundary(from.Y, u.Y, y, sy), tz = Boundary(from.Z, u.Z, z, sz);
        float dx = u.X == 0 ? float.PositiveInfinity : Cs / MathF.Abs(u.X), dy = u.Y == 0 ? float.PositiveInfinity : Cs / MathF.Abs(u.Y), dz = u.Z == 0 ? float.PositiveInfinity : Cs / MathF.Abs(u.Z);
        float t = 0; var n = Vector3.Zero;
        while (t <= maxDistance)
        {
            byte c = Raw(x, y, z);
            if (Cubes.IsSolid(c) && !(throughLeaves && Cubes.IsLeaf(c))) { hit = new(from + u * t, n, t, (Cube)c); return true; }
            if (tx <= ty && tx <= tz) { t = tx; tx += dx; x += sx; n = new(-sx, 0, 0); }
            else if (ty <= tz) { t = ty; ty += dy; y += sy; n = new(0, -sy, 0); }
            else { t = tz; tz += dz; z += sz; n = new(0, 0, -sz); }
        }
        return false;
    }

    /// <summary>Height in metres of the ground surface, ignoring trees.</summary>
    public float GroundAt(float x, float z) => (generator.SurfaceCube(seed, Cell(x), Cell(z)) + 1) * Cs;

    readonly Dictionary<(float, float), Vector3> _standing = [];
    /// <summary>Room for a person to stand, at this spot or on whatever lies there: ground that slopes or carries a ledge would hold their feet inside it.
    /// Remembered, so ask only about fixed spots, such as campfires and where people live.</summary>
    public Vector3 StandingAt(float x, float z)
    {
        if (_standing.TryGetValue((x, z), out var at)) return at;
        for (int k = 0; k < 97; k++)
        {   // here, or as near as there is room
            float off = (k + 15) / 16 * 0.75f; var (dx, dz) = k == 0 ? (0, 0) : MathF.SinCos(k * MathF.Tau / 16); at = new(x + dx * off, 0, z + dz * off); at.Y = GroundAt(at.X, at.Z) + 0.01f;
            for (int up = 0; up < 8; up++, at.Y += Cs) if (!Overlaps(at, 0.35f, 1.7f)) return _standing[(x, z)] = at;
        }
        return _standing[(x, z)] = new(x, GroundAt(x, z) + 0.01f, z);
    }
}
