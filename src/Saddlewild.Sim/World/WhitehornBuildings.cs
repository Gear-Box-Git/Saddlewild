namespace Saddlewild.Sim.World;

/// <summary>The snow cliffs, laid out by hand: Last Lantern, the Frozen Belfry, Antler Hall, the Pale Crown and the smaller places between them.
/// The same for every seed, so data/world/whitehorn can name points in them. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InWhitehorn(string id, ReachLayout land)
    {
        switch (id)
        {
            case "last_lantern": LastLantern(); return true;
            case "frozen_belfry": FrozenBelfry(); return true;
            case "antler_hall": AntlerHall(); return true;
            case "pale_crown": PaleCrown(land); return true;
            case "frostmoss_ledge": FrostmossLedge(); return true;
            case "ram_stair": RamStair(); return true;
            case "ogres_larder": OgresLarder(); return true;
            case "snowblind_camp": SnowblindCamp(land); return true;
            case "icefall": Icefall(); return true;
            case "wolf_cairn": WolfCairn(); return true;
            case "archers_notch": ArchersNotch(); return true;
            case "avalanche_run": AvalancheRun(); return true;
            default: return false;
        }
    }

    internal readonly record struct Room(int X0, int Z0, int X1, int Z1);

    void Lump(Cube c, int x, int z, int r, int y0, int y1) => Add(Shape.Disc, c, x - r, y0, z - r, x + r, y1, z + r);
    void Icicle(int x, int z, int half, int tall) { Add(Shape.Spire, Cube.Ice, x - half, -2, z - half, x + half, tall, z + half); Lump(Cube.Snow, x, z, half + 2, -1, 1); }
    void Drift(int x, int z, int r) { Lump(Cube.Snow, x, z, r, 0, 1); if (r > 4) Lump(Cube.Snow, x + 1, z, r - 3, 1, 2); }
    void Brazier(int x, int z) { Box(Cube.Masonry, x - 1, 0, z - 1, x + 2, 3, z + 2); Box(Cube.Copper, x - 2, 3, z - 2, x + 3, 4, z + 3); Box(Cube.Glow, x - 1, 4, z - 1, x + 2, 6, z + 2); }

    /// <summary>One shed antler standing in the snow, as tall as a house if you ask for it. <paramref name="way"/> is which side it leans to.</summary>
    void Horn(int x, int z, int tall, int way, bool acrossX)
    {
        void Part(Cube c, int a0, int y0, int a1, int y1, int thick) { int lo = Math.Min(a0 * way, a1 * way), hi = Math.Max(a0 * way, a1 * way); if (acrossX) Box(c, x + lo, y0, z - thick, x + hi, y1, z + thick); else Box(c, x - thick, y0, z + lo, x + thick, y1, z + hi); }
        int n = tall / 5; for (int k = 0; k < n; k++) Part(Cube.Plaster, k * 2, k == 0 ? -3 : k * 5, k * 2 + 4, k * 5 + 6, 1);
        for (int k = 1; k < n; k++) { Part(Cube.Plaster, k * 2 - 4, k * 5 + 1, k * 2, k * 5 + 3, 1); Part(Cube.Ice, k * 2 - 5, k * 5 + 2, k * 2 - 3, k * 5 + 6, 1); }
        Part(Cube.Ice, n * 2 - 1, n * 5 + 1, n * 2 + 1, n * 5 + 4, 1);
    }

    /// <summary>Rooms without a roof: walls first, all in one, then the rooms and the doors between them cut out. Snow lies on the walls and on what is left of each lintel.</summary>
    void Roofless(Room[] rooms, Room[] doors, Cube wall, Cube post, Cube floor, int tall)
    {
        const int Sound = 12; // the part of a wall that still stands everywhere
        foreach (var r in rooms) { Box(Cube.Snow, r.X0 - 10, -1, r.Z0 - 10, r.X1 + 10, 1, r.Z1 + 10); Box(Cube.Snow, r.X0 - 8, 0, r.Z0 - 8, r.X1 + 8, 2, r.Z1 + 8); }
        foreach (var r in rooms) { Box(Cube.Masonry, r.X0 - 6, -12, r.Z0 - 6, r.X1 + 6, 4, r.Z1 + 6); Box(wall, r.X0 - 5, 4, r.Z0 - 5, r.X1 + 5, Sound, r.Z1 + 5); }
        foreach (var r in rooms) { Add(Shape.Crumble, Cube.Snow, r.X0 - 5, Sound, r.Z0 - 5, r.X1 + 5, tall + 2, r.Z1 + 5); Add(Shape.Crumble, wall, r.X0 - 5, Sound, r.Z0 - 5, r.X1 + 5, tall, r.Z1 + 5); }
        foreach (var d in doors) { bool alongZ = AlongZ(d); Box(wall, d.X0 - (alongZ ? 4 : 0), -12, d.Z0 - (alongZ ? 0 : 4), d.X1 + (alongZ ? 4 : 0), 17, d.Z1 + (alongZ ? 0 : 4)); }
        foreach (var r in rooms) { Box(Cube.Air, r.X0, 0, r.Z0, r.X1, tall + 4, r.Z1); Box(floor, r.X0, -2, r.Z0, r.X1, 0, r.Z1); }
        foreach (var d in doors)
        {
            bool alongZ = AlongZ(d); Box(Cube.Air, d.X0, 0, d.Z0, d.X1, tall + 4, d.Z1); Box(Cube.Path, d.X0, -2, d.Z0, d.X1, 0, d.Z1); int x = (d.X0 + d.X1) / 2, z = (d.Z0 + d.Z1) / 2;
            if (alongZ) { Box(post, d.X0, 13, z - 2, d.X1, 17, z + 2); Box(Cube.Snow, d.X0, 17, z - 2, d.X1, 18, z + 2); } else { Box(post, x - 2, 13, d.Z0, x + 2, 17, d.Z1); Box(Cube.Snow, x - 2, 17, d.Z0, x + 2, 18, d.Z1); }
        }
        // Posts along the walls, except where a door is.
        bool Shut(int x, int z) { foreach (var d in doors) if (x > d.X0 - 5 && x < d.X1 + 4 && z > d.Z0 - 5 && z < d.Z1 + 4) return false; return true; }
        void Post(int x, int z) { if (!Shut(x, z)) return; int t = Sound + 3 + (x * 7 + z * 3 & 7); Box(post, x, 0, z, x + 2, t, z + 2); Box(Cube.Snow, x, t, z, x + 2, t + 1, z + 2); }
        foreach (var r in rooms)
        {
            for (int x = r.X0 + 5; x < r.X1 - 5; x += 11) { Post(x, r.Z0 - 1); Post(x, r.Z1 - 1); }
            for (int z = r.Z0 + 5; z < r.Z1 - 5; z += 11) { Post(r.X0 - 1, z); Post(r.X1 - 1, z); }
        }
    }
    static bool AlongZ(Room door) => door.Z1 - door.Z0 >= door.X1 - door.X0;

    // ---- the Frozen Belfry ----
    // South from the gate: a courtyard, a cloister on each side, the refectory and the chapel behind them, the nave, and the yard where the bell hangs.

    internal static readonly Room[] BelfryRooms = [new(-32, 46, 32, 102), new(-88, 58, -44, 134), new(44, 58, 88, 134), new(-88, 146, -44, 200), new(44, 146, 88, 200), new(-32, 116, 32, 204), new(-46, 218, 46, 310)];
    internal static readonly Room[] BelfryDoors = [new(-6, 30, 6, 46), new(-44, 74, -32, 86), new(32, 74, 44, 86), new(-72, 134, -60, 146), new(60, 134, 72, 146), new(-44, 166, -32, 178), new(32, 166, 44, 178), new(-6, 204, 6, 218)];

    void FrozenBelfry()
    {
        Roofless(BelfryRooms, BelfryDoors, Cube.Masonry, Cube.Stone, Cube.Snow, 24);
        // The gate: two square towers with lamps, and the arms of the bell ringers.
        foreach (int s in new[] { -1, 1 }) { int a = s < 0 ? -17 : 7; Box(Cube.Masonry, a, -8, 28, a + 10, 28, 42); Add(Shape.Spire, Cube.RoofTeal, a - 2, 28, 26, a + 12, 42, 44); Box(Cube.Glow, a + 4, 8, 27, a + 6, 12, 28); Icicle(s * 21, 33, 4, 13); }
        Box(Cube.Copper, -3, 18, 35, 3, 22, 38); Box(Cube.Path, -4, -1, 0, 4, 0, 46);

        // Courtyard: a frozen well, a fallen column, snow against the walls.
        Lump(Cube.Masonry, 0, 74, 6, 0, 3); Lump(Cube.Ice, 0, 74, 4, 1, 4); Icicle(0, 74, 2, 9);
        Box(Cube.Masonry, -26, 0, 92, -10, 3, 96); Box(Cube.Masonry, -30, 0, 92, -27, 9, 97); Drift(24, 94, 7); Drift(-25, 54, 6); Icicle(27, 52, 4, 12);
        // Cloisters: a row of posts under what is left of the roof, along the outer wall.
        foreach (int s in new[] { -1, 1 })
        {
            for (int z = 66; z < 134; z += 16) { int a = s < 0 ? -78 : 75; Box(Cube.Masonry, a, 0, z, a + 3, 11, z + 3); Box(Cube.Snow, a, 11, z, a + 3, 12, z + 3); }
            int w = s < 0 ? -88 : 74; Box(Cube.Wood, w, 11, 64, w + 14, 12, 98); Box(Cube.Snow, w, 12, 64, w + 14, 13, 98);
            Icicle(s * 84, 126, 4, 14); Icicle(s * 49, 62, 4, 10); Drift(s * 54, 126, 6);
        }
        // Refectory: long tables, laid for a supper nobody came to.
        foreach (int z in new[] { 158, 186 }) { Box(Cube.Plank, -80, 2, z, -62, 3, z + 3); Box(Cube.Wood, -79, 0, z + 1, -77, 2, z + 2); Box(Cube.Wood, -65, 0, z + 1, -63, 2, z + 2); Box(Cube.Copper, -74, 3, z + 1, -73, 4, z + 2); Box(Cube.Glow, -70, 3, z + 1, -69, 4, z + 2); }
        Box(Cube.Masonry, -88, 0, 168, -84, 12, 178); Box(Cube.Glow, -84, 0, 171, -83, 3, 175); Icicle(-49, 151, 4, 12);
        // Chapel: benches facing a row of small bells, each with a cap of snow.
        for (int k = 0; k < 4; k++) { int x = 50 + k * 10; Box(Cube.Masonry, x, 0, 196, x + 3, 5, 199); Box(Cube.Copper, x, 5, 196, x + 3, 8, 199); Box(Cube.Snow, x, 8, 196, x + 3, 9, 199); }
        foreach (int z in new[] { 158, 184 }) { Box(Cube.Wood, 72, 0, z, 84, 2, z + 2); Box(Cube.Wood, 72, 2, z, 84, 4, z + 1); } Icicle(83, 151, 4, 15); Drift(50, 152, 5);
        // Nave: two rows of columns, broken at different heights, and the cold blue light of the east windows.
        for (int k = 0; k < 5; k++) foreach (int s in new[] { -1, 1 }) { int z = 124 + k * 17, x = s * 19, t = 8 + (k * 5 + (s > 0 ? 3 : 0)) % 11; if (z is > 160 and < 184) continue; Lump(Cube.Masonry, x, z, 3, -2, t); Lump(Cube.Snow, x, z, 3, t, t + 1); }
        foreach (int x in new[] { -24, -12, 9, 21 }) Box(Cube.CaveGlow, x, 7, 116 - 1, x + 3, 14, 116);
        Box(Cube.RoofTeal, -3, -1, 116, 3, 0, 204); Drift(-27, 122, 5); Drift(27, 196, 6); Icicle(-28, 199, 4, 13);

        // The bell yard. The great bell hangs in its frame, caught at the top of its swing; there is a bite out of its lip.
        foreach (int x in new[] { -20, 14 }) foreach (int z in new[] { 250, 276 }) { Box(Cube.Masonry, x, -4, z, x + 6, 40, z + 6); Box(Cube.Snow, x - 1, 0, z - 1, x + 7, 1, z + 7); }
        Box(Cube.Wood, -22, 40, 248, 22, 43, 284); Add(Shape.Spire, Cube.RoofTeal, -26, 43, 244, 26, 78, 288); Box(Cube.Copper, -1, 78, 265, 1, 84, 267); Box(Cube.Wood, -20, 34, 264, 20, 37, 268);
        for (int k = 0; k < 7; k++) { int r = k < 2 ? 9 : k < 5 ? 7 : 5, x = 9 - k * 2; Lump(Cube.Copper, x, 266, r, 14 + k * 3, 17 + k * 3); }
        Box(Cube.Air, 11, 13, 256, 20, 20, 265); Lump(Cube.Ice, 13, 270, 4, 9, 14); Add(Shape.Spire, Cube.Ice, -6, 19, 270, 6, 34, 280); Box(Cube.Ice, 8, 5, 268, 12, 9, 272); Box(Cube.Ice, 9, 2, 269, 11, 5, 271);
        // Prints of a cloven hoof, each as long as a shield, leading in to the bell and away again.
        for (int k = 0; k < 7; k++) { int z = 226 + k * 7, x = k % 2 == 0 ? 22 : 27; Box(Cube.Stone, x, -1, z, x + 1, 0, z + 3); Box(Cube.Stone, x + 2, -1, z, x + 3, 0, z + 3); }
        foreach (var (x, z, t) in new[] { (-38, 226, 14), (38, 302, 16), (-37, 300, 20), (40, 228, 11), (-40, 262, 12) }) Icicle(x, z, 5, t); Drift(0, 303, 8); Brazier(-32, 240); Brazier(-32, 290);
    }

    // ---- Antler Hall ----
    // North from the gate: a forecourt; the great hall with pens on both sides of it; the high hall; and the heap where every winter's antlers were laid.

    internal static readonly Room[] HallRooms = [new(-34, -100, 114, -48), new(18, -198, 62, -112), new(-36, -190, 6, -116), new(74, -190, 116, -116), new(-34, -264, 114, -212), new(4, -346, 76, -278)];
    internal static readonly Room[] HallDoors = [new(-6, -48, 6, -30), new(34, -112, 46, -100), new(6, -178, 18, -166), new(62, -178, 74, -166), new(34, -212, 46, -198), new(34, -278, 46, -264)];

    void AntlerHall()
    {
        Roofless(HallRooms, HallDoors, Cube.Plank, Cube.Wood, Cube.Snow, 18);
        // Stone at the foot of every wall, so that it reads as a hall and not as a fence.
        foreach (int s in new[] { -1, 1 }) { Box(Cube.Masonry, s * 12 - 4, -8, -48, s * 12 + 4, 24, -36); Box(Cube.Snow, s * 12 - 4, 24, -48, s * 12 + 4, 25, -36); Horn(s * 18, -32, 34, s, true); Brazier(s * 11, -27); }
        Box(Cube.Path, -4, -1, -48, 4, 0, 0); Box(Cube.RoofOrange, -4, 13, -37, 4, 17, -36);

        // Forecourt: racks where hides were stretched, and carts snowed in.
        foreach (int x in new[] { -26, 62, 92 }) { Box(Cube.Wood, x, 0, -62, x + 1, 9, -61); Box(Cube.Wood, x + 11, 0, -62, x + 12, 9, -61); Box(Cube.Wood, x, 8, -62, x + 12, 9, -61); Box(Cube.Thatch, x + 2, 2, -62, x + 10, 8, -61); }
        Crates(-30, -96); Crates(104, -94); Drift(80, -92, 8); Drift(-24, -78, 6); Icicle(108, -54, 4, 12); Brazier(26, -94); Brazier(53, -94);
        // Great hall: ribs of antler along both walls, meeting over your head, and a long fire between them.
        for (int k = 0; k < 4; k++) { int z = -122 - k * 21; if (k == 2) z -= 3; Horn(20, z, 28, 1, true); Horn(60, z, 28, -1, true); }
        Box(Cube.Masonry, 36, 0, -168, 44, 2, -134); Box(Cube.Air, 37, 1, -167, 43, 2, -135); foreach (int z in new[] { -164, -153, -142 }) Box(Cube.Glow, 38, 1, z, 42, 3, z + 4);
        // Pens: low rails, straw, and the marks of many winters on the posts.
        foreach (int x0 in new[] { -36, 74 })
        {
            foreach (int z in new[] { -186, -162, -138 }) { int a = x0 < 0 ? x0 : x0 + 26; Box(Cube.Wood, a, 2, z, a + 16, 3, z + 1); Box(Cube.Wood, a, 0, z, a + 1, 5, z + 1); Box(Cube.Wood, a + 15, 0, z, a + 16, 5, z + 1); Lump(Cube.Thatch, a + 8, z + 10, 6, 0, 1); }
            Haystack(x0 + 21, -122); Drift(x0 + 21, -184, 5);
        }
        // High hall: a table as long as a ship, and the founders' antlers on the wall.
        Box(Cube.Plank, -20, 3, -242, 22, 5, -236); Box(Cube.Plank, 58, 3, -242, 100, 5, -236); foreach (int x in new[] { -19, 0, 19, 59, 78, 97 }) Box(Cube.Wood, x, 0, -240, x + 2, 3, -238); foreach (int x in new[] { -10, 8, 68, 88 }) Box(Cube.Glow, x, 5, -240, x + 2, 7, -238);
        foreach (int x in new[] { -28, 6, 74, 108 }) Horn(x, -260, 24, x < 40 ? 1 : -1, true); Brazier(27, -258); Brazier(52, -258); Icicle(-28, -218, 4, 13); Icicle(108, -218, 4, 13);
        // The heap. One pair for every winter, and a bare ring of stone at the front where the last pair should lie.
        Lump(Cube.Plaster, 40, -328, 15, -1, 3); Lump(Cube.Plaster, 38, -330, 11, 3, 6); Lump(Cube.Snow, 41, -329, 7, 6, 8); foreach (var (x, z, t, w) in new[] { (26, -334, 22, -1), (54, -334, 26, 1), (34, -340, 30, -1), (47, -341, 24, 1), (30, -322, 14, -1), (51, -322, 16, 1) }) Horn(x, z, t, w, true);
        Lump(Cube.Masonry, 40, -304, 6, -1, 1); Lump(Cube.Air, 40, -304, 4, 0, 1); Brazier(12, -286); Brazier(67, -286); Icicle(11, -338, 5, 17); Icicle(69, -338, 5, 15);
    }

    // ---- the Pale Crown ----

    /// <summary>What the old stag runs into. Clear of the four roads, which cross the ring.</summary>
    internal static readonly (int X, int Z)[] CrownPillars = [(-25, -25), (30, -20), (24, 30), (-34, 16)];

    void PaleCrown(ReachLayout land)
    {
        foreach (var (x, z) in CrownPillars) { Lump(Cube.Stone, x, z, 5, -3, 3); Lump(Cube.Stone, x, z, 4, 3, 13); Lump(Cube.Ice, x, z, 5, 11, 14); Add(Shape.Spire, Cube.Ice, x - 3, 14, z - 3, x + 3, 22, z + 3); Lump(Cube.Snow, x, z, 7, 0, 1); }
        // A crown of ice around the summit, open where the four roads come up.
        for (int k = 0; k < 16; k++)
        {
            var (x, z) = Round(k, 16, 66); if (!land.ClearOfRoads(_x + x, _z + z, 15)) continue; int t = 26 + k * 7 % 5 * 6;
            Add(Shape.Spire, Cube.Ice, x - 8, -5, z - 8, x + 8, t, z + 8); var (a, b) = Round(k, 16, 74); Add(Shape.Spire, k % 3 == 0 ? Cube.Snow : Cube.Ice, a - 6, -5, b - 6, a + 6, t * 2 / 3, b + 6); Lump(Cube.Snow, x, z, 10, -1, 2);
        }
        for (int k = 1; k < 16; k += 5) { var (x, z) = Round(k, 16, 50); if (land.ClearOfRoads(_x + x, _z + z, 12)) Horn(x, z, 20, x < 0 ? -1 : 1, true); }
    }

    // ---- Last Lantern ----

    void LastLantern()
    {
        Lump(Cube.Path, 0, 0, 18, -1, 0);
        // The lantern: the last light before the climb, kept burning so that people can find the way down.
        for (int k = 0; k < 6; k++) Lump(Cube.Masonry, -30, -34, 9 - k / 2, k == 0 ? -6 : k * 6, k * 6 + 6);
        Lump(Cube.Wood, -30, -34, 9, 36, 37); Lump(Cube.Glow, -30, -34, 5, 37, 46); foreach (int a in new[] { -37, -25 }) foreach (int b in new[] { -41, -29 }) Box(Cube.Wood, a, 37, b, a + 2, 47, b + 2);
        Add(Shape.Spire, Cube.RoofOrange, -41, 47, -45, -19, 62, -23); Box(Cube.Wood, -32, 0, -26, -28, 7, -24); Box(Cube.Glow, -31, 14, -27, -29, 18, -26);

        Inn(-30, 22); Smithy(28, 34); House(-8, 52, 16, 14, 9, Cube.RoofTeal, Cube.Plank, true, Way.North); House(-54, -6, 14, 16, 9, Cube.RoofOrange, Cube.Plank, false, Way.East);
        Stables(45, -42); Stall(-3, -27, Cube.RoofTeal);
        foreach (var (x, z) in new[] { (12, 14), (-16, 4), (-14, -20), (40, 12), (-20, 42), (24, -26) }) Lamp(x, z);
        Haystack(60, -20); Crates(10, 38); Crates(-50, 14); Drift(-48, 36, 8); Drift(48, 58, 7); Drift(-8, -56, 7); Drift(-56, -24, 6);
        // Snow on the roofs.
        Add(Shape.Spire, Cube.Snow, -33, 58, -37, -27, 63, -31);
    }

    // ---- the smaller places ----

    void FrostmossLedge()
    {
        // An overhang facing south with moss under it, which is what the rams come for.
        Box(Cube.Stone, -26, -6, -40, 10, 14, -26); Box(Cube.Stone, -22, 14, -40, 6, 20, -20); Box(Cube.Snow, -22, 20, -40, 6, 21, -20); Box(Cube.Snow, -26, 14, -40, -22, 15, -26); Box(Cube.Snow, 6, 14, -40, 10, 15, -26);
        Box(Cube.Moss, -24, -1, -26, 8, 0, -14); Box(Cube.Moss, -20, 4, -26, -12, 9, -25); Box(Cube.Moss, -6, 2, -26, 4, 7, -25); Lump(Cube.Moss, -16, -20, 3, 0, 1); Lump(Cube.Moss, 2, -18, 3, 0, 1);
        House(-30, 16, 14, 14, 9, Cube.Thatch, Cube.Plank, false, Way.East); Fence(8, 34, 32, 34); Fence(32, 26, 32, 34); Haystack(22, 29); Drift(42, 24, 6); Drift(-44, -10, 5);
    }

    void RamStair()
    {
        // Steps cut for hooves, each a metre and a half high, up to a stone where a ram can look at everything it owns.
        for (int k = 0; k < 6; k++) { Lump(k % 2 == 0 ? Cube.Stone : Cube.Masonry, -20 - k, -12 - k, 17 - k * 2, k == 0 ? -5 : k * 3, k * 3 + 3); Lump(Cube.Snow, -20 - k, -12 - k, 17 - k * 2, k * 3 + 3, k * 3 + 4); }
        Horn(-24, -18, 14, 1, true); foreach (var (x, z, t) in new[] { (28, 30, 9), (40, 6, 12), (-34, 32, 8), (4, -44, 10) }) { Box(Cube.Stone, x - 2, -3, z - 2, x + 2, t, z + 2); Box(Cube.Snow, x - 2, t, z - 2, x + 2, t + 1, z + 2); }
    }

    void OgresLarder()
    {
        // A cave mouth, a pot big enough to bathe in, and everything the ogres have taken.
        for (int k = 0; k < 4; k++) Lump(k == 3 ? Cube.Snow : Cube.Stone, 0, -34, 24 - k * 4, k == 0 ? -4 : k * 5, k * 5 + 5); Box(Cube.Air, -7, 0, -40, 7, 11, -8); Box(Cube.Soil, -7, -1, -40, 7, 0, -10);
        Lump(Cube.Copper, -12, 20, 6, 1, 6); Lump(Cube.Soil, -12, 20, 5, 5, 6); foreach (var (x, z) in new[] { (-17, 15), (-9, 15), (-13, 24) }) Box(Cube.Wood, x, 0, z, x + 2, 1, z + 2); Box(Cube.Glow, -14, 0, 18, -10, 1, 22);
        foreach (int s in new[] { -1, 1 }) { int x = s * 26; Box(Cube.Wood, x, 0, -10, x + 1, 12, -9); Box(Cube.Wood, x, 0, 6, x + 1, 12, 7); Box(Cube.Wood, x, 11, -10, x + 1, 12, 7); foreach (int z in new[] { -7, -2, 3 }) Box(Cube.RoofOrange, x, 5, z, x + 1, 11, z + 2); }
        Crates(-20, 24); Crates(32, 28); Crates(26, -24); Haystack(-30, 30); foreach (var (x, z) in new[] { (12, -4), (-4, 32), (30, 14) }) { Box(Cube.Plaster, x, 0, z, x + 4, 1, z + 1); Box(Cube.Plaster, x + 1, 0, z - 1, x + 2, 1, z + 2); }
    }

    void SnowblindCamp(ReachLayout land)
    {
        Camp(land); foreach (var (x, z) in new[] { (-34, -2), (32, 10) }) { Box(Cube.Wood, x - 4, 0, z - 4, x - 3, 14, z - 3); Box(Cube.Wood, x + 3, 0, z - 4, x + 4, 14, z - 3); Box(Cube.Wood, x - 4, 0, z + 3, x - 3, 14, z + 4); Box(Cube.Wood, x + 3, 0, z + 3, x + 4, 14, z + 4); Box(Cube.Plank, x - 5, 14, z - 5, x + 5, 15, z + 5); Add(Shape.Spire, Cube.RoofTeal, x - 6, 20, z - 6, x + 6, 27, z + 6); foreach (int a in new[] { -4, 3 }) foreach (int b in new[] { -4, 3 }) Box(Cube.Wood, x + a, 15, z + b, x + a + 1, 21, z + b + 1); }
        // Targets, well used.
        foreach (int x in new[] { -8, 2, 12 }) { Box(Cube.Wood, x + 1, 0, -40, x + 2, 3, -39); Lump(Cube.Thatch, x + 1, -40, 3, 2, 3); Box(Cube.Thatch, x - 1, 2, -40, x + 4, 7, -39); Box(Cube.RoofOrange, x + 1, 4, -39, x + 2, 5, -38); }
        Drift(-26, 32, 7); Drift(36, -24, 6);
    }

    void Icefall()
    {
        // A waterfall that stopped. Behind it the ice is blue and goes back a long way.
        for (int k = 0; k < 9; k++) { int x = -32 + k * 8, t = 26 + k * 5 % 4 * 5; Add(Shape.Spire, Cube.Ice, x - 7, -4, -50, x + 7, t, -34); Box(Cube.Ice, x - 3, -2, -46, x + 3, t - 8, -40); }
        Box(Cube.Stone, -42, -6, -58, 42, 22, -46); Box(Cube.Snow, -42, 22, -58, 42, 24, -46); Box(Cube.Ice, -30, -1, -34, 30, 0, -12); Lump(Cube.Ice, 0, -12, 14, -1, 0);
        foreach (var (x, z, t) in new[] { (-34, -20, 9), (34, -24, 12), (24, -32, 7) }) Icicle(x, z, 4, t);
        // The surveyor's marks: a line of stakes with red rags, and a hut on runners.
        foreach (int x in new[] { -20, -8, 4, 16 }) { Box(Cube.Wood, x, 0, -10, x + 1, 5, -9); Box(Cube.RoofOrange, x + 1, 3, -10, x + 3, 5, -9); } House(-4, 32, 14, 14, 9, Cube.RoofTeal, Cube.Plank, true, Way.North); Crates(8, 38);
    }

    void WolfCairn()
    {
        for (int k = 0; k < 4; k++) Lump(k == 3 ? Cube.Snow : Cube.Stone, 32, -6, 17 - k * 3, k == 0 ? -4 : k * 4, k * 4 + 4); Box(Cube.Air, 13, 0, -10, 34, 8, -2); Box(Cube.Soil, 13, -1, -10, 34, 0, -2); Box(Cube.Thatch, 26, 0, -9, 33, 1, -3);
        for (int k = 0; k < 5; k++) { var (x, z) = Round(k * 2 + 1, 16, 34); if (x < -28) continue; Lump(Cube.Stone, x, z, 4, -2, 3); Lump(Cube.Stone, x, z, 3, 3, 7); Lump(Cube.Snow, x, z, 2, 7, 9); }
        Drift(18, -34, 7); Drift(-28, 24, 7);
    }

    void ArchersNotch()
    {
        // Two horns of rock with a wall between them, and slits to shoot through. The archers let nobody pass; that was the order.
        foreach (int s in new[] { -1, 1 }) { Lump(Cube.Stone, -30, s * 34, 14, -5, 16); Lump(Cube.Stone, -32, s * 36, 10, 16, 27); Lump(Cube.Snow, -32, s * 36, 10, 27, 28); }
        Box(Cube.Masonry, -34, -4, -26, -28, 12, 26); Box(Cube.Air, -34, 0, -6, -28, 10, 6); for (int z = -22; z < 24; z += 9) if (z is < -10 or > 8) Box(Cube.Air, -34, 4, z, -28, 9, z + 2); Box(Cube.Snow, -34, 12, -26, -28, 13, -6); Box(Cube.Snow, -34, 12, 6, -28, 13, 26);
        House(-8, 30, 14, 14, 9, Cube.RoofTeal, Cube.Plank, true, Way.North); Crates(-24, 14); Drift(6, -32, 7); Box(Cube.Wood, -22, 0, -20, -21, 6, -10); Box(Cube.Ice, -21, 4, -19, -20, 7, -11);
    }

    void AvalancheRun()
    {
        Banners(); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) { int x = s * 24, z = -36 + k * 20; if (s < 0 && k is 1 or 2) continue; Box(Cube.Wood, x, 0, z, x + 1, 9, z + 1); Box(k % 2 == 0 ? Cube.RoofOrange : Cube.RoofTeal, x + 1, 6, z, x + 4, 9, z + 1); }
        Box(Cube.Plank, 28, 0, 14, 42, 2, 22); Box(Cube.Plank, 30, 2, 18, 42, 4, 22); Box(Cube.Plank, 32, 4, 20, 42, 6, 22); Lump(Cube.Snow, -30, 32, 9, 0, 3); Lump(Cube.Snow, -31, 32, 6, 3, 6); Lump(Cube.Snow, -31, 32, 3, 6, 8);
    }
}
