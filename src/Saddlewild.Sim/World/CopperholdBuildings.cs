using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>Copperhold Keep and the five places round it. The same for every seed, so data/world/copperhold/spots.json can name points in them.
/// Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.
///
/// Three ways lead to the Court of Good Order: the gate and its yard from the west, the sewer along the south wall, the wall-walk along the north.
/// From the court a door leads east to the bell pit and its long ramp down.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InCopperhold(string id)
    {
        switch (id)
        {
            case "copperhold_keep": Keep(); return true;
            case "road_gate": RoadGate(); return true;
            case "sewer_mouth": SewerMouth(); return true;
            case "tollkeepers_house": TollHouse(); return true;
            case "siege_line": SiegeLine(); return true;
            case "watchers_knoll": Knoll(); return true;
            default: return false;
        }
    }

    /// <summary>For places whose ground is not level inside.</summary>
    internal static Func<int, int, int?>? FloorOf(ContentId place) => place.Value == "location.copperhold_keep" ? KeepFloor : null;

    const int WallX = 116, WallZ = 66, WalkUp = 34, SewerDown = 14, PitDown = 24, PitX = 66, PitWide = 46, PitFloor = 39, CourtX = -16, CourtWide = 32;

    /// <summary>How high the floor stands at each cube inside the walls, or null outside them. Creatures, people and chests stand on it.</summary>
    static int? KeepFloor(int x, int z)
    {
        if (x < -WallX || x >= WallX || z < -WallZ || z >= WallZ) return null;
        int dx = 2 * (x - PitX) + 1, dz = 2 * z + 1, d = dx * dx + dz * dz;
        if (d < 4 * PitWide * PitWide)
        {   // the bell pit: a ramp hugs the south wall from the west door down to the east side
            if (z < -6 || z < 0 && x > PitX) return -PitDown;
            int ramp = z < 0 ? 0 : -Math.Clamp((x - (PitX - PitWide) - 4) * PitDown / (2 * PitWide - 12), 0, PitDown); if (d >= 4 * PitFloor * PitFloor) return ramp;
            if (ramp > -PitDown + 5) return -PitDown;                // at its foot the ramp spreads into broad steps, so that nobody has to look for the end of it
            int inside = 1; while (inside < 6 && d < 4 * (PitFloor - inside) * (PitFloor - inside)) inside++; return Math.Max(ramp - inside, -PitDown);
        }
        if (z is >= 49 and < 61) return x >= 108 || x < -28 ? 0 : x >= 20 ? -SewerDown : x >= -8 ? -SewerDown + (20 - x) / 2 : 0;
        if (z is >= -64 and < -52) return x >= 108 || x < -12 ? 0 : x >= 44 ? WalkUp : (x + 12) * WalkUp / 56;
        return 0;
    }

    void Keep()
    {
        void Disc(Cube c, int x, int z, int r, int y0, int y1) => Add(Shape.Disc, c, x - r, y0, z - r, x + r, y1, z + r);
        // The ground, the outer wall with its battlements, and the inner keep as one block of stone to be hollowed out.
        Box(Cube.Masonry, -WallX, -30, -WallZ, WallX, 34, WallZ); Box(Cube.Air, -WallX + 6, 0, -WallZ + 6, -54, 34, WallZ - 6); Box(Cube.Path, -WallX + 6, -1, -WallZ + 6, -54, 0, WallZ - 6);
        Box(Cube.Air, -54, 22, -50, WallX - 4, 34, WallZ - 4);
        for (int k = -WallX; k < WallX; k += 6) { Box(Cube.Masonry, k, 34, -WallZ, k + 3, 37, -WallZ + 2); Box(Cube.Masonry, k, 34, WallZ - 2, k + 3, 37, WallZ); }
        for (int k = -WallZ; k < WallZ; k += 6) { Box(Cube.Masonry, -WallX, 34, k, -WallX + 2, 37, k + 3); Box(Cube.Masonry, WallX - 2, 34, k, WallX, 37, k + 3); Box(Cube.Masonry, -54, 22, k, -52, 25, k + 3); }

        KeepTower(-WallX, -WallZ, 12, 62, 26); KeepTower(-WallX, WallZ, 12, 58, 26); KeepTower(WallX, WallZ, 11, 54, 24); KeepTower(-WallX, -17, 8, 48, 18); KeepTower(-WallX, 17, 8, 48, 18);
        // The gate looks west, down the road to Marrow Ford. Its grating hangs half open.
        Box(Cube.Air, -WallX - 4, 0, -7, -WallX + 8, 18, 7); Box(Cube.Path, -WallX - 10, -1, -7, -WallX + 8, 0, 7); for (int k = -6; k < 7; k += 3) Box(Cube.Copper, -WallX + 3, 11, k, -WallX + 4, 18, k + 1); Box(Cube.Copper, -WallX + 3, 14, -7, -WallX + 4, 15, 7);

        GateYard(); Court(Disc); Pit(Disc); Sewer(); Walk();
    }

    void KeepTower(int x, int z, int half, int tall, int roof)
    {
        Box(Cube.Masonry, x - half, -30, z - half, x + half, tall, z + half); Box(Cube.Copper, x - half - 1, tall - 2, z - half - 1, x + half + 1, tall, z + half + 1); Add(Shape.Spire, Cube.RoofOrange, x - half - 3, tall, z - half - 3, x + half + 3, tall + roof, z + half + 3);
        for (int y = 22; y + 8 < tall; y += 26) { Box(Cube.Glow, x - 2, y, z - half, x + 2, y + 6, z - half + 1); Box(Cube.Glow, x - 2, y, z + half - 1, x + 2, y + 6, z + half); Box(Cube.Glow, x - half, y, z - 2, x - half + 1, y + 6, z + 2); Box(Cube.Glow, x + half - 1, y, z - 2, x + half, y + 6, z + 2); }
    }

    /// <summary>The yard behind the gate: a high tower, a barracks, a cold forge, and carts lined up by size.</summary>
    void GateYard()
    {
        KeepTower(-82, -44, 14, 118, 38); Box(Cube.Wood, -85, 0, -30, -79, 8, -29); Box(Cube.Copper, -84, 0, -30, -80, 7, -29);
        Shell(-104, 40, -62, 58, 14, Cube.RoofOrange, Cube.Plaster, true); Windows(-104, 40, -62, 58, 4); Windows(-104, 40, -62, 58, 10); Door(-104, 40, -62, 58, Way.North, 0);
        for (int k = 0; k < 6; k++) { Box(Cube.Wood, -102 + k * 6, 1, 53, -98 + k * 6, 2, 57); Box(Cube.RoofTeal, -102 + k * 6, 2, 53, -98 + k * 6, 3, 56); }      // six beds, made
        foreach (var (x, z) in new[] { (-100, -22), (-66, -22), (-100, 24), (-66, 24) }) Lamp(x, z);
        for (int k = 0; k < 4; k++) { int t = 2 + k; Box(Cube.Plank, -106 + k * 7, 0, -58, -101 + k * 7, t, -53); Box(Cube.Wood, -106 + k * 7, t, -58, -101 + k * 7, t + 1, -57); }
        Box(Cube.Masonry, -64, 0, -58, -57, 3, -52); Box(Cube.Stone, -62, 3, -57, -58, 4, -53); Crates(-104, 30); Crates(-60, 32);
        // The door to the court, between banners.
        Box(Cube.Air, -56, 0, -7, -44, 16, 7); Box(Cube.Path, -56, -1, -7, -44, 0, 7); foreach (int z in new[] { -16, 10 }) { Box(Cube.RoofTeal, -55, 6, z, -54, 20, z + 6); Box(Cube.Copper, -56, 12, z + 2, -54, 15, z + 4); }
        Box(Cube.Copper, -55, 16, -8, -54, 18, 8);
    }

    /// <summary>Where Castellan Vane receives. Thirty-one lamps burn round the wall, one for each name.</summary>
    void Court(Action<Cube, int, int, int, int, int> disc)
    {
        disc(Cube.Air, CourtX, 0, CourtWide, 0, 34); disc(Cube.Masonry, CourtX, 0, CourtWide, -1, 0); disc(Cube.Copper, CourtX, 0, 22, -1, 0); disc(Cube.Path, CourtX, 0, 21, -1, 0); disc(Cube.Copper, CourtX, 0, 7, -1, 0); disc(Cube.Masonry, CourtX, 0, 6, -1, 0);
        foreach (var (x, z) in CourtPillars) { Box(Cube.Masonry, x - 3, 0, z - 3, x + 3, 2, z + 3); Box(Cube.Plaster, x - 2, 2, z - 2, x + 2, 17, z + 2); Box(Cube.Copper, x - 3, 17, z - 3, x + 3, 19, z + 3); }
        // A lamp every eleven and a half degrees, but none in the four doors: those that would be stand above them.
        for (int k = 0; k < 31; k++)
        {
            var (a, b) = Around(k, 31); int x = CourtX + Noise.Floor(a * 30.5f), z = Noise.Floor(b * 30.5f); bool door = Math.Abs(z) < 9 || Math.Abs(x - CourtX) < 8; int y = door ? 19 : 5;
            Box(Cube.Masonry, x - 1, door ? 17 : 0, z - 1, x + 2, y, z + 2); Box(Cube.Glow, x, y, z, x + 1, y + 1, z + 1);
        }
        // The ways out: south to the sewer, north to the wall-walk, east to the pit.
        Box(Cube.Air, CourtX - 5, 0, 28, CourtX + 5, 13, 52); Box(Cube.Masonry, CourtX - 5, -1, 28, CourtX + 5, 0, 52); Box(Cube.Air, CourtX - 5, 0, -54, CourtX + 5, 13, -28); Box(Cube.Masonry, CourtX - 5, -1, -54, CourtX + 5, 0, -28);
        Box(Cube.Copper, CourtX - 6, 13, 27, CourtX + 6, 15, 30); Box(Cube.Copper, CourtX - 6, 13, -30, CourtX + 6, 15, -27);
        // Orange roofs over the corners of the block.
        Add(Shape.GableX, Cube.RoofOrange, -52, 22, 34, -26, 36, 50); Add(Shape.GableX, Cube.RoofOrange, -52, 22, -50, -26, 36, -34); Add(Shape.Spire, Cube.RoofOrange, 8, 22, 34, 26, 40, 50); Add(Shape.Spire, Cube.RoofOrange, 8, 22, -50, 26, 40, -34);
    }
    internal static readonly (int X, int Z)[] CourtPillars = [(CourtX - 15, -15), (CourtX + 15, -15), (CourtX - 15, 15), (CourtX + 15, 15)];
    /// <summary>A point on the unit circle by turning a little at a time, so that no trigonometry is needed.</summary>
    static (float, float) Around(int k, int of)
    {
        float c = 1 - 19.7392f / of / of, s = 6.28319f / of * (1 - 6.5797f / of / of), x = c, z = s / 2; for (int i = 0; i < k; i++) (x, z) = (x * c - z * s, x * s + z * c); return (x, z);
    }

    void Pit(Action<Cube, int, int, int, int, int> disc)
    {
        disc(Cube.Air, PitX, 0, PitWide, -PitDown, 34); disc(Cube.Stone, PitX, 0, PitWide, -PitDown - 2, -PitDown); disc(Cube.Copper, PitX, 0, 30, -PitDown - 1, -PitDown); disc(Cube.Masonry, PitX, 0, 28, -PitDown - 1, -PitDown); disc(Cube.Copper, PitX, 0, 12, -PitDown - 1, -PitDown); disc(Cube.Stone, PitX, 0, 10, -PitDown - 1, -PitDown);
        // The ramp, a slice for each step, with a kerb of copper on the open side.
        int from = PitX - PitWide; for (int x = from; x < PitX + PitWide; x++) for (int z = -6; z < PitWide; z++)
        {
            int dx = 2 * (x - PitX) + 1, dz = 2 * z + 1, d = dx * dx + dz * dz; if (d >= 4 * PitWide * PitWide || KeepFloor(x, z) is not { } y || y <= -PitDown) continue;
            bool kerb = d < 4 * (PitFloor + 1) * (PitFloor + 1) && d >= 4 * PitFloor * PitFloor; Box(Cube.Masonry, x, -PitDown - 1, z, x + 1, y, z + 1); if (kerb) Box(Cube.Copper, x, y - 1, z, x + 1, y, z + 1);
        }
        Box(Cube.Air, 12, 0, -6, 24, 14, 6); Box(Cube.Masonry, 12, -1, -6, 21, 0, 6); Box(Cube.Copper, 14, 14, -7, 18, 16, 7);
        // Bands of copper, and four great beams that once carried a bell. The chains hang where it tore loose.
        foreach (int y in new[] { -14, 0, 14 }) foreach (var (a, b) in Turn16) { int x = PitX + Noise.Floor(a * 45.2f), z = Noise.Floor(b * 45.2f); if (z < 0 && x > 26) Box(Cube.Copper, x - 2, y, z - 2, x + 2, y + 2, z + 2); }
        Box(Cube.Wood, PitX - 50, 22, -14, PitX + 50, 26, -10); Box(Cube.Wood, PitX - 50, 22, 10, PitX + 50, 26, 14); Box(Cube.Wood, PitX - 14, 26, -48, PitX - 10, 30, 48); Box(Cube.Wood, PitX + 10, 26, -48, PitX + 14, 30, 48);
        foreach (var (x, z, y) in new[] { (PitX - 13, -12, 4), (PitX + 12, -12, -2), (PitX - 13, 12, 8), (PitX + 12, 12, 1) }) for (int k = y; k < 22; k += 2) Box(k % 4 == 0 ? Cube.Copper : Cube.Stone, x, k, z, x + 1 + k / 2 % 2, k + 2, z + 1);
        // Pale light in cracks round the foot of the wall.
        foreach (var (a, b) in Turn16) { int x = PitX + Noise.Floor(a * 44.5f), z = Noise.Floor(b * 44.5f); if (z < -6) { Box(Cube.CaveGlow, x, -PitDown, z, x + 1, -PitDown + 5, z + 1); Box(Cube.CaveGlow, x - 1, -PitDown + 3, z, x + 2, -PitDown + 4, z + 1); } }
    }

    /// <summary>A brick channel open to the sky, with a stream down the middle and planks across it.</summary>
    void Sewer()
    {
        Box(Cube.Air, 20, -SewerDown, 49, 108, 34, 61); Box(Cube.Masonry, 20, -SewerDown - 1, 49, 108, -SewerDown, 61); Box(Cube.Moss, 20, -SewerDown - 1, 52, 108, -SewerDown, 58); Box(Cube.Ice, 20, -SewerDown - 1, 53, 108, -SewerDown, 57);
        for (int x = -28; x < 20; x++) { int y = KeepFloor(x, 50) ?? 0; Box(Cube.Air, x, y, 49, x + 1, 34, 61); Box(Cube.Masonry, x, -SewerDown - 1, 49, x + 1, y, 61); }
        for (int x = 30; x < 104; x += 14) { Box(Cube.Copper, x, 4, 49, x + 1, 6, 61); Box(Cube.Moss, x + 5, -SewerDown, 60, x + 9, -SewerDown + 3, 61); Box(Cube.CaveGlow, x + 3, -SewerDown + 5, 49, x + 4, -SewerDown + 7, 50); }
        Box(Cube.Plank, 60, -SewerDown, 59, 64, -SewerDown + 2, 61); Box(Cube.Plank, 34, -SewerDown, 49, 37, -SewerDown + 3, 52); Box(Cube.Air, 104, -SewerDown, 52, 108, -SewerDown + 8, 58); Box(Cube.Copper, 107, -SewerDown, 52, 108, -SewerDown + 8, 53); Box(Cube.Copper, 107, -SewerDown, 57, 108, -SewerDown + 8, 58);
    }

    /// <summary>The wall-walk: level from the winch, then a long stair down to the court. A low wall keeps you from the pit, unless you want it.</summary>
    void Walk()
    {
        Box(Cube.Masonry, 44, 22, -64, 110, 34, -50); Box(Cube.Air, 44, 34, -64, 110, 40, -50); Box(Cube.Plank, 44, 33, -60, 110, 34, -56); for (int k = 46; k < 108; k += 6) Box(Cube.Masonry, k, 34, -52, k + 4, 36, -50);
        for (int x = -28; x < 44; x++) { int y = KeepFloor(x, -56) ?? 0; Box(Cube.Air, x, y, -64, x + 1, 40, -52); Box(x % 8 == 0 ? Cube.Copper : Cube.Masonry, x, -2, -64, x + 1, y, -52); }
        // The winch: a frame of beams and a basket.
        Box(Cube.Wood, 104, 34, -64, 106, 48, -62); Box(Cube.Wood, 104, 34, -54, 106, 48, -52); Box(Cube.Wood, 103, 48, -66, 107, 50, -50); Add(Shape.Spire, Cube.RoofOrange, 97, 50, -69, 113, 60, -47); Box(Cube.Plank, 107, 34, -61, 110, 36, -56);
        foreach (int x in new[] { 58, 84 }) { Box(Cube.Wood, x, 34, -64, x + 1, 42, -63); Box(Cube.RoofTeal, x + 1, 37, -64, x + 5, 42, -63); }
    }

    // ---- round the keep ----

    /// <summary>The old toll gate: two towers, one of them fallen, and a bar nobody lifts.</summary>
    void RoadGate()
    {
        KeepTower(0, -19, 6, 30, 12); Add(Shape.Crumble, Cube.Masonry, -6, -4, 13, 6, 17, 25); Box(Cube.Masonry, -9, 0, 26, -4, 3, 31); Box(Cube.Masonry, 5, 0, 27, 9, 2, 30);
        Box(Cube.Wood, -1, 0, -12, 1, 7, -10); Box(Cube.RoofOrange, -1, 6, -10, 0, 8, -4); Box(Cube.Plaster, -1, 6, -4, 0, 8, 0); Box(Cube.Copper, -8, 0, -12, -5, 5, -11);
    }

    /// <summary>A brick outfall under the hill, with a way in for anyone who does not mind the smell.</summary>
    void SewerMouth()
    {
        for (int k = 0; k < 3; k++) Add(Shape.Disc, k < 2 ? Cube.Stone : Cube.Meadow, -18 + k * 3, k == 0 ? -4 : k * 4, -40 + k * 3, 18 - k * 3, k * 4 + 5, -8 - k * 3);
        Box(Cube.Masonry, -9, -3, -20, 9, 12, -8); Box(Cube.Air, -5, 0, -18, 5, 8, -8); Box(Cube.Copper, -5, 0, -19, 5, 8, -18); Box(Cube.Moss, -9, 12, -20, 9, 13, -9);
        Box(Cube.Ice, -2, -1, -18, 2, 0, 14); Box(Cube.Sand, -4, -1, -8, -2, 0, 14); Box(Cube.Sand, 2, -1, -8, 4, 0, 14); Box(Cube.CaveGlow, -7, 6, -8, -6, 8, -7); Box(Cube.CaveGlow, 6, 6, -8, 7, 8, -7); Crates(9, 2);
    }

    /// <summary>A tall narrow house with a counting window, its garden kept, its bell taken down.</summary>
    void TollHouse()
    {
        House(-14, -12, 16, 14, 12, Cube.RoofOrange, Cube.Plaster, true, Way.South); Garden(14, -14, 7, 6); Lamp(-3, 4); Lamp(10, 6); Haystack(18, 12); Crates(-22, 6);
        Box(Cube.Wood, -20, 0, 14, -19, 9, 15); Box(Cube.Wood, -12, 0, 14, -11, 9, 15); Box(Cube.Wood, -21, 9, 14, -10, 10, 15); Box(Cube.RoofTeal, -21, 10, 13, -10, 11, 16);       // the empty frame
        Orchard((-24, -26), (22, -28));
    }

    /// <summary>Where the lower town stood. Thirty-one stones, in rows, all swept.</summary>
    void SiegeLine()
    {
        int n = 0; for (int row = 0; row < 4; row++) for (int k = 0; k < 8 && n < 31; k++, n++) { int x = -21 + k * 6, z = -20 + row * 8; if (Math.Abs(x) < 4) x += x < 0 ? -2 : 2; Box(Cube.Masonry, x - 1, -2, z, x + 1, 2 + (n * 7 % 3 == 0 ? 1 : 0), z + 1); if (n % 4 == 1) Box(Cube.FlowerWhite, x, 0, z + 1, x + 1, 1, z + 2); }
        Add(Shape.Crumble, Cube.Masonry, -27, -3, -28, 27, 9, -25); Add(Shape.Crumble, Cube.Masonry, -29, -3, -28, -26, 7, 16); Add(Shape.Crumble, Cube.Masonry, 26, -3, -28, 29, 8, 10); Box(Cube.Air, -5, 0, -28, 5, 9, -25); Lamp(-24, 16); Lamp(23, 16);
    }

    /// <summary>A watch post with a winch. Its cable runs to the top of the keep's north wall.</summary>
    void Knoll()
    {
        Add(Shape.Disc, Cube.Masonry, -9, -3, -21, 9, 5, -3); Add(Shape.Disc, Cube.Plank, -8, 4, -20, 8, 5, -4); for (int k = 0; k < 5; k++) Box(Cube.Masonry, -3, 0, -3 + 5 - k * 1 - 1, 3, k + 1, -3 + 5 - k);
        foreach (int x in new[] { -6, 4 }) foreach (int z in new[] { -18, -8 }) Box(Cube.Wood, x, 5, z, x + 2, 17, z + 2); Add(Shape.Spire, Cube.RoofOrange, -10, 17, -22, 10, 29, -2);
        Box(Cube.Wood, -8, 13, -13, 8, 14, -12); Box(Cube.Plank, -2, 5, -14, 3, 7, -10); Box(Cube.Stone, -13, -2, 8, -9, 4, 12); Box(Cube.Moss, -13, 4, 8, -10, 5, 12); Lamp(11, 4);
    }
}
