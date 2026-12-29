using System.Collections.Concurrent;
using System.Numerics;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>What stands in one square of the Far Reach.</summary>
public enum FarSiteKind : byte { Bell, Hoard, Echo }
/// <summary>The one marked place in a square of the Far Reach, in metres. League tells how far out it is, counting from 1.</summary>
public readonly record struct FarSite(int CellX, int CellZ, FarSiteKind Kind, Vector2 Centre, float FlatRadius, int League, Region Kin);

/// <summary>The land beyond the eastern sea. It has no plan: every square of 400 m makes its own place, trails and buildings from the seed the first time anyone looks,
/// so it goes on for as far as places can be sent to friends. It starts where the Reach has already sunk into open water, so the Reach itself never changes. Lengths in cubes.</summary>
public sealed class FarLand
{
    /// <summary>Where the far side of the sea begins, where the squares begin, how wide they are, and where the land ends again.</summary>
    public const int West = 3100, FirstX = 3400, FirstZ = -280, Cell = 800, End = 61000;
    const int RowZ = FirstZ, Bucket = 100; const float Shore = 3195, RoadReach = 26, MostRise = 58;
    /// <summary>Metres between one league and the next.</summary>
    public const float LeagueMetres = 400;

    sealed class Square(FarSite site, ReachLayout.Pad pad) { public readonly FarSite Site = site; public readonly ReachLayout.Pad Pad = pad; public ReachLayout.Segment[]? Trails; public Structure[]? Buildings; }

    readonly ReachLayout _land; readonly uint _seed; readonly Vector2 _landing; readonly ReachLayout.Pad _landingPad; readonly ReachLayout.Segment[] _causeway;
    readonly ConcurrentDictionary<(int, int), Square> _squares = []; readonly ConcurrentDictionary<(int, int), ReachLayout.Segment[]> _near = [];

    internal FarLand(ReachLayout land, LocationDef landing, ReachLayout.Pad pad) { _land = land; _seed = land.Seed + 7000; _landing = landing.Centre; _landingPad = pad; _causeway = []; }
    internal FarLand(FarLand from, ReachLayout.Segment[] causeway) { (_land, _seed, _landing, _landingPad, _causeway) = (from._land, from._seed, from._landing, from._landingPad, causeway); }

    /// <summary>Whether a place in metres belongs to the Far Reach, its beach and the end of the causeway included.</summary>
    public static bool Holds(float x) => x * 2 >= West;
    /// <summary>Whether a place in metres is still part of the world, with a stretch of open sea all round. Beyond that there is only water, and places can no longer be saved or sent.</summary>
    public static bool InWorld(in Vector3 at) => Holds(at.X) ? at.X < End / 2 + Offing && MathF.Abs(at.Z) < End / 2 + Offing : at.X > -SimConst.WorldMetres / 2 - Offing && MathF.Abs(at.Z) < SimConst.WorldMetres / 2 + Offing;
    const float Offing = 80;
    /// <summary>How far out a place in metres is: 1 at the landing, one more every 400 m.</summary>
    public int League(float x, float z) => 1 + (int)(Vector2.Distance(new(x, z), _landing) / LeagueMetres);
    public static (int X, int Z) CellAt(float x, float z) => (Math.Max(0, Noise.FloorDiv(Noise.Floor(x * 2) - FirstX, Cell)), Noise.FloorDiv(Noise.Floor(z * 2) - RowZ, Cell));
    public FarSite SiteOf(int cellX, int cellZ) => Of(cellX, cellZ).Site;

    /// <summary>The ground before pads and trails, with the share of each kind of country.</summary>
    ReachLayout.Column Bare(float x, float z)
    {
        uint s = _seed; float middle = Noise.At(x, z, 70, _land.Seed + 2), sea = 5 + middle * 4;
        float north = z - _landingPad.Z, bay = Noise.At(x * 0.4f, z, 900, s + 14) * 620 * Noise.Smooth((north < 0 ? -north : north) / 1400);
        float land = Noise.Smooth((x - Shore - bay - (Noise.At(x, z, 160, s + 1) - 0.5f) * 130 - (Noise.At(x, z, 40, s + 2) - 0.5f) * 24) / 80);
        float az = z < 0 ? -z : z; if (x > End - 400) land *= 1 - Noise.Smooth((x - End + 400) / 300); if (az > End - 400) land *= 1 - Noise.Smooth((az - End + 400) / 300);
        if (land <= 0) return new(sea, 0, 0, 0, 0, 0);
        // Broad countries, larger than a square, that run into one another. The landing always lies in green land.
        float warp = (Noise.At(x, z, 170, s + 3) - 0.5f) * 0.10f + (Noise.At(x, z, 46, s + 4) - 0.5f) * 0.03f, one = Noise.At(x, z, 1500, s + 5) + warp, two = Noise.At(x, z, 1300, s + 6) - warp;
        float dx = x - _landingPad.X, dz = z - _landingPad.Z, home = 1 - Noise.Smooth((dx * dx + dz * dz) / (900f * 900f) - 0.15f); one = Noise.Mix(one, 0.5f, home); two = Noise.Mix(two, 0.5f, home);
        float white = Noise.Smooth((two - 0.60f) / 0.09f), rust = Noise.Smooth((0.40f - one) / 0.05f) * (1 - white), fern = Noise.Smooth((one - 0.60f) / 0.05f) * (1 - white);
        float broad = Noise.At(x, z, 260, s + 7), fine = Noise.At(x, z, 24, s + 8), h = 24 + broad * 24 + middle * 7 + fine * 1.6f + fern * (2 + broad * 6);
        if (rust > 0)
        {
            float a = Noise.At(x, z, 230, s + 9) - 0.5f, b = Noise.At(z, x, 150, s + 10) - 0.5f; a = a < 0 ? -a : a; b = b < 0 ? -b : b;
            float gap = Math.Min(a, b * 1.3f), mesa = Noise.Mix(27 + middle * 6, 56 + broad * 22 + middle * 8, Noise.Smooth((gap - 0.035f) / 0.09f)); h = Noise.Mix(h, ReachLayout.Terrace(mesa + fine * 2, 10, 0.88f, 0.28f), rust);
        }
        if (white > 0)
        {
            float ridge = Noise.At(x, z, 200, s + 11) - 0.5f; ridge = ridge < 0 ? -ridge : ridge;
            h = Noise.Mix(h, ReachLayout.Terrace(44 + (0.3f - ridge) * 120 + broad * 34 + middle * 12 + fine * 2, 17, Noise.Smooth((Noise.At(x, z, 160, s + 12) - 0.30f) / 0.22f) * 0.92f, 0.12f), white);
        }
        // Lakes lie in the low country, for whoever brought the turtle.
        float lake = Noise.Smooth((0.30f - Noise.At(x, z, 330, s + 13)) / 0.05f) * (1 - white) * (1 - rust * 0.6f) * (1 - home); if (lake > 0) h = Noise.Mix(h, 11 + middle * 4, lake);
        // Fingers of rock, taller than any tree: the mark of this side of the water.
        h += Finger(x, z) * (1 - lake) * (1 - home * 0.75f);
        return new(Noise.Mix(sea, h, land), fern, rust, white, 0, 0);
    }

    float Finger(float x, float z)
    {
        const int Grid = 96; int cx = Noise.Floor(x / Grid), cz = Noise.Floor(z / Grid); uint dice = Noise.Hash(cx, cz, _seed + 20);
        if (Noise.At(x, z, 420, _seed + 21) < 0.5f || dice % 100 >= 26) return 0;
        float px = (cx + 0.5f) * Grid + (int)(dice >> 8 & 31) - 15.5f, pz = (cz + 0.5f) * Grid + (int)(dice >> 13 & 31) - 15.5f, wide = 9 + (dice >> 18 & 15), dx = x - px, dz = z - pz, d2 = dx * dx + dz * dz; if (d2 > wide * wide * 1.6f) return 0;
        float tall = 34 + (dice >> 22 & 63), frayed = (Noise.At(x, z, 11, _seed + 22) - 0.5f) * 0.55f, d = d2 / (wide * wide) + frayed;
        // Three ledges, each narrower than the one below.
        return tall * (0.40f * Noise.Smooth((1.0f - d) / 0.12f) + 0.34f * Noise.Smooth((0.58f - d) / 0.10f) + 0.26f * Noise.Smooth((0.27f - d) / 0.08f));
    }

    /// <summary>The land with its level places, before trails.</summary>
    internal ReachLayout.Column Natural(float x, float z)
    {
        var c = Bare(x, z); float pad = 0, h = c.Height; Level(_landingPad);
        if (x >= FirstX) Level(Of(Noise.FloorDiv(Noise.Floor(x) - FirstX, Cell), Noise.FloorDiv(Noise.Floor(z) - RowZ, Cell)).Pad);
        return new(h, c.Fern, c.Rust, c.White, 0, pad);
        void Level(in ReachLayout.Pad p)
        {
            float dx = x - p.X, dz = z - p.Z, d2 = dx * dx + dz * dz; if (d2 >= p.Reach2) return;
            float w = 1 - Noise.Smooth((d2 - p.Flat2) / (p.Reach2 - p.Flat2)); h = Noise.Mix(h, p.Height, w); pad = Math.Max(pad, w);
        }
    }

    Square Of(int i, int j) => _squares.TryGetValue((i, j), out var s) ? s : _squares.GetOrAdd((i, j), Make(i, j));
    Square Make(int i, int j)
    {
        uint dice = Noise.Hash(i, j, _seed + 30); float x = FirstX + i * Cell + Cell / 2 + (int)(dice % 201) - 100, z = RowZ + j * Cell + Cell / 2 + (int)((dice >> 9) % 201) - 100;
        if ((i, j) == (0, 0)) (x, z) = (FirstX + 330, RowZ + Cell / 2 - 60);
        int league = League(x / 2, z / 2); uint pick = (dice >> 18) % 100; var kind = (i, j) == (0, 0) || pick < 45 ? FarSiteKind.Bell : pick < 60 && league >= 3 ? FarSiteKind.Echo : FarSiteKind.Hoard;
        float flat = kind == FarSiteKind.Echo ? 60 : 44, reach = flat * 1.45f + 34; var bare = Bare(x, z); float height = Math.Clamp(Tame(x, z), ReachGenerator.WaterCube + 4, 118);
        var kin = bare.White > 0.5f ? Region.Whitehorn : bare.Rust > 0.5f ? Region.Rustlands : bare.Fern > 0.5f ? Region.Fernreach : Region.MarrowFord;
        return new(new(i, j, kind, new(x / 2, z / 2), flat / 2, league, kin), new() { X = x, Z = z, Height = height, Flat2 = flat * flat, Reach2 = reach * reach });
    }
    /// <summary>The height round about, so that no place ends up on top of a finger.</summary>
    float Tame(float x, float z) { float h = float.MaxValue; for (int k = 0; k < 5; k++) h = Math.Min(h, Bare(x + (k == 1 ? 40 : k == 2 ? -40 : 0), z + (k == 3 ? 40 : k == 4 ? -40 : 0)).Height); return h; }

    ReachLayout.Segment[] Trails(Square s)
    {
        if (Volatile.Read(ref s.Trails) is { } made) return made;
        var all = new List<ReachLayout.Segment>(); var (i, j) = (s.Site.CellX, s.Site.CellZ); int id = (int)(Noise.Hash(i, j, 5) >> 4) & ~3;
        Go(0, i + 1, j, FirstX + (i + 1) * Cell, null); Go(1, i, j + 1, null, RowZ + (j + 1) * Cell); Go(2, i, j - 1, null, RowZ + j * Cell);
        if (i > 0) Go(3, i - 1, j, FirstX + i * Cell, null); else if (j == 0) _land.Road(all, id + 3, s.Pad, _landingPad);
        var done = all.ToArray(); Volatile.Write(ref s.Trails, done); return done;

        // Both squares work out the same meeting point on their shared edge.
        void Go(int side, int ni, int nj, float? edgeX, float? edgeZ)
        {
            var o = Of(ni, nj).Pad; float t = edgeX is { } ex ? (ex - s.Pad.X) / (o.X - s.Pad.X) : (edgeZ!.Value - s.Pad.Z) / (o.Z - s.Pad.Z), x = edgeX ?? s.Pad.X + (o.X - s.Pad.X) * t, z = edgeZ ?? s.Pad.Z + (o.Z - s.Pad.Z) * t;
            // Round to whole cubes, so that the order of the sum cannot matter.
            x = Noise.Floor(x + 0.5f); z = Noise.Floor(z + 0.5f); float high = Math.Max(s.Pad.Height, o.Height), low = Math.Min(s.Pad.Height, o.Height), h = Math.Max(Math.Clamp(Bare(x, z).Height, high - MostRise, Math.Max(high - MostRise, low + MostRise)), ReachGenerator.WaterCube - 1);
            _land.Road(all, id + side, s.Pad, new() { X = x, Z = z, Height = h, Flat2 = 36 });
        }
    }

    /// <summary>The trails that can touch a column.</summary>
    internal ReachLayout.Segment[] Near(float x, float z)
    {
        var key = (Noise.Floor(x / Bucket), Noise.Floor(z / Bucket)); if (_near.TryGetValue(key, out var found)) return found;
        float x0 = key.Item1 * Bucket - RoadReach, z0 = key.Item2 * Bucket - RoadReach, x1 = x0 + Bucket + RoadReach * 2, z1 = z0 + Bucket + RoadReach * 2; var all = new List<ReachLayout.Segment>();
        void Take(ReachLayout.Segment[] from) { foreach (var s in from) if (Math.Min(s.Ax, s.Ax + s.Dx) <= x1 && Math.Max(s.Ax, s.Ax + s.Dx) >= x0 && Math.Min(s.Az, s.Az + s.Dz) <= z1 && Math.Max(s.Az, s.Az + s.Dz) >= z0) all.Add(s); }
        Take(_causeway); foreach (var s in Squares(x0, z0, x1, z1)) Take(Trails(s));
        return _near.GetOrAdd(key, [.. all]);
    }
    IEnumerable<Square> Squares(float x0, float z0, float x1, float z1)
    {
        // The first square's western trail reaches out to the landing, so the beach belongs to it.
        int a = Math.Max(0, Noise.FloorDiv(Noise.Floor(x0) - FirstX, Cell)), b = Math.Max(0, Noise.FloorDiv(Noise.Floor(x1) - FirstX, Cell)), c = Noise.FloorDiv(Noise.Floor(z0) - RowZ, Cell), d = Noise.FloorDiv(Noise.Floor(z1) - RowZ, Cell);
        for (int j = c; j <= d; j++) for (int i = a; i <= b; i++) yield return Of(i, j);
    }

    static readonly Structure[] None = [];
    /// <summary>The buildings that may touch an area.</summary>
    internal Structure[] BuildingsNear(int x0, int z0, int x1, int z1)
    {
        if (x1 < FirstX) return None; List<Structure>? all = null; Structure[] one = x0 < FirstX ? [_land.Structures[^1]] : None;      // the landing is the last of the plan's buildings
        foreach (var s in Squares(Math.Max(x0, FirstX), z0, x1, z1))
        {
            var b = Volatile.Read(ref s.Buildings); if (b is null) Volatile.Write(ref s.Buildings, b = Structure.BuildFar(_land, s.Site, s.Pad));
            if (one.Length == 0) one = b; else (all ??= [.. one]).AddRange(b);
        }
        return all?.ToArray() ?? one;
    }

    /// <summary>Points along the trails of one square, for checking that all of them can be walked.</summary>
    public IEnumerable<(int Road, int X, int Z)> TrailCubes(int i, int j) => ReachLayout.CubesOf(Trails(Of(i, j)));
}
