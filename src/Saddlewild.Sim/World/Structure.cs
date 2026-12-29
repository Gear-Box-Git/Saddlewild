using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>A building or landmark made of simple solids, laid over the land in order. Positions are world cubes; the far side is not included.</summary>
sealed partial class Structure
{
    public enum Shape : byte { Box, Spire, GableX, GableZ, Crumble, Disc }
    readonly record struct Piece(Shape Shape, Cube Cube, int X0, int Y0, int Z0, int X1, int Y1, int Z1);

    readonly List<Piece> _pieces = []; readonly int _x, _y, _z; int _x0 = int.MaxValue, _z0 = int.MaxValue, _x1 = int.MinValue, _z1 = int.MinValue; SimRandom _r;
    public int Top { get; private set; } = int.MinValue;
    public int Bottom { get; private set; } = int.MaxValue;
    Structure(int x, int y, int z, ulong seed) { (_x, _y, _z) = (x, y, z); _r = new(seed); }

    public bool Touches(int x0, int z0, int x1, int z1) => _x0 < x1 && _x1 > x0 && _z0 < z1 && _z1 > z0;

    void Add(Shape s, Cube c, int x0, int y0, int z0, int x1, int y1, int z1)
    {
        var p = new Piece(s, c, _x + x0, _y + y0, _z + z0, _x + x1, _y + y1, _z + z1); _pieces.Add(p);
        _x0 = Math.Min(_x0, p.X0); _z0 = Math.Min(_z0, p.Z0); _x1 = Math.Max(_x1, p.X1); _z1 = Math.Max(_z1, p.Z1); Top = Math.Max(Top, p.Y1); Bottom = Math.Min(Bottom, p.Y0);
    }
    void Box(Cube c, int x0, int y0, int z0, int x1, int y1, int z1) => Add(Shape.Box, c, x0, y0, z0, x1, y1, z1);

    public void Fill(Span<byte> cubes, int ox, int oy, int oz, int detail)
    {
        const int P = SimConst.ChunkCubes + 2; int size = 1 << detail, mid = size >> 1;
        foreach (var p in _pieces)
        {
            // Cells whose middle lies inside the solid's bounds.
            int x0 = Math.Max(0, Up(p.X0 - ox - mid, size)), x1 = Math.Min(P, Up(p.X1 - ox - mid, size)), y0 = Math.Max(0, Up(p.Y0 - oy - mid, size)), y1 = Math.Min(P, Up(p.Y1 - oy - mid, size)), z0 = Math.Max(0, Up(p.Z0 - oz - mid, size)), z1 = Math.Min(P, Up(p.Z1 - oz - mid, size));
            if (p.Cube == Cube.Air && detail > 1) continue;
            for (int y = y0; y < y1; y++) for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++)
                if (p.Shape == Shape.Box || Within(p, x * size + mid + ox, y * size + mid + oy, z * size + mid + oz)) cubes[x + z * P + y * P * P] = (byte)p.Cube;
        }
    }
    static int Up(int a, int b) => -Noise.FloorDiv(-a, b);

    static bool Within(in Piece p, int x, int y, int z)
    {
        int up = y - p.Y0, tall = p.Y1 - p.Y0, ax = Math.Min(x - p.X0, p.X1 - 1 - x), az = Math.Min(z - p.Z0, p.Z1 - 1 - z);
        switch (p.Shape)
        {
            case Shape.Spire: { int step = up / 2 * 2, half = Math.Min(p.X1 - p.X0, p.Z1 - p.Z0) / 2; return Math.Min(ax, az) * tall >= step * half; }
            case Shape.GableX: return az * tall >= up * ((p.Z1 - p.Z0) / 2);
            case Shape.GableZ: return ax * tall >= up * ((p.X1 - p.X0) / 2);
            case Shape.Crumble: return up < tall * (0.35f + 0.65f * Noise.At(x, z, 5, 77));
            case Shape.Disc: { int w = p.X1 - p.X0, dx = 2 * x + 1 - p.X0 - p.X1, dz = 2 * z + 1 - p.Z0 - p.Z1; return dx * dx + dz * dz <= w * w; }
            default: return true;
        }
    }

    // ---- what stands at each kind of place ----

    public static Structure[] Build(ReachLayout land)
    {
        var all = new List<Structure>();
        for (int i = 0; i < land.Plan.Locations.Count; i++)
        {
            var l = land.Plan.Locations[i]; var pad = land.Pads[i]; var s = new Structure((int)pad.X, Noise.Floor(pad.Height) + 1, (int)pad.Z, land.Seed * 131ul + (ulong)i);
            string id = l.Id.Value["location.".Length..];
            switch (id)
            {
                case "marrow_ford": s.MarrowFord(); break;
                case "snapper_hollow": s.SnapperHollow(); break;
                case "copperhold_keep": s.Keep(); break;
                case "clover_rest": break;                                   // the campfire is all it needs
                case "old_mill": s.Mill(); break;
                case "fallen_giant": s.Box(Cube.Wood, -26, 0, 5, 22, 7, 13); s.Box(Cube.Moss, -20, 7, 6, 12, 8, 12); s.Box(Cube.Wood, 22, -1, 2, 28, 11, 16); s.Box(Cube.Air, -26, 2, 7, 18, 5, 11); break;
                case "echo_arch": s.Box(Cube.Rust, -20, -3, -4, -11, 24, 5); s.Box(Cube.Rust, 12, -3, -4, 21, 22, 5); s.Box(Cube.Rust, -20, 21, -4, 21, 30, 5); s.Box(Cube.Rust, -14, 30, -2, 12, 33, 3); break;
                case "last_lantern": s.LastLantern(); break;
                case "frozen_belfry": s.FrozenBelfry(); break;
                case "antler_hall": s.AntlerHall(); break;
                case "pale_crown": s.PaleCrown(land); break;
                case "frostmoss_ledge": s.FrostmossLedge(); break;
                case "ram_stair": s.RamStair(); break;
                case "ogres_larder": s.OgresLarder(); break;
                case "snowblind_camp": s.SnowblindCamp(land); break;
                case "icefall": s.Icefall(); break;
                case "wolf_cairn": s.WolfCairn(); break;
                case "archers_notch": s.ArchersNotch(); break;
                case "avalanche_run": s.AvalancheRun(); break;
                case "mushroom_ring": for (int k = 0; k < 8; k++) { var (x, z) = Round(k, 8, 15); int t = 5 + s._r.Range(0, 5); s.Box(Cube.Masonry, x - 1, 0, z - 1, x + 1, t, z + 1); s.Add(Shape.Disc, Cube.RoofOrange, x - 4, t, z - 4, x + 4, t + 2, z + 4); s.Add(Shape.Disc, Cube.RoofOrange, x - 2, t + 2, z - 2, x + 2, t + 3, z + 2); } break;
                default:
                    switch (l.Kind)
                    {
                        case LocationKind.Camp: s.Camp(land); break;
                        case LocationKind.Dungeon when id == "long_vesper": s.Ship(38); s.Gate(26); break;
                        case LocationKind.Dungeon: s.Gate(0); break;
                        case LocationKind.Shrine: s.Belfry(); break;
                        case LocationKind.Den: s.Hollow(l.Region switch { Content.Region.Rustlands => Cube.Rust, Content.Region.Fernreach => Cube.Moss, _ => Cube.Stone }); break;
                        case LocationKind.Wreck: s.Ship(28); break;
                        case LocationKind.Ruin: s.Ruin(); break;
                        case LocationKind.RaceStart: s.Banners(); break;
                        default: s.Stones(); break;
                    }
                    break;
            }
            if (s._pieces.Count > 0) all.Add(s);
        }
        return [.. all];
    }

    static readonly (float, float)[] Turn16 = [(1, 0), (.92f, .38f), (.71f, .71f), (.38f, .92f), (0, 1), (-.38f, .92f), (-.71f, .71f), (-.92f, .38f), (-1, 0), (-.92f, -.38f), (-.71f, -.71f), (-.38f, -.92f), (0, -1), (.38f, -.92f), (.71f, -.71f), (.92f, -.38f)];
    static (int, int) Round(int k, int of, float radius) { var (a, b) = Turn16[k * 16 / of % 16]; return (Noise.Floor(a * radius + 0.5f), Noise.Floor(b * radius + 0.5f)); }

    void Keep()
    {
        const int W = 62; // half the width of the walls, 31 m
        Box(Cube.Masonry, -W, -10, -W, W, 34, W); Box(Cube.Air, -W + 6, 0, -W + 6, W - 6, 34, W - 6); Box(Cube.Path, -W + 6, -1, -W + 6, W - 6, 0, W - 6);
        for (int k = -W; k < W; k += 6) { Box(Cube.Masonry, k, 34, -W, k + 3, 37, -W + 2); Box(Cube.Masonry, k, 34, W - 2, k + 3, 37, W); Box(Cube.Masonry, -W, 34, k, -W + 2, 37, k + 3); Box(Cube.Masonry, W - 2, 34, k, W, 37, k + 3); }
        void Tower(int x, int z, int half, int tall, int roof)
        {
            Box(Cube.Masonry, x - half, -10, z - half, x + half, tall, z + half); Add(Shape.Spire, Cube.RoofOrange, x - half - 3, tall, z - half - 3, x + half + 3, tall + roof, z + half + 3);
            for (int y = 22; y + 8 < tall; y += 26) { Box(Cube.Glow, x - 2, y, z - half, x + 2, y + 6, z - half + 1); Box(Cube.Glow, x - 2, y, z + half - 1, x + 2, y + 6, z + half); Box(Cube.Glow, x - half, y, z - 2, x - half + 1, y + 6, z + 2); Box(Cube.Glow, x + half - 1, y, z - 2, x + half, y + 6, z + 2); }
        }
        Tower(-W, -W, 12, 62, 26); Tower(-W, W, 12, 62, 26); Tower(W, -W, 12, 70, 26); Tower(W, W, 12, 58, 26);
        // The great hall and the high tower, whose flat shoulder is a place to land.
        Box(Cube.Masonry, -6, 0, -34, 50, 52, 34); for (int k = -30; k < 30; k += 12) Box(Cube.Glow, -6, 26, k, -5, 36, k + 5); for (int k = -6; k < 50; k += 6) { Box(Cube.Masonry, k, 52, -34, k + 3, 55, -32); Box(Cube.Masonry, k, 52, 32, k + 3, 55, 34); }
        Tower(26, 0, 17, 112, 38);
        // The gate looks west, down the road to Marrow Ford.
        Tower(-W, -17, 8, 48, 18); Tower(-W, 17, 8, 48, 18); Box(Cube.Air, -W - 2, 0, -7, -W + 8, 18, 7); Box(Cube.Copper, -W + 3, 14, -7, -W + 4, 18, 7);
        Box(Cube.Copper, -7, 0, -6, -6, 16, 6);
    }

    void Mill()
    {
        for (int y = 0; y < 26; y += 5) Add(Shape.Disc, Cube.Masonry, -9 + y / 7, y == 0 ? -4 : y, 6 + y / 7, 9 - y / 7, y + 5, 24 - y / 7);
        Add(Shape.Spire, Cube.RoofOrange, -8, 28, 7, 8, 40, 23); Box(Cube.Plank, -2, 0, 5, 2, 6, 8); Box(Cube.Wood, -1, 23, 2, 1, 25, 8);
        for (int k = 2; k < 17; k++) { Box(Cube.Wood, k, 23 + k / 2, 2, k + 1, 25 + k / 2, 3); Box(Cube.Thatch, k, 25 + k / 2, 2, k + 1, 28 + k / 2, 3); Box(Cube.Wood, -k - 1, 23 - k / 2, 2, -k, 25 - k / 2, 3); Box(Cube.Thatch, -k - 1, 20 - k / 2, 2, -k, 23 - k / 2, 3); Box(Cube.Wood, -k / 2 - 1, 24 + k, 2, -k / 2 + 1, 25 + k, 3); Box(Cube.Thatch, -k / 2 - 4, 24 + k, 2, -k / 2 - 1, 25 + k, 3); Box(Cube.Wood, k / 2 - 1, 23 - k, 2, k / 2 + 1, 24 - k, 3); Box(Cube.Thatch, k / 2 + 1, 23 - k, 2, k / 2 + 4, 24 - k, 3); }
    }

    void Camp(ReachLayout land)
    {
        for (int k = 0, made = 0; k < 8 && made < 4; k++)
        {
            var (x, z) = Round(k * 3 % 8, 8, 17); if (!land.ClearOfRoads(_x + x, _z + z, 13)) continue; made++;
            bool along = k % 2 == 0; int a = along ? 7 : 5, b = along ? 5 : 7;
            Add(along ? Shape.GableX : Shape.GableZ, made % 2 == 0 ? Cube.Thatch : Cube.RoofTeal, x - a, 0, z - b, x + a, 9, z + b); if (along) Box(Cube.Air, x - a, 0, z - 1, x + a - 2, 4, z + 1); else Box(Cube.Air, x - 1, 0, z - b, x + 1, 4, z + b - 2);
        }
        Box(Cube.Wood, 6, 0, 6, 9, 2, 7); Box(Cube.Wood, 6, 2, -8, 8, 4, -6); Box(Cube.Plank, 8, 0, -8, 11, 3, -5);
    }

    /// <summary>A stone doorway set into a mound: the way into a dungeon.</summary>
    void Gate(int back)
    {
        int z = -12 - back;
        for (int k = 0; k < 5; k++) Add(Shape.Disc, k < 4 ? Cube.Stone : Cube.Moss, -20 + k * 3, k == 0 ? -4 : k * 4, z - 30 + k * 3, 20 - k * 3, k * 4 + 4, z + 10 - k * 3);
        Box(Cube.Masonry, -11, -3, z - 4, 11, 19, z + 11); Box(Cube.Air, -5, 0, z, 5, 12, z + 11); Box(Cube.Copper, -5, 0, z - 1, 5, 12, z); Box(Cube.Masonry, -14, -3, z + 6, -9, 24, z + 12); Box(Cube.Masonry, 9, -3, z + 6, 14, 24, z + 12);
        Box(Cube.Glow, -13, 24, z + 7, -10, 27, z + 11); Box(Cube.Glow, 10, 24, z + 7, 13, 27, z + 11); Box(Cube.Copper, -3, 14, z + 11, 3, 18, z + 12);
    }

    /// <summary>A bell tower open on four sides, its bell hanging still.</summary>
    void Belfry()
    {
        const int z = -15; Box(Cube.Masonry, -9, -4, z - 9, 9, 3, z + 9);
        foreach (var (a, b) in new[] { (-8, -8), (5, -8), (-8, 5), (5, 5) }) Box(Cube.Masonry, a, 3, z + b, a + 3, 26, z + b + 3);
        Box(Cube.Wood, -8, 24, z - 8, 8, 26, z + 8); Box(Cube.Air, -5, 24, z - 5, 5, 25, z + 5); Box(Cube.Copper, -4, 14, z - 4, 4, 17, z + 4); Box(Cube.Copper, -3, 17, z - 3, 3, 21, z + 3); Box(Cube.Wood, -1, 21, z - 1, 1, 25, z + 1);
        Add(Shape.Spire, Cube.RoofTeal, -11, 26, z - 11, 11, 42, z + 11);
    }

    void Hollow(Cube rock)
    {
        for (int k = 0; k < 4; k++) Add(Shape.Disc, k == 3 && rock == Cube.Stone ? Cube.Moss : rock, -14 + k * 3, k == 0 ? -3 : k * 4, -32 + k * 3, 14 - k * 3, k * 4 + 4, -4 - k * 3);
        Box(Cube.Air, -4, 0, -17, 4, 7, -3); for (int k = 0; k < 4; k++) { var (x, z) = Round(k * 2 + 1, 8, 13); if (z > -3) Add(Shape.Disc, rock, x - 2, -2, z - 2, x + 2, 2 + k % 3, z + 2); }
    }

    void Ship(int length)
    {
        int h = length / 2; const int z = 14;
        Box(Cube.Plank, -h, -3, z - 6, h, 7, z + 6); Box(Cube.Air, -h + 2, 3, z - 4, h - 2, 7, z + 4); Box(Cube.Wood, -h, 6, z - 7, h, 8, z - 5); Box(Cube.Plank, h, 0, z - 4, h + 4, 9, z + 4); Box(Cube.Plank, h + 4, 3, z - 2, h + 8, 11, z + 2);
        Box(Cube.Plank, -h, 7, z - 6, -h + 9, 13, z + 6); Box(Cube.Glow, -h, 9, z - 3, -h + 1, 12, z + 3); Box(Cube.Wood, -1, 3, z - 1, 1, 34, z + 1); Box(Cube.Wood, -9, 27, z - 1, 10, 28, z + 1); Box(Cube.Masonry, -7, 14, z, 5, 27, z + 1); Box(Cube.Air, -3, 0, z + 4, 6, 7, z + 7);
    }

    void Ruin()
    {
        Add(Shape.Crumble, Cube.Masonry, -16, -3, -20, 16, 16, -17); Add(Shape.Crumble, Cube.Masonry, -16, -3, -20, -13, 14, 8); Add(Shape.Crumble, Cube.Masonry, 13, -3, -20, 16, 9, 2);
        Box(Cube.Air, -4, 0, -20, 4, 9, -17); Box(Cube.Moss, -12, 0, -14, -8, 1, -9); Add(Shape.Crumble, Cube.Masonry, 6, -2, 9, 10, 18, 13); Box(Cube.Masonry, -9, 0, 10, 0, 3, 13);
    }

    void Banners()
    {
        foreach (int x in new[] { -13, 11 }) { Box(Cube.Wood, x, -2, -1, x + 2, 24, 1); Box(Cube.RoofOrange, x == -13 ? -11 : 6, 14, 0, x == -13 ? -6 : 11, 23, 1); Box(Cube.Masonry, x - 1, -2, -2, x + 3, 2, 2); }
        Box(Cube.RoofTeal, -11, 21, 0, 11, 24, 1);
    }

    void Stones()
    {
        for (int k = 0; k < 8; k++) { if (_r.Range(0, 5) == 0) continue; var (x, z) = Round(k, 8, 16); int t = 7 + _r.Range(0, 8); Box(Cube.Stone, x - 2, -3, z - 2, x + 2, t, z + 2); Box(Cube.Moss, x - 2, t, z - 1, x + 1, t + 1, z + 2); }
        Add(Shape.Disc, Cube.Masonry, -4, -1, -4, 4, 1, 4);
    }
}
