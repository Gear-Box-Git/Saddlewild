namespace Saddlewild.Sim.World;

/// <summary>The Rustlands, laid out by hand: Deepcut Quarry, the Dry Cistern, Quarry's Cradle and the small places between.
/// The same for every seed. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if this was one of the Rustlands' own places.</summary>
    bool InRustlands(string id)
    {
        switch (id)
        {
            case "deepcut_quarry": DeepcutQuarry(); return true;
            case "dry_cistern": DryCistern(); return true;
            case "quarrys_cradle": QuarrysCradle(); return true;
            case "foremans_rest": ForemansRest(); return true;
            case "rust_bell": Belfry(); Box(Cube.Masonry, -14, 0, 4, -10, 3, 8); Box(Cube.Copper, -13, 3, 5, -11, 4, 7); BlockPile(12, 2); BlockPile(-22, 44); Obelisk(-44, 70, 3, 13); Obelisk(-72, 40, 3, 10); return true;
            case "palm_sink": PalmSink(); return true;
            case "echo_arch": Box(Cube.Rust, -20, -3, -4, -11, 24, 5); Box(Cube.Rust, 12, -3, -4, 21, 22, 5); Box(Cube.Rust, -20, 21, -4, 21, 30, 5); Box(Cube.Rust, -14, 30, -2, 12, 33, 3); Obelisk(30, -78, 4, 15); Obelisk(66, -50, 3, 11); BlockPile(48, -34); return true;
            case "skitter_hole": Hollow(Cube.Rust); foreach (var (x, z, r) in new[] { (-60, -14, 5), (-84, -44, 6), (-52, -60, 4), (-92, -14, 4) }) { Add(Shape.Disc, Cube.Sand, x - r, -1, z - r, x + r, 1, z + r); Add(Shape.Disc, Cube.Sand, x - r + 1, 1, z - r + 1, x + r - 1, 2, z + r - 1); Add(Shape.Disc, Cube.Soil, x - 2, 1, z - 2, x + 2, 2, z + 2); } return true;
            case "cart_road_end": Ruin(); Rails(18, 6, 96, 6); Cart(60, 6, true); BlockPile(84, -22); BlockPile(50, 34); Crane(100, 20, 16); return true;
            case "lizard_shelf": Hollow(Cube.Rust); foreach (var (x, z, w) in new[] { (-56, 28, 9), (-88, 46, 7), (-74, 72, 8), (-44, 62, 6) }) { Box(Cube.Rust, x - w, -1, z - w + 2, x + w, 1, z + w - 2); Box(Cube.Sand, x - w + 2, 1, z - w + 4, x + w - 2, 2, z + w - 4); } return true;
            case "copper_seam": CopperSeam(); return true;
            case "canyon_run": Banners(); foreach (int k in new[] { 0, 1, 2 }) { Obelisk(46 + k * 22, 8 + k * 14, 3, 9 + k * 2); Box(Cube.RoofOrange, 45 + k * 22, 9 + k * 2, 7 + k * 14, 47 + k * 22, 13 + k * 2, 8 + k * 14); } return true;
            default: return false;
        }
    }

    void Lump(Cube c, int x, int z, int r, int y0, int y1) => Add(Shape.Disc, c, x - r, y0, z - r, x + r, y1, z + r);
    static void Every(int x0, int z0, int x1, int z1, int step, Action<int, int> put) { int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(z1 - z0)) / step + 1; for (int k = 0; k <= n; k++) put(x0 + (x1 - x0) * k / n, z0 + (z1 - z0) * k / n); }

    // ---- quarry furniture ----
    /// <summary>A standing stone left uncut, with a pale band.</summary>
    void Obelisk(int x, int z, int half, int tall) { Box(Cube.Rust, x - half, -3, z - half, x + half, tall, z + half); Box(Cube.Sand, x - half, tall / 2, z - half, x + half, tall / 2 + 1, z + half); Box(Cube.Rust, x - half + 1, tall, z - half + 1, x + half - 1, tall + 2, z + half - 1); }
    /// <summary>Cut blocks, stacked for a cart that never comes back.</summary>
    void BlockPile(int x, int z) { Box(Cube.Masonry, x - 5, 0, z - 3, x - 1, 3, z + 1); Box(Cube.Rust, x, 0, z - 3, x + 4, 3, z + 1); Box(Cube.Sand, x - 3, 0, z + 2, x + 1, 3, z + 6); Box(Cube.Rust, x - 3, 3, z - 3, x + 1, 6, z + 1); }
    void Rails(int x0, int z0, int x1, int z1)
    {
        bool alongX = z0 == z1; int n = (alongX ? x1 - x0 : z1 - z0) / 3;
        for (int k = 0; k < n; k++) if (alongX) Box(Cube.Wood, x0 + k * 3, -1, z0 - 2, x0 + k * 3 + 1, 0, z0 + 3); else Box(Cube.Wood, x0 - 2, -1, z0 + k * 3, x0 + 3, 0, z0 + k * 3 + 1);
        foreach (int s in new[] { -1, 1 }) if (alongX) Box(Cube.Copper, x0, -1, z0 + s, x1, 0, z0 + s + 1); else Box(Cube.Copper, x0 + s, -1, z0, x0 + s + 1, 0, z1);
    }
    void Cart(int x, int z, bool alongX)
    {
        int a = alongX ? 4 : 3, b = alongX ? 3 : 4; Box(Cube.Wood, x - a + 1, 0, z - b + 1, x + a - 1, 1, z + b - 1); Box(Cube.Plank, x - a, 1, z - b, x + a, 4, z + b); Box(Cube.Copper, x - a + 1, 3, z - b + 1, x + a - 1, 5, z + b - 1);
    }
    /// <summary>A wooden crane with a block still on its rope.</summary>
    void Crane(int x, int z, int reach)
    {
        Box(Cube.Masonry, x - 3, -2, z - 3, x + 3, 2, z + 3); Box(Cube.Wood, x - 1, 2, z - 1, x + 1, 26, z + 1); Box(Cube.Wood, x - reach, 24, z - 1, x + 5, 26, z + 1); Box(Cube.Masonry, x + 3, 21, z - 2, x + 7, 24, z + 2);
        Box(Cube.Thatch, x - reach + 1, 13, z, x - reach + 2, 24, z + 1); Box(Cube.Sand, x - reach - 1, 9, z - 2, x - reach + 3, 13, z + 2); for (int k = 0; k < 5; k++) Box(Cube.Wood, x - 2 - k * 2, 23 - k * 2, z, x - k * 2, 25 - k * 2, z + 1);
    }
    void Lantern(int x, int z) { Box(Cube.Wood, x, 0, z, x + 1, 5, z + 1); Box(Cube.Glow, x - 1, 5, z - 1, x + 2, 7, z + 2); Box(Cube.Copper, x - 1, 7, z - 1, x + 2, 8, z + 2); }
    /// <summary>A person of stone who was tired and stopped, and nobody noticed.</summary>
    void Sleeper(int x, int z) { Box(Cube.Rust, x - 3, 0, z - 2, x + 3, 4, z + 3); Box(Cube.Masonry, x - 2, 4, z - 1, x + 2, 7, z + 2); Box(Cube.Moss, x - 2, 7, z - 1, x + 1, 8, z + 1); Box(Cube.Rust, x - 3, 0, z - 6, x - 1, 2, z - 2); Box(Cube.Rust, x + 1, 0, z - 6, x + 3, 2, z - 2); }

    // ---- cut rock ----
    /// <summary>Red rock in bands, solid from below the ground to its top.</summary>
    void Rock(int x0, int z0, int x1, int z1, int tall)
    {
        Box(Cube.Rust, x0, -12, z0, x1, tall, z1); for (int y = 5; y < tall - 1; y += 6) Box(Cube.Sand, x0, y, z0, x1, y + 1, z1);
        Box(Cube.Stone, x0, 9, z0, x1, 10, z1);
    }
    /// <summary>A room cut down in benches, wider at every step up, as quarries are.</summary>
    void Cut(int x0, int z0, int x1, int z1, int floor = 0)
    {
        for (int k = 0; k < 4; k++) Box(Cube.Air, x0 - k * 3, floor + k * 5, z0 - k * 3, x1 + k * 3, k == 3 ? 44 : floor + k * 5 + 5, z1 + k * 3);
        Box(Cube.Sand, x0, floor - 2, z0, x1, floor, z1); Box(Cube.Path, x0 + 4, floor - 1, z0 + 4, x1 - 4, floor, z1 - 4);
    }
    void Passage(int x0, int z0, int x1, int z1) { Box(Cube.Air, x0, 0, z0, x1, 13, z1); Box(Cube.Path, x0, -2, z0, x1, 0, z1); }

    // ---- Deepcut Quarry ----
    // West of the gate: the Upper Cut, then two ways round, north by the Crane Shelf and the Sling Gallery, south by the Cart Yard and the Loading Face, that meet in the Deep Cut. The Tally House lies behind it.
    internal static readonly (string Name, int X0, int Z0, int X1, int Z1)[] QuarryRooms = [("Upper Cut", -122, -26, -72, 26), ("Crane Shelf", -122, -98, -74, -50), ("Cart Yard", -122, 50, -74, 98), ("Sling Gallery", -204, -100, -154, -50), ("Loading Face", -204, 50, -154, 100), ("Deep Cut", -216, -28, -152, 28), ("Tally House", -268, -18, -234, 18)];

    void DeepcutQuarry()
    {
        // Spoil tips all round, so that from the road it reads as a hill with holes in it.
        foreach (var (x, z, r, t) in new[] { (-98, -122, 26, 16), (-150, -126, 30, 23), (-206, -118, 24, 15), (-238, -62, 28, 19), (-284, 0, 24, 17), (-238, 64, 28, 21), (-206, 120, 24, 14), (-150, 124, 30, 24), (-98, 122, 26, 17), (-66, -50, 14, 13), (-66, 48, 14, 11) })
            for (int k = 0; k < 4; k++) Lump(k == 2 ? Cube.Sand : Cube.Rust, x, z, r - k * 4, k == 0 ? -12 : t * k / 4, t * (k + 1) / 4);
        foreach (var (_, x0, z0, x1, z1) in QuarryRooms) Rock(x0 - 16, z0 - 16, x1 + 16, z1 + 16, 12);
        foreach (var (_, x0, z0, x1, z1) in QuarryRooms) Rock(x0 - 11, z0 - 11, x1 + 11, z1 + 11, 20);
        Rock(-76, -14, -44, 14, 14); Rock(-150, -20, -120, 20, 24);
        foreach (var (_, x0, z0, x1, z1) in QuarryRooms) Cut(x0, z0, x1, z1);
        Passage(-80, -7, -42, 7);                                                     // the way in
        Passage(-104, -56, -90, -20); Passage(-104, 20, -90, 56);                     // north and south from the Upper Cut
        Passage(-160, -82, -116, -68); Passage(-160, 68, -116, 82);                   // and on to the west
        Passage(-190, -56, -176, -22); Passage(-190, 22, -176, 56);                   // both come down into the Deep Cut
        Passage(-240, -7, -210, 7);
        // The gate: two posts, a beam, and the shift board.
        Box(Cube.Masonry, -48, -3, -13, -40, 22, -7); Box(Cube.Masonry, -48, -3, 7, -40, 22, 13); Box(Cube.Wood, -47, 15, -8, -41, 18, 8); Box(Cube.Copper, -41, 11, -3, -40, 15, 3); Box(Cube.Glow, -46, 22, -12, -42, 25, -8); Box(Cube.Glow, -46, 22, 8, -42, 25, 12);
        Rails(-118, 0, -20, 0); Cart(-62, 0, true);
        // Upper Cut
        Obelisk(-84, -16, 3, 9); Obelisk(-110, 14, 3, 11); BlockPile(-82, 16); Lantern(-76, -9); Lantern(-76, 8); Sleeper(-116, -18);
        // Crane Shelf: a bench of rock along the north side with steps at both ends, and the crane above it.
        Box(Cube.Rust, -122, 0, -98, -74, 4, -86); Box(Cube.Sand, -122, 3, -98, -74, 4, -86); for (int k = 0; k < 4; k++) { Box(Cube.Rust, -78, 0, -86, -74, 4 - k, -83 + k * 3); Box(Cube.Rust, -122, 0, -86, -118, 4 - k, -83 + k * 3); }
        Crane(-82, -58, 16); BlockPile(-112, -58); Lantern(-108, -52);
        // Cart Yard: three lines of rail and what stands on them.
        Rails(-118, 60, -78, 60); Rails(-118, 74, -78, 74); Rails(-118, 88, -78, 88); Cart(-84, 60, true); Cart(-110, 88, true); Cart(-94, 88, true); BlockPile(-80, 80); Lantern(-108, 52); Sleeper(-80, 92);
        // Sling Gallery: ledges on two sides, with stairs in the corner.
        Box(Cube.Rust, -204, 0, -100, -154, 5, -88); Box(Cube.Rust, -204, 0, -100, -194, 5, -62); Box(Cube.Sand, -204, 4, -100, -154, 5, -88); Box(Cube.Sand, -204, 4, -100, -194, 5, -62); for (int k = 0; k < 5; k++) { Box(Cube.Rust, -204, 0, -62, -194, 5 - k, -59 + k * 2); Box(Cube.Rust, -160, 0, -88, -154, 5 - k, -85 + k * 2); }
        Obelisk(-176, -72, 3, 10); Lantern(-164, -84);
        // Loading Face: a half-built stair of cut blocks.
        for (int k = 0; k < 4; k++) Box(k % 2 == 0 ? Cube.Masonry : Cube.Sand, -204, 0, 100 - (4 - k) * 5, -178 + k * 4, k + 1, 100 - (3 - k) * 5); Crane(-160, 92, 14); BlockPile(-198, 62); BlockPile(-168, 60); Lantern(-172, 53);
        // Deep Cut: four uncut stones, for cover, round the floor where the foremen stand.
        foreach (var (x, z) in new[] { (-204, -16), (-204, 16), (-164, -16), (-164, 16) }) Obelisk(x, z, 4, 14); Lantern(-214, -10); Lantern(-214, 9); BlockPile(-186, 0);
        // Tally House: walls scratched with shifts, a table, and the ledger chest.
        for (int z = -14; z < 14; z += 4) Box(Cube.Plaster, -269, 2 + (z & 7) / 4, z, -268, 6, z + 2); Box(Cube.Plank, -256, 0, -14, -246, 2, -9); Box(Cube.Glow, -252, 2, -12, -251, 3, -11); Lantern(-240, -15); Lantern(-240, 14); Box(Cube.Masonry, -266, 0, -5, -260, 1, 5); Sleeper(-250, 11);
    }

    // ---- the Dry Cistern ----
    // A drained reservoir north-east of its stair: the Settling Tank, then the Sluice or the Hall of Columns, and the Deep Tank where both end.
    internal static readonly (string Name, int X, int Z, int Radius)[] CisternRooms = [("Settling Tank", 64, -64, 27), ("Sluice", 44, -126, 20), ("Hall of Columns", 128, -86, 31), ("Overflow", 150, -146, 18), ("Deep Tank", 92, -166, 33)];
    static readonly (int X0, int Z0, int X1, int Z1)[] CisternPipes = [(28, -28, 48, -48), (58, -86, 48, -110), (86, -72, 102, -80), (136, -112, 146, -132), (52, -140, 68, -150), (134, -150, 118, -158)];

    void DryCistern()
    {
        foreach (var (x, z, r) in Rooms()) { Lump(Cube.Rust, x, z, r + 11, -12, 11); Lump(Cube.Sand, x, z, r + 11, 11, 12); }
        foreach (var (a, b, c, d) in CisternPipes) Every(a, b, c, d, 3, (x, z) => { Lump(Cube.Rust, x, z, 15, -12, 13); Lump(Cube.Sand, x, z, 15, 13, 14); });
        foreach (var (x, z, r) in Rooms()) { Lump(Cube.Masonry, x, z, r + 6, -4, 16); Lump(Cube.Copper, x, z, r + 6, 15, 16); }
        // Brick inside, a tide line where the water used to stand, and a ledge that ran round it.
        foreach (var (x, z, r) in Rooms()) { Lump(Cube.Air, x, z, r, 0, 9); Lump(Cube.Moss, x, z, r + 1, 8, 9); Lump(Cube.Air, x, z, r, 8, 9); Lump(Cube.Air, x, z, r + 2, 9, 40); Lump(Cube.Masonry, x, z, r, -2, 0); Lump(Cube.Sand, x, z, r - 3, -1, 0); }
        foreach (var (a, b, c, d) in CisternPipes) Every(a, b, c, d, 2, (x, z) => { Lump(Cube.Air, x, z, 7, 0, 9); Lump(Cube.Air, x, z, 5, 9, 11); Lump(Cube.Air, x, z, 3, 11, 12); Lump(Cube.Masonry, x, z, 7, -2, 0); });
        // The stairhead: a round well house, its roof gone.
        Lump(Cube.Masonry, 22, -22, 13, -3, 8); Lump(Cube.Air, 22, -22, 10, 0, 8); Lump(Cube.Path, 22, -22, 10, -1, 0); Every(6, -6, 40, -40, 2, (x, z) => { Lump(Cube.Air, x, z, 6, 0, 9); Lump(Cube.Path, x, z, 6, -1, 0); });
        foreach (var (x, z) in new[] { (8, -26), (26, -8) }) { Box(Cube.Masonry, x - 2, 0, z - 2, x + 2, 15, z + 2); Box(Cube.Glow, x - 1, 15, z - 1, x + 1, 17, z + 1); }
        // Hall of Columns: a grid of brick piers that once held up a lake.
        for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { if (a == 0 && b == 0) continue; int x = 128 + a * 17, z = -86 + b * 17; Box(Cube.Masonry, x - 2, -1, z - 2, x + 2, 15, z + 2); Box(Cube.Copper, x - 3, 12, z - 3, x + 3, 13, z + 3); }
        // What is left of the water, and the wheel that let it out.
        Lump(Cube.Ice, 64, -64, 9, -1, 0); Lump(Cube.Ice, 92, -170, 12, -1, 0); Lump(Cube.Moss, 82, -158, 6, -1, 0); Lump(Cube.Moss, 76, -72, 5, -1, 0);
        Box(Cube.Copper, 27, 2, -134, 28, 10, -126); Box(Cube.Copper, 26, 5, -138, 29, 7, -122); Box(Cube.Wood, 25, 0, -131, 27, 6, -129);
        foreach (var (x, z) in new[] { (72, -186), (112, -186), (72, -148), (112, -148) }) { Box(Cube.Masonry, x - 3, -1, z - 3, x + 3, 13, z + 3); Box(Cube.Copper, x - 4, 11, z - 4, x + 4, 12, z + 4); Box(Cube.CaveGlow, x - 1, 13, z - 1, x + 1, 15, z + 1); }
        foreach (var (x, z) in new[] { (46, -80), (80, -46), (36, -114), (108, -64), (150, -98), (160, -154), (142, -138), (118, -182), (66, -172) }) { Box(Cube.Plaster, x, 0, z, x + 1, 3, z + 1); Box(Cube.CaveGlow, x - 1, 3, z - 1, x + 2, 4, z + 2); }
        // Where Odile sat, by the far wall of the Deep Tank: a mat, a candle, and what she left.
        Box(Cube.RoofOrange, 86, -1, -195, 94, 0, -190); Box(Cube.Wood, 95, 0, -194, 97, 1, -192); Box(Cube.Glow, 95, 1, -194, 96, 2, -193);
        static IEnumerable<(int, int, int)> Rooms() { foreach (var (_, x, z, r) in CisternRooms) yield return (x, z, r); }
    }

    // ---- Quarry's Cradle ----
    internal const int CradleX = -34, CradleZ = -104, CradleRadius = 48;
    /// <summary>Four uncut stones: cover from his boulders, and what he rolls into.</summary>
    internal static readonly (int X, int Z)[] Uncut = [(-58, -126), (-10, -126), (-58, -80), (-10, -80)];

    void QuarrysCradle()
    {
        const int x = CradleX, z = CradleZ, r = CradleRadius;
        Lump(Cube.Rust, x, z, r + 13, -12, 12); Lump(Cube.Sand, x, z, r + 13, 5, 6); Lump(Cube.Rust, x, z, r + 9, 12, 20); Lump(Cube.Sand, x, z, r + 9, 16, 17); Lump(Cube.Stone, x, z, r + 6, 20, 26); Lump(Cube.Rust, x, z, r + 6, 24, 25);
        Every(-14, -36, -22, -62, 3, (a, b) => Lump(Cube.Rust, a, b, 15, -12, 14));
        for (int k = 0; k < 4; k++) Lump(Cube.Air, x, z, r + k * 2, k * 6, k == 3 ? 44 : k * 6 + 6);
        Lump(Cube.Sand, x, z, r, -2, 0); Lump(Cube.Path, x, z, r - 5, -1, 0); Lump(Cube.Sand, x, z, 17, -1, 0); Lump(Cube.Copper, x, z, 9, -1, 0); Lump(Cube.Sand, x, z, 7, -1, 0);
        Every(-13, -30, -23, -66, 2, (a, b) => { Lump(Cube.Air, a, b, 9, 0, 16); Lump(Cube.Path, a, b, 7, -1, 0); });
        foreach (var (a, b) in Uncut) { Box(Cube.Rust, a - 4, -2, b - 4, a + 4, 15, b + 4); Box(Cube.Sand, a - 4, 7, b - 4, a + 4, 8, b + 4); Box(Cube.Stone, a - 5, -1, b - 5, a + 5, 2, b + 5); Box(Cube.Rust, a - 3, 15, b - 3, a + 3, 18, b + 3); }
        // The seat he cut for himself against the far wall, a hundred years ago, and never used.
        Box(Cube.Masonry, x - 12, 0, z - r - 1, x + 12, 5, z - r + 6); Box(Cube.Masonry, x - 14, 0, z - r - 2, x - 10, 11, z - r + 6); Box(Cube.Masonry, x + 10, 0, z - r - 2, x + 14, 11, z - r + 6); Box(Cube.Masonry, x - 12, 0, z - r - 2, x + 12, 21, z - r + 1); Box(Cube.Copper, x - 3, 15, z - r + 1, x + 3, 18, z - r + 2);
        // Portal, blocks waiting to be carried, and a line of rail that ends here.
        Box(Cube.Masonry, -27, -3, -38, -21, 24, -30); Box(Cube.Masonry, -5, -3, -38, 1, 24, -30); Box(Cube.Masonry, -27, 18, -38, 1, 24, -32); Box(Cube.Copper, -16, 19, -32, -10, 23, -31); Box(Cube.Glow, -26, 24, -36, -22, 27, -32); Box(Cube.Glow, -4, 24, -36, 0, 27, -32);
        BlockPile(20, 14); BlockPile(26, -10); BlockPile(-26, 12); Crane(-28, -14, 12); Sleeper(16, 26);
        Lantern(-30, -60); Lantern(-6, -58);
        foreach (var (a, b) in new[] { (-74, -110), (6, -112), (-66, -92), (-2, -140), (-40, -64) }) { Box(Cube.Masonry, a, 0, b, a + 3, 2, b + 3); Box(Cube.Rust, a + 2, 0, b + 2, a + 4, 1, b + 5); }
    }

    // ---- Foreman's Rest ----
    // Roads leave to the south-south-east, the west, the east-north-east and the north-north-west.
    void ForemansRest()
    {
        Lump(Cube.Path, 0, 0, 12, -1, 0); Lump(Cube.Sand, 0, 0, 5, -1, 0);
        void Tent(int x, int z, bool alongX, Cube cloth) { int a = alongX ? 7 : 5, b = alongX ? 5 : 7; Add(alongX ? Shape.GableX : Shape.GableZ, cloth, x - a, 0, z - b, x + a, 9, z + b); if (alongX) Box(Cube.Air, x - a, 0, z - 2, x + a - 2, 5, z + 2); else Box(Cube.Air, x - 2, 0, z - b, x + 2, 5, z + b - 2); }
        Tent(22, 12, true, Cube.RoofOrange); Tent(8, -24, false, Cube.Thatch); Tent(-24, -9, true, Cube.RoofTeal);
        // The tea cart: a quarry cart on its side with an awning, and planks on blocks for a table.
        Box(Cube.Plank, -20, 0, 18, -12, 4, 24); Box(Cube.Copper, -19, 4, 19, -13, 5, 23); Box(Cube.Wood, -21, 0, 16, -20, 9, 17); Box(Cube.Wood, -12, 0, 16, -11, 9, 17); for (int k = 0; k < 5; k++) Box(k % 2 == 0 ? Cube.RoofOrange : Cube.Plaster, -22 + k * 2, 9, 15, -20 + k * 2, 10, 25);
        Box(Cube.Masonry, -3, 0, 19, -1, 1, 21); Box(Cube.Masonry, 3, 0, 19, 5, 1, 21); Box(Cube.Plank, -4, 1, 18, 6, 2, 22);
        // The shift post. It has a hook for a bell rope and no rope.
        Box(Cube.Masonry, -9, -1, -16, -5, 2, -12); Box(Cube.Wood, -8, 2, -15, -6, 13, -13); Box(Cube.Wood, -8, 11, -13, -6, 13, -8); Box(Cube.Copper, -7, 9, -9, -6, 11, -8);
        BlockPile(26, -5); Crates(16, 24); Lantern(12, 2); Lantern(-14, 6); Lantern(18, -14); Sleeper(-2, 32);
        // The field smithy: a hearth of cut stone under a lean-to, an anvil on a block, and a water trough.
        Box(Cube.Masonry, 22, -1, -31, 29, 3, -26); Box(Cube.Glow, 23, 2, -29, 28, 3, -26); Box(Cube.Masonry, 23, 3, -31, 28, 13, -29); Box(Cube.Wood, 21, 0, -26, 22, 9, -25); Box(Cube.Wood, 29, 0, -26, 30, 9, -25); Box(Cube.RoofOrange, 20, 9, -30, 31, 10, -24);
        Box(Cube.Wood, 21, 0, -22, 23, 1, -20); Box(Cube.Stone, 20, 1, -22, 24, 2, -20); Box(Cube.Masonry, 27, 0, -22, 31, 1, -19); Box(Cube.Ice, 28, 0, -21, 30, 1, -20);
        // The practice yard to the south-west, where the ground is level.
        Obelisk(-22, 62, 3, 9); Obelisk(-54, 96, 3, 12); BlockPile(-44, 60); Rails(-64, 78, -10, 78); Cart(-24, 78, true);
    }

    void PalmSink()
    {
        Lump(Cube.Sand, 0, 0, 24, -1, 0); Lump(Cube.Moss, 0, -2, 13, -1, 0); Lump(Cube.Ice, 0, -2, 10, -1, 0);
        foreach (var (x, z, t) in new[] { (-15, -8, 15), (13, -12, 18), (-10, 13, 13), (17, 8, 16), (-20, 6, 19), (2, -19, 14), (-62, 14, 15), (-90, 40, 17), (-64, 58, 13), (-100, 8, 14) }) Palm(x, z, t);
        Sleeper(8, 16); Lantern(-6, 19);
    }
    void Palm(int x, int z, int tall)
    {
        int lean = tall % 2 == 0 ? 1 : -1; for (int k = 0; k < tall; k += 3) Box(Cube.Wood, x + lean * k / 8, k == 0 ? -2 : k, z, x + lean * k / 8 + 2, Math.Min(tall, k + 3), z + 2); x += lean * tall / 8;
        Box(Cube.PalmLeaf, x - 7, tall, z, x + 9, tall + 1, z + 2); Box(Cube.PalmLeaf, x, tall, z - 7, x + 2, tall + 1, z + 9); foreach (var (a, b) in new[] { (-9, 0), (9, 0), (0, -9), (0, 9) }) Box(Cube.PalmLeaf, x + a, tall - 2, z + b, x + a + 2, tall, z + b + 2);
        foreach (int a in new[] { -4, 4 }) foreach (int b in new[] { -4, 4 }) Box(Cube.PalmLeaf, x + a, tall, z + b, x + a + 2, tall + 1, z + b + 2); Box(Cube.PalmLeaf, x - 2, tall + 1, z - 2, x + 4, tall + 2, z + 4); Box(Cube.LeafAutumn, x - 1, tall - 2, z, x, tall, z + 1);
    }

    void CopperSeam()
    {
        // A cliff face with the seam through it, and a scaffold up to where they stopped.
        Rock(-24, -30, 24, -16, 14); Rock(-18, -30, 14, -18, 22); for (int k = 0; k < 9; k++) Box(k % 3 == 1 ? Cube.Copper : Cube.RoofTeal, -22 + k * 5, 2 + k, -16, -17 + k * 5, 5 + k, -15); for (int k = 0; k < 9; k++) Box(Cube.Copper, -22 + k * 5, 2 + k, -18, -17 + k * 5, 5 + k, -16);
        foreach (int x in new[] { -8, 0, 8 }) Box(Cube.Wood, x, 0, -11, x + 1, 9, -10); Box(Cube.Plank, -9, 8, -15, 10, 9, -10); for (int k = 0; k < 8; k++) Box(Cube.Plank, 10 + k * 2, 0, -14, 12 + k * 2, 8 - k, -11);
        BlockPile(-14, 2); Crates(14, 6); Lantern(-12, -9); Crane(-6, 40, 12); BlockPile(16, 62); BlockPile(-24, 84); Obelisk(28, 88, 3, 10);
    }
}
