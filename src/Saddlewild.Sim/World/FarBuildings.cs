using Saddlewild.Sim.Content;
namespace Saddlewild.Sim.World;

/// <summary>What stands in the Far Reach: older and larger than anything on the near side. Lengths in cubes from the middle of the place, which always stays free;
/// trails come in along the four sides, so everything large stands on the diagonals or well above a rider's head.</summary>
sealed partial class Structure
{
    internal static Structure[] BuildFar(ReachLayout land, in FarSite site, in ReachLayout.Pad pad)
    {
        var s = new Structure((int)pad.X, Noise.Floor(pad.Height) + 1, (int)pad.Z, Noise.Hash(site.CellX, site.CellZ, land.Seed + 7050)); int look = s._r.Range(0, 3);
        var (rock, trim) = site.Kin switch { Region.Rustlands => (Cube.Rust, Cube.Masonry), Region.Whitehorn => (Cube.Stone, Cube.Ice), Region.Fernreach => (Cube.Stone, Cube.Moss), _ => (Cube.Masonry, Cube.Moss) };
        switch (site.Kind)
        {
            case FarSiteKind.Bell: if (look == 0) s.FarTower(rock, trim); else if (look == 1) s.FarArms(rock, trim); else s.FarFrame(rock, trim); break;
            case FarSiteKind.Echo: s.FarRing(rock, trim); break;
            default: if (look == 0) s.SunkBell(rock, trim); else if (look == 1) s.FarRuin(rock, trim); else s.Hollow(rock == Cube.Rust ? Cube.Rust : Cube.Stone); break;
        }
        return [s];
    }

    /// <summary>The camp where the causeway comes ashore.</summary>
    static Structure BuildLanding(ReachLayout land, in ReachLayout.Pad pad)
    {
        var s = new Structure((int)pad.X, Noise.Floor(pad.Height) + 1, (int)pad.Z, 1);
        foreach (int z in new[] { -9, 9 })
        {   // the two lamps that mark the end of the causeway
            s.Box(Cube.Masonry, -40, -4, z - 3, -34, 3, z + 3); s.Box(Cube.Masonry, -39, 3, z - 2, -35, 20, z + 2); s.Box(Cube.Copper, -40, 20, z - 3, -34, 21, z + 3); s.Box(Cube.Glow, -39, 21, z - 2, -35, 25, z + 2); s.Add(Shape.Spire, Cube.RoofTeal, -41, 25, z - 4, -33, 32, z + 4);
        }
        s.Tent(-14, -24, Cube.RoofTeal, 1); s.Tent(8, -26, Cube.Thatch, 1); s.Tent(-12, 25, Cube.RoofOrange, -1);
        s.Box(Cube.Wood, 22, -2, 20, 24, 30, 22); s.Box(Cube.RoofOrange, 24, 20, 20, 33, 29, 21); s.Box(Cube.Glow, 22, 30, 20, 24, 32, 22);
        s.Box(Cube.Plank, 8, 0, 20, 12, 3, 24); s.Box(Cube.Wood, 9, 3, 21, 12, 5, 24); s.Box(Cube.Plank, 13, 0, 22, 16, 2, 25); s.Box(Cube.Wood, 2, 0, 24, 5, 3, 27);
        return s;
    }
    void Tent(int x, int z, Cube cloth, int door) { Add(Shape.GableZ, cloth, x - 7, 0, z - 6, x + 7, 10, z + 6); Box(Cube.Air, x - 2, 0, door > 0 ? z - 4 : z - 6, x + 2, 5, door > 0 ? z + 6 : z + 4); }

    /// <summary>A bell with its lip at height y.</summary>
    void Bell(int x, int y, int z, int wide)
    {
        int tall = wide * 2; for (int k = 0; k < tall; k += 2) { int r = k == 0 ? wide : k < tall / 2 ? wide - 1 : k < tall - 2 ? wide - 2 : wide - 3; Add(Shape.Disc, Cube.Copper, x - r, y + k, z - r, x + r, y + k + 2, z + r); }
        Add(Shape.Disc, Cube.Air, x - wide + 2, y, z - wide + 2, x + wide - 2, y + tall / 2, z + wide - 2); Box(Cube.Glow, x - 1, y - 1, z - 1, x + 1, y + 2, z + 1); Box(Cube.Wood, x - 1, y + 2, z - 1, x + 1, y + tall / 2, z + 1);
    }
    void Plinth(Cube rock, Cube trim) { Add(Shape.Disc, rock, -22, -2, -22, 22, 0, 22); Add(Shape.Disc, trim, -14, -1, -14, 14, 0, 14); Add(Shape.Disc, rock, -11, -1, -11, 11, 0, 11); }

    void FarTower(Cube rock, Cube trim)
    {
        Plinth(rock, trim);
        foreach (int x in new[] { -17, 12 }) foreach (int z in new[] { -17, 12 }) { Box(rock, x - 1, -4, z - 1, x + 6, 4, z + 6); Box(rock, x, 4, z, x + 5, 44, z + 5); Box(trim, x - 1, 30, z - 1, x + 6, 32, z + 6); }
        Box(rock, -18, 42, -18, 18, 46, 18); Box(Cube.Air, -11, 42, -11, 11, 45, 11); Box(Cube.Wood, -17, 38, -1, 17, 40, 1); Bell(0, 22, 0, 8); Box(Cube.Wood, -1, 37, -1, 1, 45, 1);
        Add(Shape.Spire, Cube.RoofTeal, -20, 46, -20, 20, 74, 20); Box(Cube.Glow, -1, 73, -1, 1, 77, 1);
    }

    void FarArms(Cube rock, Cube trim)
    {
        // Two leaning arms of rock that almost touch, and the bell between them.
        Plinth(rock, trim); int side = _r.Range(0, 2) == 0 ? 1 : -1;
        for (int k = 0; k < 12; k++) { int y = k * 4 - 4, lean = 25 - k * k / 6, half = 5 - k / 4; foreach (int s in new[] { -1, 1 }) { int x = s * lean, z = s * side * lean * 2 / 3; Box(k % 4 == 3 ? trim : rock, x - half, y, z - half, x + half, y + 4, z + half); } }
        Box(Cube.Wood, -8, 41, -1, 8, 43, 1); Box(rock, -8, 40, -5, 8, 45, 5); Bell(0, 21, 0, 9); Box(Cube.Wood, -1, 38, -1, 1, 41, 1);
    }

    void FarFrame(Cube rock, Cube trim)
    {
        // One great post, its beam broken off short, and a circle of lesser stones that once held more.
        Plinth(rock, trim); Box(rock, -19, -4, -19, -11, 6, -11); Box(Cube.Wood, -17, 6, -17, -13, 36, -13); for (int k = 0; k < 9; k++) Box(Cube.Wood, -16 + k * 2, 32, -16 + k * 2, -12 + k * 2, 35, -12 + k * 2); Bell(0, 15, 0, 7); Box(Cube.Wood, -1, 28, -1, 1, 33, 1);
        for (int k = 1; k < 8; k++) if (k != 5) { var (x, z) = Round(k * 2 + 1, 16, 27); int t = 6 + _r.Range(0, 14); Box(rock, x - 2, -4, z - 2, x + 2, t, z + 2); Box(trim, x - 2, t, z - 2, x + 2, t + 1, z + 1); }
    }

    void FarRing(Cube rock, Cube trim)
    {
        Add(Shape.Disc, rock, -34, -1, -34, 34, 0, 34); Add(Shape.Disc, trim, -24, -1, -24, 24, 0, 24); Add(Shape.Disc, rock, -21, -1, -21, 21, 0, 21);
        for (int k = 0; k < 8; k++) { var (x, z) = Round(k * 2 + 1, 16, 48); int t = 20 + _r.Range(0, 22); Add(Shape.Spire, rock, x - 7, -4, z - 7, x + 7, t * 3, z + 7); Box(Cube.Air, x - 7, t, z - 7, x + 7, t * 3, z + 7); if (k % 2 == 0) { Box(trim, x - 3, t, z - 3, x + 3, t + 2, z + 3); Box(Cube.CaveGlow, x - 1, t + 2, z - 1, x + 1, t + 6, z + 1); } }
    }

    /// <summary>A bell as large as a house, fallen and half buried long ago.</summary>
    void SunkBell(Cube rock, Cube trim)
    {
        for (int k = 0; k < 9; k++) { int r = 19 - (k * k) / 6, shift = k / 2; Add(Shape.Disc, k == 1 ? trim : Cube.Copper, -r + shift, k * 3 - 4, -30 - r, r + shift, k * 3 - 1, -30 + r); }
        Box(Cube.Copper, 0, 22, -33, 3, 30, -30); Box(Cube.Copper, 7, 22, -33, 10, 30, -30); Box(Cube.Copper, 0, 28, -33, 10, 31, -30);        // the loop it once hung by
        Box(Cube.Air, -4, 0, -24, 5, 8, -8); Box(Cube.CaveGlow, -1, 0, -26, 1, 2, -24); foreach (var (x, z) in new[] { (-22, -14), (24, -22), (20, 14) }) Add(Shape.Disc, rock, x - 4, -3, z - 4, x + 4, 2 + (x & 3), z + 4);
    }

    void FarRuin(Cube rock, Cube trim)
    {
        Add(Shape.Crumble, rock, -24, -3, -28, 24, 30, -24); Add(Shape.Crumble, rock, -24, -3, -28, -20, 24, -10); Add(Shape.Crumble, rock, 20, -3, -28, 24, 18, -8); Box(Cube.Air, -5, 0, -28, 5, 12, -24); Box(trim, -7, 12, -29, 7, 14, -23);
        foreach (int x in new[] { -14, 11 }) { Box(rock, x, -2, -14, x + 3, 13 + (x & 7), -11); Box(trim, x - 1, 0, -15, x + 4, 1, -10); } Add(Shape.Crumble, rock, 14, -3, 14, 19, 22, 19); Box(rock, -20, 0, 14, -10, 3, 18); Box(Cube.Moss, -16, 0, -22, -10, 1, -17);
    }
}
