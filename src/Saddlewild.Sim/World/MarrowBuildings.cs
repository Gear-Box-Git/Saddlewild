namespace Saddlewild.Sim.World;

/// <summary>Marrow Ford town and Snapper Hollow, laid out by hand. The same for every seed, so data/world/marrow/spots.json can name points in them.
/// Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InMarrow(string id)
    {
        switch (id)
        {
            case "marrow_ford": MarrowFord(); return true;
            case "snapper_hollow": SnapperHollow(); return true;
            case "old_mill": Mill(); return true;
            case "clover_rest": CloverRest(); return true;
            case "odiles_tower": OdilesTower(); return true;
            case "pinkstripe_den": PinkstripeDen(); return true;
            case "millers_rise": MillersRise(); return true;
            case "reedbank_camp": ReedbankCamp(); return true;
            case "bandit_weir": BanditWeir(); return true;
            case "haywain_start": HaywainStart(); return true;
            case "hare_warren": HareWarren(); return true;
            case "orchard_ruin": OrchardRuin(); return true;
            case "ember_glade": EmberGlade(); return true;
            case "southwater_landing": SouthwaterLanding(); return true;
            default: return false;
        }
    }

    // ---- Marrow Ford ----
    // Roads leave the square to the east, the north, the west-south-west and the south-east. Nothing may stand within 7 cubes of those lines; a test checks.

    enum Way : byte { North, East, South, West }

    void MarrowFord()
    {
        Add(Shape.Disc, Cube.Path, -25, -1, -25, 25, 0, 25); Add(Shape.Disc, Cube.Masonry, -11, -1, -11, 11, 0, 11); Add(Shape.Disc, Cube.Path, -9, -1, -9, 9, 0, 9);
        Well(-8, 15); BellTower(-28, -27);

        Inn(38, -28); Smithy(47, 24); Stables(-34, 50);
        House(-60, -14, 18, 14, 9, Cube.RoofOrange, Cube.Plaster, true, Way.East);
        House(-26, -66, 16, 14, 9, Cube.Thatch, Cube.Plank, false, Way.South);
        House(-60, -48, 16, 16, 9, Cube.RoofTeal, Cube.Plaster, true, Way.East);
        House(24, -68, 18, 14, 9, Cube.RoofOrange, Cube.Plaster, true, Way.West);
        House(60, -60, 16, 14, 9, Cube.Thatch, Cube.Plaster, false, Way.South);
        House(80, -24, 16, 16, 12, Cube.RoofOrange, Cube.Plank, true, Way.South);
        House(82, 22, 16, 14, 9, Cube.RoofTeal, Cube.Plaster, true, Way.North);
        House(-76, 60, 16, 14, 9, Cube.Thatch, Cube.Plaster, true, Way.North);
        House(4, 78, 18, 14, 9, Cube.RoofOrange, Cube.Plaster, true, Way.North);

        Stall(15, -17, Cube.RoofTeal); Stall(-13, -14, Cube.RoofOrange); Stall(22, 13, Cube.RoofOrange);
        // The notice board, facing the square.
        Box(Cube.Wood, -21, 0, 3, -20, 6, 4); Box(Cube.Wood, -21, 0, 9, -20, 6, 10); Box(Cube.Plank, -21, 2, 3, -20, 6, 10); Box(Cube.Plaster, -20, 3, 4, -19, 5, 6); Box(Cube.Plaster, -20, 3, 7, -19, 5, 9); Box(Cube.RoofOrange, -22, 6, 2, -19, 7, 11);

        Arch(94, 0, false); Arch(4, -94, true);
        foreach (var (x, z) in new[] { (17, 7), (14, -7), (-8, -20), (8, -40), (60, -8), (-46, 29), (-70, 38), (34, 58), (44, 72), (-34, 24) }) Lamp(x, z);
        Garden(-44, -30, 8, 7); Garden(44, -72, 10, 7); Garden(-56, 66, 7, 8); Garden(66, 32, 6, 8);
        Orchard((-44, -74), (-82, -30), (-88, -4), (76, -46), (-20, -44), (68, -78), (-8, 60), (28, 82), (-58, 82), (92, 40));
        Fence(-52, 64, -14, 64); Fence(-52, 58, -52, 64); Fence(-14, 58, -14, 64);
        Haystack(-20, 56); Haystack(-46, 57); Crates(28, -10); Crates(60, 30); Crates(-14, 33);
    }

    void Well(int x, int z)
    {
        Add(Shape.Disc, Cube.Masonry, x - 4, -2, z - 4, x + 4, 2, z + 4); Add(Shape.Disc, Cube.Ice, x - 2, -2, z - 2, x + 2, 1, z + 2); Add(Shape.Disc, Cube.Air, x - 2, 1, z - 2, x + 2, 2, z + 2);
        Box(Cube.Wood, x - 4, 2, z - 1, x - 3, 7, z + 1); Box(Cube.Wood, x + 3, 2, z - 1, x + 4, 7, z + 1); Add(Shape.GableX, Cube.RoofTeal, x - 5, 7, z - 4, x + 5, 11, z + 4);
    }

    /// <summary>The bell tower whose bell fell silent. Its door faces the square.</summary>
    void BellTower(int x, int z)
    {
        Box(Cube.Masonry, x - 8, -4, z - 8, x + 8, 3, z + 8); Box(Cube.Plaster, x - 7, 3, z - 7, x + 7, 44, z + 7); foreach (int a in new[] { x - 7, x + 5 }) foreach (int b in new[] { z - 7, z + 5 }) Box(Cube.Masonry, a, 3, b, a + 2, 34, b + 2);
        Box(Cube.Air, x - 5, 34, z - 8, x + 5, 42, z + 8); Box(Cube.Air, x - 8, 34, z - 5, x + 8, 42, z + 5); Box(Cube.Copper, x - 4, 35, z - 4, x + 4, 37, z + 4); Box(Cube.Copper, x - 3, 37, z - 3, x + 3, 41, z + 3); Box(Cube.Wood, x - 1, 41, z - 7, x + 1, 43, z + 7);
        Box(Cube.Wood, x - 9, 32, z - 9, x + 9, 34, z + 9); Add(Shape.Spire, Cube.RoofOrange, x - 10, 44, z - 10, x + 10, 64, z + 10);
        foreach (int y in new[] { 12, 22 }) { Box(Cube.Glow, x - 1, y, z + 6, x + 1, y + 5, z + 7); Box(Cube.Glow, x + 6, y, z - 1, x + 7, y + 5, z + 1); Box(Cube.Glow, x - 1, y, z - 7, x + 1, y + 5, z - 6); Box(Cube.Glow, x - 7, y, z - 1, x - 6, y + 5, z + 1); }
        Box(Cube.Air, x - 5, 1, z - 5, x + 5, 12, z + 5); Box(Cube.Air, x - 2, 1, z + 5, x + 2, 7, z + 8); Box(Cube.Masonry, x - 2, -1, z + 8, x + 2, 0, z + 10); Box(Cube.Wood, x - 3, 7, z + 7, x + 3, 8, z + 9);
    }

    /// <summary>Plaster or plank walls between dark posts, a steep roof, lit windows, a hearth, a table and a bed.</summary>
    void House(int x, int z, int wide, int deep, int tall, Cube roof, Cube wall, bool alongX, Way door)
    {
        int x0 = x - wide / 2, z0 = z - deep / 2, x1 = x0 + wide, z1 = z0 + deep; Shell(x0, z0, x1, z1, tall, roof, wall, alongX);
        Windows(x0, z0, x1, z1, 4); if (tall > 10) Windows(x0, z0, x1, z1, 9); Door(x0, z0, x1, z1, door, 0);
        int gable = (alongX ? deep : wide) / 2 + 3; Box(Cube.Masonry, x1 - 4, 1, z0 + 1, x1 - 1, tall + gable, z0 + 3); Box(Cube.Glow, x1 - 3, 1, z0 + 3, x1 - 2, 2, z0 + 4);
        Box(Cube.Plaster, x0 + 1, 1, z0 + 1, x0 + 4, 2, z0 + 6); Box(Cube.RoofTeal, x0 + 1, 2, z0 + 3, x0 + 4, 3, z0 + 6); Box(Cube.Wood, x0 + 2, 1, z1 - 4, x0 + 5, 3, z1 - 2);
        // A flower box under a window, and a path to the door.
        var (dx, dz) = Step(door); int ox = dx == 0 ? x : dx > 0 ? x1 : x0 - 1, oz = dz == 0 ? z : dz > 0 ? z1 : z0 - 1;
        if (dz != 0) { Box(Cube.Wood, x + 3, 2, oz, x + 6, 3, oz + 1); Box(Cube.FlowerOrange, x + 3, 3, oz, x + 6, 4, oz + 1); } else { Box(Cube.Wood, ox, 2, z + 3, ox + 1, 3, z + 6); Box(Cube.FlowerWhite, ox, 3, z + 3, ox + 1, 4, z + 6); }
        for (int k = 1; k < 7; k++) Box(Cube.Path, ox + dx * k - (dz != 0 ? 1 : 0), -1, oz + dz * k - (dx != 0 ? 1 : 0), ox + dx * k + (dz != 0 ? 2 : 1), 0, oz + dz * k + (dx != 0 ? 2 : 1));
    }
    static (int, int) Step(Way w) => w switch { Way.North => (0, -1), Way.East => (1, 0), Way.South => (0, 1), _ => (-1, 0) };

    void Shell(int x0, int z0, int x1, int z1, int tall, Cube roof, Cube wall, bool alongX)
    {
        Box(Cube.Masonry, x0, -5, z0, x1, 2, z1); Box(wall, x0, 2, z0, x1, tall, z1); Box(Cube.Plank, x0 + 1, 0, z0 + 1, x1 - 1, 1, z1 - 1); Box(Cube.Wood, x0, tall - 1, z0, x1, tall, z1);
        int span = alongX ? z1 - z0 : x1 - x0, rise = span / 2 + 2;
        Add(alongX ? Shape.GableX : Shape.GableZ, roof, x0 - 2, tall, z0 - 2, x1 + 2, tall + rise, z1 + 2);
        // Gable ends show the wall, not the roof.
        if (alongX) foreach (int a in new[] { x0 - 2, x1 }) Add(Shape.GableX, Cube.Air, a, tall, z0 - 1, a + 2, tall + rise - 2, z1 + 1); else foreach (int b in new[] { z0 - 2, z1 }) Add(Shape.GableZ, Cube.Air, x0 - 1, tall, b, x1 + 1, tall + rise - 2, b + 2);
        if (alongX) foreach (int a in new[] { x0, x1 - 1 }) Add(Shape.GableX, wall, a, tall, z0 - 1, a + 1, tall + rise - 2, z1 + 1); else foreach (int b in new[] { z0, z1 - 1 }) Add(Shape.GableZ, wall, x0 - 1, tall, b, x1 + 1, tall + rise - 2, b + 1);
        Box(Cube.Air, x0 + 1, 1, z0 + 1, x1 - 1, tall, z1 - 1);
        foreach (int a in new[] { x0, x1 - 1 }) foreach (int b in new[] { z0, z1 - 1 }) Box(Cube.Wood, a, 0, b, a + 1, tall, b + 1);
    }
    void Windows(int x0, int z0, int x1, int z1, int y)
    {
        for (int k = x0 + 3; k + 2 < x1; k += 5) { Box(Cube.Glow, k, y, z0, k + 2, y + 3, z0 + 1); Box(Cube.Glow, k, y, z1 - 1, k + 2, y + 3, z1); }
        for (int k = z0 + 3; k + 2 < z1; k += 5) { Box(Cube.Glow, x0, y, k, x0 + 1, y + 3, k + 2); Box(Cube.Glow, x1 - 1, y, k, x1, y + 3, k + 2); }
    }
    /// <summary>Four cubes wide and three metres high, so nobody catches on the frame.</summary>
    void Door(int x0, int z0, int x1, int z1, Way w, int off)
    {
        int x = (x0 + x1) / 2 + off, z = (z0 + z1) / 2 + off;
        switch (w)
        {
            case Way.North or Way.South: { int at = w == Way.South ? z1 - 1 : z0, stone = w == Way.South ? z1 : z0 - 1; Box(Cube.Wood, x - 3, 1, at, x + 3, 8, at + 1); Box(Cube.Air, x - 2, 1, at, x + 2, 7, at + 1); Box(Cube.Masonry, x - 2, -1, stone, x + 2, 0, stone + 1); break; }
            default: { int at = w == Way.East ? x1 - 1 : x0, stone = w == Way.East ? x1 : x0 - 1; Box(Cube.Wood, at, 1, z - 3, at + 1, 8, z + 3); Box(Cube.Air, at, 1, z - 2, at + 1, 7, z + 2); Box(Cube.Masonry, stone, -1, z - 2, stone + 1, 0, z + 2); break; }
        }
    }

    /// <summary>Two floors, a wide door on the square and a porch with benches.</summary>
    void Inn(int x, int z)
    {
        int x0 = x - 14, z0 = z - 9, x1 = x + 14, z1 = z + 9; Shell(x0, z0, x1, z1, 14, Cube.RoofOrange, Cube.Plaster, true); Box(Cube.Wood, x0, 7, z0, x1, 8, z1); Box(Cube.Air, x0 + 1, 7, z0 + 1, x1 - 1, 8, z1 - 1);
        Windows(x0, z0, x1, z1, 3); Windows(x0, z0, x1, z1, 9); Door(x0, z0, x1, z1, Way.South, 0); Box(Cube.Masonry, x0 + 2, 1, z0 + 1, x0 + 6, 28, z0 + 4); Box(Cube.Glow, x0 + 3, 1, z0 + 4, x0 + 5, 3, z0 + 5);
        Box(Cube.RoofTeal, x0 + 3, 8, z1, x1 - 3, 9, z1 + 5); foreach (int k in new[] { x0 + 3, x - 5, x + 4, x1 - 4 }) Box(Cube.Wood, k, 0, z1 + 4, k + 1, 8, z1 + 5); Box(Cube.Plank, x0 + 4, 0, z1 + 1, x - 5, 1, z1 + 3); Box(Cube.Plank, x + 6, 0, z1 + 1, x1 - 4, 1, z1 + 3);
        Box(Cube.Wood, x1 - 9, 1, z0 + 2, x1 - 3, 3, z0 + 4); foreach (var (a, b) in new[] { (x - 2, z - 2), (x + 6, z + 3), (x - 8, z + 3) }) { Box(Cube.Wood, a, 1, b, a + 1, 2, b + 1); Box(Cube.Plank, a - 1, 2, b - 1, a + 2, 3, b + 2); }
        // The hanging sign: a gold mug.
        Box(Cube.Wood, x0 - 4, 10, z1 - 2, x0, 11, z1 - 1); Box(Cube.Glow, x0 - 4, 6, z1 - 2, x0 - 1, 10, z1 - 1);
    }

    /// <summary>An open forge under a roof, joined to a workshop. The anvil stands where customers can see it.</summary>
    void Smithy(int x, int z)
    {
        int x0 = x + 1, z0 = z - 8, x1 = x + 15, z1 = z + 8; Shell(x0, z0, x1, z1, 9, Cube.RoofTeal, Cube.Masonry, false); Windows(x0, z0, x1, z1, 4); Door(x0, z0, x1, z1, Way.West, 0);
        Box(Cube.Masonry, x - 12, -4, z - 8, x + 1, 0, z + 8); Box(Cube.RoofTeal, x - 14, 9, z - 9, x + 1, 10, z + 9); foreach (int b in new[] { z - 8, z + 7 }) { Box(Cube.Wood, x - 13, 0, b, x - 12, 9, b + 1); Box(Cube.Wood, x - 6, 0, b, x - 5, 9, b + 1); }
        Box(Cube.Masonry, x - 6, 0, z + 2, x, 3, z + 7); Box(Cube.Glow, x - 5, 2, z + 3, x - 1, 3, z + 6); Box(Cube.Masonry, x - 5, 3, z + 5, x - 1, 22, z + 7); Box(Cube.Masonry, x - 5, 6, z + 2, x - 1, 8, z + 5);
        Box(Cube.Wood, x - 9, 0, z - 2, x - 7, 1, z); Box(Cube.Stone, x - 10, 1, z - 2, x - 6, 2, z); Box(Cube.Ice, x - 11, 0, z + 4, x - 8, 1, z + 6); Box(Cube.Copper, x - 3, 0, z - 7, x, 2, z - 5); Box(Cube.Wood, x - 12, 3, z - 7, x - 11, 7, z - 2); Box(Cube.Copper, x - 11, 4, z - 6, x - 10, 6, z - 5); Box(Cube.Ice, x - 11, 4, z - 4, x - 10, 7, z - 3);
    }

    /// <summary>Five open stalls under one long thatch, facing the square.</summary>
    void Stables(int x, int z)
    {
        int x0 = x - 18, z0 = z - 7, x1 = x + 18, z1 = z + 6; Shell(x0, z0, x1, z1, 10, Cube.Thatch, Cube.Plank, true); Box(Cube.Soil, x0 + 1, -1, z0, x1 - 1, 0, z1 - 1); Box(Cube.Air, x0 + 1, 0, z0, x1 - 1, 9, z1 - 1);
        for (int k = 0; k <= 5; k++) { int a = Math.Min(x0 + k * 7, x1 - 1); Box(Cube.Wood, a, 0, z0, a + 1, 9, z0 + 1); if (k is > 0 and < 5) Box(Cube.Plank, a, 0, z0 + 1, a + 1, 4, z1 - 1); }
        for (int k = 0; k < 5; k++) { Box(Cube.Thatch, x0 + k * 7 + 2, 0, z1 - 4, x0 + k * 7 + 6, 1 + k % 2, z1 - 1); Box(Cube.Wood, x0 + k * 7 + 2, 2, z1 - 2, x0 + k * 7 + 6, 4, z1 - 1); }
        Box(Cube.Wood, x0 + 6, 0, z0 - 6, x0 + 12, 2, z0 - 3); Box(Cube.Ice, x0 + 7, 1, z0 - 5, x0 + 11, 2, z0 - 4);
    }

    void Stall(int x, int z, Cube awning)
    {
        foreach (int a in new[] { x - 4, x + 3 }) foreach (int b in new[] { z - 3, z + 2 }) Box(Cube.Wood, a, 0, b, a + 1, 6, b + 1);
        Box(Cube.Plank, x - 3, 0, z - 1, x + 3, 2, z + 1); for (int k = 0; k < 5; k++) Box(k % 2 == 0 ? awning : Cube.Plaster, x - 5 + k * 2, 6, z - 4, x - 3 + k * 2, 7, z + 4);
        Box(Cube.Copper, x - 3, 2, z - 1, x - 1, 3, z + 1); Box(Cube.LeafGreen, x, 2, z - 1, x + 1, 3, z + 1); Box(Cube.LeafAutumn, x + 1, 2, z - 1, x + 3, 3, z + 1);
    }
    void Lamp(int x, int z) { Box(Cube.Wood, x, 0, z, x + 1, 7, z + 1); Box(Cube.Glow, x, 7, z, x + 1, 8, z + 1); Box(Cube.Wood, x - 1, 8, z - 1, x + 2, 9, z + 2); }
    /// <summary>A gateway over a road, hung with the town's colours.</summary>
    void Arch(int x, int z, bool acrossX)
    {
        void Part(Cube c, int a0, int y0, int b0, int a1, int y1, int b1) { if (acrossX) Box(c, x + a0, y0, z + b0, x + a1, y1, z + b1); else Box(c, x + b0, y0, z + a0, x + b1, y1, z + a1); }
        foreach (int s in new[] { -11, 8 }) { Part(Cube.Masonry, s, -3, -2, s + 3, 4, 2); Part(Cube.Wood, s + 1, 4, -1, s + 2, 15, 1); }
        Part(Cube.Wood, -12, 14, -1, 12, 16, 1); Part(Cube.RoofOrange, -13, 16, -2, 13, 17, 2); Part(Cube.RoofTeal, -7, 9, 0, -3, 14, 1); Part(Cube.RoofOrange, 3, 9, 0, 7, 14, 1); Part(Cube.Copper, -1, 11, -1, 1, 14, 1);
    }
    void Garden(int x, int z, int half, int deep)
    {
        Box(Cube.Soil, x - half, -1, z - deep, x + half, 0, z + deep); for (int k = z - deep + 1; k < z + deep; k += 3) for (int a = x - half + 1; a < x + half; a += 2) Box((k - z + deep) / 3 % 2 == 0 ? Cube.LeafGreen : Cube.LeafAutumn, a, 0, k, a + 1, 1, k + 1);
        Fence(x - half - 1, z - deep - 1, x + half, z - deep - 1); Fence(x - half - 1, z + deep, x + half, z + deep);
    }
    void Fence(int x0, int z0, int x1, int z1)
    {
        for (int x = x0, z = z0; x <= x1 && z <= z1; x += x1 > x0 ? 4 : 1000, z += z1 > z0 ? 4 : 1000) Box(Cube.Wood, x, 0, z, x + 1, 3, z + 1);
        Box(Cube.Plank, x0, 1, z0, x1 + 1, 2, z1 + 1);
    }
    void Haystack(int x, int z) { Add(Shape.Disc, Cube.Thatch, x - 3, 0, z - 3, x + 3, 3, z + 3); Add(Shape.Disc, Cube.Thatch, x - 2, 3, z - 2, x + 2, 5, z + 2); }
    void Crates(int x, int z) { Box(Cube.Plank, x, 0, z, x + 3, 3, z + 3); Box(Cube.Wood, x + 3, 0, z + 1, x + 5, 2, z + 3); Box(Cube.Wood, x, 3, z, x + 2, 5, z + 2); }
    void Orchard(params ReadOnlySpan<(int X, int Z)> at)
    {
        int n = 0; foreach (var (x, z) in at) { var leaf = n++ % 3 == 2 ? Cube.LeafAutumn : Cube.LeafGreen; Box(Cube.Wood, x - 1, -2, z - 1, x + 1, 9, z + 1); Add(Shape.Disc, leaf, x - 5, 7, z - 5, x + 5, 9, z + 5); Add(Shape.Disc, leaf, x - 6, 9, z - 6, x + 6, 13, z + 6); Add(Shape.Disc, leaf, x - 4, 13, z - 4, x + 4, 15, z + 4); }
    }

    // ---- Snapper Hollow ----
    // A ring of rooms inside a rocky hill, open to the sky: the mouth, the nursery, a fork (spitters' ledge west, egg store east), then the robbers' store or the old larder, then the arena.

    internal static readonly (int X, int Z, int Radius)[] HollowRooms = [(0, -88, 27), (-50, -130, 23), (50, -130, 23), (-90, -182, 20), (90, -182, 20), (0, -196, 42)];
    static readonly (int X0, int Z0, int X1, int Z1)[] HollowTunnels = [(0, -34, 0, -66), (-16, -106, -38, -120), (16, -106, 38, -120), (-62, -148, -80, -168), (62, -148, 80, -168), (-72, -188, -38, -194), (72, -188, 38, -194)];

    void SnapperHollow()
    {
        void Along(int x0, int z0, int x1, int z1, Action<int, int> put) { int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(z1 - z0)) / 3 + 1; for (int k = 0; k <= n; k++) put(x0 + (x1 - x0) * k / n, z0 + (z1 - z0) * k / n); }
        void Lump(Cube c, int x, int z, int r, int y0, int y1) => Add(Shape.Disc, c, x - r, y0, z - r, x + r, y1, z + r);
        // The hill: solid first, in two steps, with a green top.
        foreach (var (x, z, r) in HollowRooms) { Lump(Cube.Stone, x, z, r + 13, -14, 9); Lump(Cube.Moss, x, z, r + 13, 9, 10); }
        foreach (var (a, b, c, d) in HollowTunnels) Along(a, b == -34 ? -44 : b, c, d, (x, z) => { Lump(Cube.Stone, x, z, 16, -14, 11); Lump(Cube.Moss, x, z, 16, 11, 12); });
        foreach (var (x, z, r) in HollowRooms) { Lump(Cube.Stone, x, z, r + 9, 9, 17); Lump(Cube.Meadow, x, z, r + 9, 17, 18); }
        foreach (var (a, b, c, d) in HollowTunnels) Along(a, b == -34 ? -48 : b, c, d, (x, z) => { Lump(Cube.Stone, x, z, 12, 11, 17); Lump(Cube.Meadow, x, z, 12, 17, 18); });
        foreach (var (x, z, r, t) in new[] { (-34, -96, 14, 22), (32, -84, 12, 21), (-44, -176, 15, 24), (46, -188, 14, 23), (-20, -240, 14, 26), (24, -236, 12, 23), (0, -142, 13, 25), (74, -122, 9, 15), (-76, -136, 9, 14) }) { Lump(Cube.Stone, x, z, r, -8, t); Lump(Cube.Meadow, x, z, r - 1, t, t + 1); }
        // The way in, framed by worn stone.
        Box(Cube.Masonry, -12, -3, -48, 12, 17, -33); Box(Cube.Masonry, -15, -3, -38, -9, 22, -31); Box(Cube.Masonry, 9, -3, -38, 15, 22, -31); Box(Cube.Copper, -3, 13, -33, 3, 16, -32); Box(Cube.CaveGlow, -13, 22, -36, -11, 24, -33); Box(Cube.CaveGlow, 11, 22, -36, 13, 24, -33);

        // Hollow it out. Rooms narrow towards the sky, so walls lean over the edge of the floor.
        foreach (var (x, z, r) in HollowRooms) { Lump(Cube.Air, x, z, r, 0, 11); Lump(Cube.Air, x, z, r - 2, 11, 14); Lump(Cube.Air, x, z, r - 5, 14, 40); Lump(Cube.Soil, x, z, r, -2, 0); Lump(Cube.Moss, x, z, r - 6, -1, 0); }
        foreach (var (a, b, c, d) in HollowTunnels) Along(a, b, c, d, (x, z) => { Lump(Cube.Air, x, z, 7, 0, 10); Lump(Cube.Air, x, z, 5, 10, 12); Lump(Cube.Soil, x, z, 7, -2, 0); });
        Box(Cube.Air, -7, 0, -50, 7, 12, -31); Box(Cube.Soil, -7, -2, -50, 7, 0, -31); Box(Cube.Path, -4, -1, -66, 4, 0, -20);
        // Four pillars in the arena: cover from her rush, and what she runs into.
        foreach (var (x, z) in Pillars) { Lump(Cube.Stone, x, z, 5, -2, 2); Lump(Cube.Stone, x, z, 4, 2, 13); Lump(Cube.Moss, x, z, 5, 13, 15); }

        // Fallen rock along the walls, clear of every tunnel mouth.
        foreach (var (x, z, r, t) in new[] { (-23, -84, 4, 4), (-20, -78, 3, 7), (22, -92, 5, 3), (20, -76, 3, 5), (-68, -126, 5, 5), (-64, -142, 4, 3), (-52, -112, 3, 6), (68, -132, 4, 6), (66, -118, 5, 3), (-26, -166, 4, 5), (24, -166, 5, 4), (-104, -172, 4, 4), (104, -194, 5, 5), (-32, -218, 4, 7), (30, -220, 4, 5) }) { Lump(Cube.Stone, x, z, r, 0, t); Lump(Cube.Moss, x, z, r - 1, t, t + 1); }
        // The spitters' ledge.
        Lump(Cube.Stone, -66, -134, 9, 0, 4); Lump(Cube.Moss, -66, -134, 8, 3, 4); Lump(Cube.Stone, -58, -138, 4, 0, 2); Box(Cube.Stone, -58, 0, -132, -55, 1, -127); Box(Cube.Stone, -61, 0, -132, -58, 2, -127); Box(Cube.Stone, -63, 0, -132, -61, 3, -127);

        void Nest(int x, int z, int eggs)
        {
            Lump(Cube.Thatch, x, z, 6, -1, 2); Lump(Cube.Air, x, z, 4, 1, 2); foreach (var (a, b, t) in new[] { (-3, -2, 5), (1, -1, 6), (-2, 1, 4) }.AsSpan(0, eggs)) { Box(Cube.Egg, x + a, 1, z + b, x + a + 3, t, z + b + 3); Box(Cube.Egg, x + a + 1, t, z + b + 1, x + a + 2, t + 1, z + b + 2); }
        }
        Nest(-12, -76, 1); Nest(14, -102, 2); Nest(44, -118, 3); Nest(62, -138, 3); Nest(46, -144, 2); Nest(-12, -231, 3); Nest(2, -233, 3); Nest(15, -230, 2); Nest(-33, -211, 2); Nest(33, -211, 3); Nest(88, -196, 2);
        // West, where the reed bandits keep what they carry out: eggs in crates, a lamp and somewhere to sleep.
        Canvas(-84, -196, true, Cube.LeafGreen); foreach (var (x, z) in new[] { (-98, -174), (-106, -184) }) { Crates(x, z); Box(Cube.Egg, x + 1, 3, z + 1, x + 3, 5, z + 3); } Lamp(-94, -168);
        // Trees along the rim, so the hill reads as a hill from the road.
        foreach (var (x, z, n) in new[] { (49, -208, 0), (37, -230, 1), (-49, -202, 2), (-38, -229, 0), (5, -245, 1), (-33, -76, 2), (34, -98, 0), (-78, -142, 1), (77, -140, 2), (16, -54, 0), (-60, -104, 1), (56, -104, 0) })
        { var leaf = n == 2 ? Cube.LeafAutumn : Cube.LeafGreen; Box(Cube.Wood, x - 1, 8, z - 1, x + 1, 27, z + 1); Lump(leaf, x, z, 4, 25, 27); Lump(leaf, x, z, 6 - n % 2, 27, 31); Lump(leaf, x, z, 3, 31, 33); }
        // Bones of old dinners and glowing caps where the light is poor.
        foreach (var (x, z) in new[] { (8, -78), (-10, -98), (-44, -126), (56, -128), (-14, -180), (18, -212), (6, -168), (78, -178), (92, -172), (98, -186) }) { Box(Cube.Plaster, x, 0, z, x + 4, 1, z + 1); Box(Cube.Plaster, x + 1, 0, z - 1, x + 2, 1, z + 2); }
        foreach (var (x, z, t) in new[] { (-6, -46, 3), (5, -58, 2), (-24, -106, 3), (22, -106, 2), (-32, -114, 2), (30, -119, 3), (-67, -146, 3), (66, -145, 2), (57, -187, 3), (-56, -187, 2), (103, -178, 3), (-86, -165, 2), (-22, -92, 3), (71, -128, 3), (-70, -122, 3) }) { Box(Cube.Plaster, x, 0, z, x + 1, t, z + 1); Box(Cube.CaveGlow, x - 1, t, z - 1, x + 2, t + 1, z + 2); }
    }
    internal static readonly (int X, int Z)[] Pillars = [(-21, -176), (21, -176), (-21, -216), (21, -216)];

    void Mill()
    {
        for (int y = 0; y < 26; y += 5) Add(Shape.Disc, Cube.Masonry, -9 + y / 7, y == 0 ? -4 : y, 6 + y / 7, 9 - y / 7, y + 5, 24 - y / 7);
        Add(Shape.Spire, Cube.RoofOrange, -8, 28, 7, 8, 40, 23); Box(Cube.Plank, -2, 0, 5, 2, 6, 8); Box(Cube.Wood, -1, 23, 2, 1, 25, 8);
        for (int k = 2; k < 17; k++) { Box(Cube.Wood, k, 23 + k / 2, 2, k + 1, 25 + k / 2, 3); Box(Cube.Thatch, k, 25 + k / 2, 2, k + 1, 28 + k / 2, 3); Box(Cube.Wood, -k - 1, 23 - k / 2, 2, -k, 25 - k / 2, 3); Box(Cube.Thatch, -k - 1, 20 - k / 2, 2, -k, 23 - k / 2, 3); Box(Cube.Wood, -k / 2 - 1, 24 + k, 2, -k / 2 + 1, 25 + k, 3); Box(Cube.Thatch, -k / 2 - 4, 24 + k, 2, -k / 2 - 1, 25 + k, 3); Box(Cube.Wood, k / 2 - 1, 23 - k, 2, k / 2 + 1, 24 - k, 3); Box(Cube.Thatch, k / 2 + 1, 23 - k, 2, k / 2 + 4, 24 - k, 3); }
        // Odile's red rope, tied round the brake post beside the door.
        Box(Cube.Wood, -7, -2, 6, -6, 6, 7); RopeRound(-7, 6, 2); RopeRound(-7, 6, 4); Box(Cube.RoofOrange, -9, 0, 5, -8, 3, 6);
    }

    // ---- the valley ----
    // Roads run straight through the middle of each place, so everything stands beside them; a test checks. North is up in the comments.

    /// <summary>One turn of red rope round a post a cube thick.</summary>
    void RopeRound(int x, int z, int y) { Box(Cube.RoofOrange, x - 1, y, z - 1, x + 2, y + 1, z); Box(Cube.RoofOrange, x - 1, y, z + 1, x + 2, y + 1, z + 2); Box(Cube.RoofOrange, x - 1, y, z, x, y + 1, z + 1); Box(Cube.RoofOrange, x + 1, y, z, x + 2, y + 1, z + 1); }
    /// <summary>A sheet of canvas over a ridge, open at both ends.</summary>
    void Canvas(int x, int z, bool alongX, Cube cloth)
    {
        int a = alongX ? 6 : 5, b = alongX ? 5 : 6; Add(alongX ? Shape.GableX : Shape.GableZ, cloth, x - a, 0, z - b, x + a, 8, z + b);
        if (alongX) Box(Cube.Air, x - a, 0, z - 2, x + a, 4, z + 2); else Box(Cube.Air, x - 2, 0, z - b, x + 2, 4, z + b);
    }
    void Reeds(int x, int z) { foreach (var (a, b, t) in new[] { (0, 0, 7), (2, 1, 5), (-2, 1, 6), (1, -2, 8), (-1, 3, 4), (3, -1, 6) }) { Box(Cube.LeafGreen, x + a, 0, z + b, x + a + 1, t, z + b + 1); Box(Cube.Wood, x + a, t, z + b, x + a + 1, t + 2, z + b + 1); } }

    /// <summary>Where every story starts: a fire, Juniper's cart and shelter, and a great deal of clover. The first fight happens here, so the middle stays open.</summary>
    void CloverRest()
    {
        Canvas(13, 29, true, Cube.RoofTeal); Crates(21, 27); Box(Cube.Wood, 9, 0, 20, 15, 2, 22);
        // Her handcart, with the last of the oats.
        Box(Cube.Plank, 27, 2, 18, 36, 3, 24); Box(Cube.Plank, 27, 3, 18, 36, 4, 19); Box(Cube.Plank, 27, 3, 23, 36, 4, 24); Box(Cube.Thatch, 28, 3, 19, 34, 5, 23); foreach (int b in new[] { 17, 24 }) { Box(Cube.Wood, 30, 0, b, 34, 4, b + 1); Box(Cube.Copper, 31, 1, b, 33, 3, b + 1); }
        // Which way is which: the town, the tower and the glade.
        Box(Cube.Wood, 23, -2, -15, 24, 9, -14); Box(Cube.Plank, 17, 6, -15, 23, 8, -14); Box(Cube.Plank, 24, 4, -15, 30, 6, -14); Box(Cube.RoofOrange, 23, 9, -15, 24, 10, -14);
        for (int k = 0; k < 90; k++) { int x = _r.Range(-34, 34), z = _r.Range(-34, 34); if (x * x + z * z is > 60 and < 1100) Box(k % 5 == 0 ? Cube.FlowerViolet : Cube.FlowerWhite, x, 0, z, x + 1, 1, z + 1); }
    }

    /// <summary>Where Odile lived and watched the valley: a tall house with red stairs wound round the outside, all the way to a deck with a little practice bell.</summary>
    void OdilesTower()
    {
        const int x = 24, z = 0, C = 7, R = 11, Side = 9, Deck = Side * 4;
        Box(Cube.Masonry, x - C - 1, -10, z - C - 1, x + C + 1, 1, z + C + 1); Box(Cube.Masonry, x - C, 1, z - C, x + C, 5, z + C); Box(Cube.Plaster, x - C, 5, z - C, x + C, Deck, z + C);
        foreach (int a in new[] { x - C, x + C - 1 }) foreach (int b in new[] { z - C, z + C - 1 }) Box(Cube.Wood, a, 1, b, a + 1, Deck, b + 1);
        // Her room: a stove, a bed with a teal blanket, a table with one biscuit tin.
        Box(Cube.Air, x - C + 1, 1, z - C + 1, x + C - 1, 11, z + C - 1); Box(Cube.Plank, x - C + 1, 0, z - C + 1, x + C - 1, 1, z + C - 1); Box(Cube.Air, x - C, 1, z - 2, x - C + 1, 7, z + 2); Box(Cube.Path, x - C - 6, -1, z - 2, x - C - 1, 0, z + 2); Box(Cube.Wood, x - C - 1, 7, z - 3, x - C, 8, z + 3);
        Box(Cube.Masonry, x + 3, 1, z - 6, x + 6, 11, z - 4); Box(Cube.Glow, x + 4, 1, z - 4, x + 5, 3, z - 3); Box(Cube.Plaster, x + 2, 1, z + 3, x + 6, 2, z + 6); Box(Cube.RoofTeal, x + 2, 2, z + 3, x + 5, 3, z + 6); Box(Cube.Plank, x - 3, 1, z + 4, x, 3, z + 6); Box(Cube.Copper, x - 2, 3, z + 5, x - 1, 4, z + 6);
        foreach (int y in new[] { 16, 26 }) { Box(Cube.Glow, x - 1, y, z - C, x + 1, y + 4, z - C + 1); Box(Cube.Glow, x - 1, y, z + C - 1, x + 1, y + 4, z + C); Box(Cube.Glow, x - C, y, z - 1, x - C + 1, y + 4, z + 1); Box(Cube.Glow, x + C - 1, y, z - 1, x + C, y + 4, z + 1); }
        // The stairs she dyed: one cube up in every two, clockwise from the north-west corner, once round. A red rope runs along the outer edge.
        for (int side = 0; side < 4; side++) for (int k = 0; k < Side; k++)
        {
            int up = side * Side + k + 1, a = -C + k * 2, b = a + 2; var (x0, z0, x1, z1) = side switch { 0 => (a, -R, b, -C), 1 => (C, a, R, b), 2 => (-b, C, -a, R), _ => (-R, -b, -C, -a) };
            Box(Cube.Wood, x + x0, Math.Max(-1, up - 3), z + z0, x + x1, up - 1, z + z1); Box(Cube.RoofOrange, x + x0, up - 1, z + z0, x + x1, up, z + z1);
            if (up < 4) continue; var (r0, s0, r1, s1) = side switch { 0 => (a, -R - 1, b, -R), 1 => (R, a, R + 1, b), 2 => (-b, R, -a, R + 1), _ => (-R - 1, -b, -R, -a) };
            Box(Cube.RoofOrange, x + r0, up + 2, z + s0, x + r1, up + 3, z + s1); if (k % 3 == 0) Box(Cube.Wood, x + r0, up - 3, z + s0, x + r0 + 1, up + 3, z + s0 + 1);
        }
        // The deck, left open on the west where the stairs come up. The landing is its north-west corner.
        Box(Cube.Plank, x - C, Deck - 1, z - R, x + R, Deck, z + R);
        Box(Cube.Wood, x - R, Deck + 2, z - R - 1, x + R + 1, Deck + 3, z - R); Box(Cube.Wood, x + R, Deck + 2, z - R, x + R + 1, Deck + 3, z + R + 1); Box(Cube.Wood, x - C, Deck + 2, z + R, x + R, Deck + 3, z + R + 1); Box(Cube.Wood, x - C - 1, Deck + 2, z - C + 1, x - C, Deck + 3, z + R);
        foreach (var (a, b) in new[] { (-C, -R), (R - 1, -R), (-C, R - 1), (R - 1, R - 1) }) Box(Cube.Wood, x + a, Deck - 1, z + b, x + a + 1, Deck + 12, z + b + 1);
        Box(Cube.Wood, x - C - 2, Deck + 12, z - R - 1, x + R + 1, Deck + 13, z + R + 1); Add(Shape.Spire, Cube.RoofTeal, x - C - 4, Deck + 13, z - R - 3, x + R + 3, Deck + 27, z + R + 3);
        Box(Cube.Wood, x + 2, Deck + 10, z, x + 3, Deck + 12, z + 1); Box(Cube.Copper, x + 1, Deck + 8, z - 1, x + 4, Deck + 10, z + 2); Box(Cube.Copper, x, Deck + 6, z - 2, x + 5, Deck + 8, z + 3); Box(Cube.RoofOrange, x + 2, Deck + 3, z, x + 3, Deck + 6, z + 1);
        // Where she dyed the rope: two tubs, a drying line, and hanks of it.
        foreach (int b in new[] { 4, 11 }) { Add(Shape.Disc, Cube.Wood, -25, 0, b - 3, -19, 3, b + 3); Add(Shape.Disc, Cube.RoofOrange, -24, 2, b - 2, -20, 3, b + 2); }
        foreach (int b in new[] { -8, 16 }) Box(Cube.Wood, -28, 0, b, -27, 8, b + 1); Box(Cube.RoofOrange, -28, 7, -7, -27, 8, 16); for (int b = -5; b < 15; b += 4) Box(Cube.RoofOrange, -28, 3 + (b & 1), b, -27, 7, b + 2);
        Garden(-12, 25, 5, 4); Lamp(13, -6); Crates(14, 14);
    }

    /// <summary>A mound full of stolen shiny things, with a pink-striped post on each side of the way in.</summary>
    void PinkstripeDen()
    {
        for (int k = 0; k < 4; k++) Lump(k == 3 ? Cube.Moss : Cube.Stone, 11, -20 - k, 11 - k * 2, k == 0 ? -3 : k * 4, k * 4 + 4); Box(Cube.Air, 7, 0, -23, 15, 7, -8);
        foreach (var (x, z, r, t) in new[] { (-22, 2, 6, 7), (25, -28, 6, 9), (-24, 16, 4, 4) }) { Lump(Cube.Stone, x, z, r, -4, t); Lump(Cube.Moss, x, z, r - 1, t, t + 1); }
        foreach (int x in new[] { 3, 15 }) for (int k = 0; k < 6; k++) Box(k % 2 == 0 ? Cube.Egg : Cube.Plaster, x, k * 2, x > 9 ? -13 : -11, x + 2, k * 2 + 2, x > 9 ? -11 : -9);
        foreach (var (x, z, eggs) in new[] { (-14, 10, 2), (16, 14, 3) }) { Lump(Cube.Thatch, x, z, 5, -1, 2); Lump(Cube.Air, x, z, 3, 1, 2); for (int k = 0; k < eggs; k++) { int a = x - 3 + k * 2, b = z - 1 + (k & 1) * 2; Box(Cube.Egg, a, 1, b, a + 2, 4, b + 2); } }
        // The hoard: whatever glittered. A cart is lying on its side under it.
        Box(Cube.Plank, 15, 0, 0, 24, 6, 2); Box(Cube.Wood, 16, 1, 2, 20, 5, 3); Box(Cube.Copper, 17, 0, 4, 20, 2, 7); Box(Cube.Glow, 20, 0, 5, 21, 1, 6); Box(Cube.Copper, 18, 2, 5, 19, 3, 6); Box(Cube.Masonry, 22, 0, 4, 24, 1, 8); Crates(-26, 26);
        foreach (var (x, z) in new[] { (9, 22), (-9, 26), (-14, -1) }) { Box(Cube.Plaster, x, 0, z, x + 4, 1, z + 1); Box(Cube.Plaster, x + 1, 0, z - 1, x + 2, 1, z + 2); }
    }

    /// <summary>What is left of the first mill, on the best view in the valley. Its weathervane is a duck.</summary>
    void MillersRise()
    {
        const int x = -19, z = 2; Lump(Cube.Masonry, x, z, 9, -5, 2); Add(Shape.Crumble, Cube.Masonry, x - 8, 2, z - 8, x + 8, 15, z + 8); Lump(Cube.Air, x, z, 5, 2, 16); Lump(Cube.Plank, x, z, 5, 1, 2); Box(Cube.Air, x + 4, 2, z - 2, x + 9, 9, z + 2); Box(Cube.Masonry, x + 9, 0, z - 2, x + 11, 1, z + 2);
        Box(Cube.Wood, x - 1, 2, z - 1, x + 1, 25, z + 1); Box(Cube.Wood, x - 5, 23, z, x + 5, 24, z + 1);
        // The duck, looking west.
        Box(Cube.Glow, x - 3, 25, z - 1, x + 4, 28, z + 1); Box(Cube.Glow, x + 4, 27, z - 1, x + 5, 29, z + 1); Box(Cube.Glow, x - 4, 27, z - 1, x - 1, 31, z + 1); Box(Cube.RoofOrange, x - 7, 28, z - 1, x - 4, 29, z + 1); Box(Cube.Wood, x - 3, 29, z - 2, x - 2, 30, z + 2); Box(Cube.Plaster, x, 26, z - 2, x + 3, 28, z + 2);
        // Two millstones, one flat and one leaning, and a bench to look at the town from.
        Lump(Cube.Stone, 13, 13, 4, 0, 2); Lump(Cube.Air, 13, 13, 1, 1, 2); Box(Cube.Stone, 8, 0, -17, 16, 6, -15); Box(Cube.Stone, 9, 6, -17, 15, 8, -15); Box(Cube.Air, 11, 3, -17, 13, 5, -15);
        Box(Cube.Plank, 18, 1, 4, 20, 2, 12); Box(Cube.Wood, 18, 0, 5, 20, 1, 6); Box(Cube.Wood, 18, 0, 10, 20, 1, 11); Haystack(4, -20);
    }

    /// <summary>Reed huts and punts drawn up out of the wet.</summary>
    void ReedbankCamp()
    {
        foreach (var (x, z, way) in new[] { (-20, 8, 1), (21, -8, -1), (25, 9, -1) })
        {
            Box(Cube.Plank, x - 6, -2, z - 6, x + 6, 1, z + 6); for (int k = 0; k < 4; k++) Lump(k % 2 == 0 ? Cube.Thatch : Cube.Plank, x, z, 6 - k, 1 + k * 3, 4 + k * 3); Lump(Cube.Air, x, z, 4, 1, 7); int door = way > 0 ? x + 3 : x - 7; Box(Cube.Air, door, 1, z - 2, door + 4, 6, z + 2); Box(Cube.Glow, x, 8, z, x + 1, 9, z + 1);
        }
        Boat(-14, 24, true, Cube.LeafGreen); Boat(10, -22, false, Cube.Thatch); NetRack(-24, -12); NetRack(28, 20); Barrel(-12, 14); Barrel(-9, 16); Crates(12, -10);
        foreach (var (x, z) in new[] { (-27, -4), (-28, 18), (27, -20), (16, -26), (-20, -23), (36, 14), (-22, 28) }) Reeds(x, z);
    }

    /// <summary>A weir that kept the river back until the bandits took the gates for firewood. They live on the dry side.</summary>
    void BanditWeir()
    {
        Add(Shape.Crumble, Cube.Masonry, -3, -4, -23, 18, 17, -18); Add(Shape.Crumble, Cube.Masonry, -34, -4, -22, -18, 13, -18);
        foreach (int x in new[] { 0, 8 }) { Box(Cube.Air, x + 1, 0, -23, x + 5, 8, -18); Box(Cube.Wood, x, 0, -22, x + 1, 13, -19); Box(Cube.Wood, x + 5, 0, -22, x + 6, 13, -19); Box(Cube.Wood, x, 12, -21, x + 6, 13, -20); Box(Cube.Copper, x + 2, 12, -23, x + 4, 15, -22); Box(Cube.Copper, x + 1, 13, -23, x + 5, 14, -22); if (x == 0) Box(Cube.Plank, x + 1, 5, -21, x + 5, 12, -20); }
        Box(Cube.Ice, -2, -1, -30, 17, 0, -23); Reeds(4, -28); Reeds(14, -27);
        // The camp: two tents, a watch post with a banner, and stakes facing the road.
        Canvas(-22, -4, false, Cube.Thatch); Canvas(-22, 14, true, Cube.RoofTeal); Canvas(14, 22, true, Cube.Thatch); foreach (int a in new[] { 18, 26 }) foreach (int b in new[] { 4, 12 }) Box(Cube.Wood, a, -2, b, a + 1, 13, b + 1);
        Box(Cube.Plank, 17, 9, 3, 28, 10, 14); Box(Cube.Wood, 17, 12, 3, 28, 13, 4); Box(Cube.Wood, 17, 12, 13, 28, 13, 14); Box(Cube.Wood, 22, 10, 8, 23, 24, 9); Box(Cube.RoofOrange, 23, 17, 8, 30, 23, 9); for (int k = 0; k < 9; k++) Box(Cube.Wood, 16, k, 8, 17, k + 1, 10);
        for (int k = 0; k < 5; k++) { Box(Cube.Wood, -34, -1, -10 + k * 5, -33, 5, -9 + k * 5); Box(Cube.Wood, -33, 3, -10 + k * 5, -32, 7, -9 + k * 5); } Crates(28, 20); Barrel(20, 18); Barrel(-28, 22);
    }

    /// <summary>The start of the Haywain Downs race: an arch, a cart of hay that never raced, and somewhere to shout from.</summary>
    void HaywainStart()
    {
        Banners(); for (int x = -10; x < 10; x += 2) Box((x & 2) == 0 ? Cube.Plaster : Cube.Wood, x, -1, -1, x + 2, 0, 1);
        // The haywain.
        Box(Cube.Plank, -28, 3, 8, -15, 4, 16); Box(Cube.Thatch, -27, 4, 8, -16, 9, 16); Box(Cube.Thatch, -26, 9, 9, -17, 11, 15); Box(Cube.Wood, -15, 3, 11, -8, 4, 13); foreach (int a in new[] { -26, -20 }) foreach (int b in new[] { 7, 16 }) { Box(Cube.Wood, a, 0, b, a + 4, 5, b + 1); Box(Cube.Copper, a + 1, 2, b, a + 3, 3, b + 1); }
        for (int k = 0; k < 3; k++) Box(Cube.Plank, 20 + k * 3, 0, -14, 23 + k * 3, 2 + k * 2, 4); Box(Cube.RoofTeal, 28, 0, -14, 29, 11, 4); foreach (int b in new[] { -14, -5, 3 }) { Box(Cube.Wood, 28, 11, b, 29, 15, b + 1); Box(b == -5 ? Cube.RoofOrange : Cube.Glow, 29, 12, b, 33, 15, b + 1); }
        Haystack(-20, -10); Haystack(-25, -5); Haystack(4, 22); Fence(-32, -18, -32, 6); Fence(-14, 26, 6, 26);
    }

    /// <summary>Burrows in green banks, and the two standing stones that everyone agrees are ears.</summary>
    void HareWarren()
    {
        foreach (var (x, z, r, hx, hz) in new[] { (-20, -10, 9, 1, 0), (22, 8, 8, -1, 0), (-27, 9, 7, 1, 0), (10, 24, 7, 0, -1), (-8, -26, 6, 0, 1), (26, -14, 6, -1, 0) })
        {
            Lump(Cube.Soil, x, z, r, -4, 3); Lump(Cube.Moss, x, z, r, 2, 4); Lump(Cube.Moss, x, z, r - 2, 4, 6); Lump(Cube.Meadow, x, z, r - 4, 6, 7);
            int a = x + hx * (r - 2), b = z + hz * (r - 2); Box(Cube.Air, a - 2, 0, b - 2, a + 2, 3, b + 2); Box(Cube.Soil, a - 1 + hx * 3, 0, b - 1 + hz * 3, a + 1 + hx * 3, 1, b + 1 + hz * 3);
        }
        foreach (int a in new[] { -23, -18 }) { Box(Cube.Stone, a, 4, -11, a + 3, 17, -8); Box(Cube.Egg, a + 1, 8, -8, a + 2, 15, -7); Box(Cube.Stone, a + (a == -23 ? -1 : 1), 14, -11, a + (a == -23 ? 2 : 4), 20, -8); }
        // A vegetable patch somebody planted and then gave up on.
        Box(Cube.Soil, 12, -1, -8, 22, 0, 0); for (int x = 13; x < 22; x += 3) for (int z = -7; z < 0; z += 3) if ((x + z) % 4 != 0) { Box(Cube.RoofOrange, x, 0, z, x + 1, 1, z + 1); Box(Cube.LeafGreen, x, 1, z, x + 1, 2, z + 1); }
    }

    /// <summary>An orchard keeper's house with the roof gone, among trees that still bear. One of them has red rope round it.</summary>
    void OrchardRuin()
    {
        Add(Shape.Crumble, Cube.Masonry, -16, -3, -23, 13, 17, -20); Add(Shape.Crumble, Cube.Masonry, -16, -3, -23, -13, 14, -7); Add(Shape.Crumble, Cube.Masonry, 10, -3, -23, 13, 13, -14); Box(Cube.Plank, -13, -1, -20, 10, 0, -9); Box(Cube.Moss, -11, -1, -16, -6, 0, -10);
        Box(Cube.Masonry, -10, 0, -20, -5, 13, -17); Box(Cube.Air, -9, 0, -18, -6, 4, -17); Box(Cube.Air, 4, 5, -23, 8, 10, -20); Box(Cube.Wood, -13, 11, -12, -2, 12, -11); Box(Cube.Wood, 6, 0, -17, 9, 2, -14);
        Orchard((-15, 17), (15, 16), (-28, 26), (29, 13), (15, 32), (-15, 34), (-29, -12), (28, 28));
        // Tied by Odile, and tied well.
        foreach (int y in new[] { 3, 5 }) { Box(Cube.RoofOrange, 13, y, 14, 17, y + 1, 15); Box(Cube.RoofOrange, 13, y, 17, 17, y + 1, 18); Box(Cube.RoofOrange, 13, y, 15, 14, y + 1, 17); Box(Cube.RoofOrange, 16, y, 15, 17, y + 1, 17); } Box(Cube.RoofOrange, 13, 0, 13, 14, 4, 14); Box(Cube.RoofOrange, 11, 0, 12, 14, 1, 13);
        // A picker's ladder and baskets nobody came back for.
        for (int k = 0; k < 8; k++) Box(Cube.Wood, -20 + k / 2, k, 19, -19 + k / 2, k + 1, 21); foreach (var (x, z) in new[] { (-10, 12), (-9, 24), (20, 22) }) { Lump(Cube.Thatch, x, z, 2, 0, 2); Lump(Cube.RoofOrange, x, z, 1, 2, 3); } Crates(19, 6);
    }

    /// <summary>A hollow under one great red tree, ringed with stones that hold the day's warmth. Emberjacks like it.</summary>
    void EmberGlade()
    {
        const int x = 29, z = -6; Lump(Cube.Wood, x, z, 4, -4, 20); foreach (var (a, b) in new[] { (-6, -1), (4, 3), (-2, 5), (2, -7) }) Box(Cube.Wood, x + a, -3, z + b, x + a + 3, 4, z + b + 3); Box(Cube.Air, x - 4, 0, z - 2, x, 4, z + 2); Box(Cube.Thatch, x - 4, -1, z - 2, x + 1, 0, z + 2);
        foreach (var (a, b, r, y) in new[] { (0, 0, 13, 20), (-7, 5, 8, 17), (7, -5, 8, 18), (5, 7, 7, 23), (-5, -7, 8, 24), (0, 0, 9, 25) }) { Lump(Cube.LeafAutumn, x + a, z + b, r, y, y + 4); Lump(Cube.LeafAutumn, x + a, z + b, r - 3, y + 4, y + 6); }
        foreach (var (a, b, r, t) in new[] { (-22, 6, 3, 5), (-15, -15, 3, 7), (-6, -24, 3, 4), (1, 28, 3, 6), (-8, 23, 2, 4), (25, 14, 3, 5) }) { Lump(Cube.Rust, a, b, r, -3, t); Box(Cube.Glow, a - 1, t - 2, b + r - 1, a + 1, t - 1, b + r); Box(Cube.Glow, a + r - 1, t - 3, b - 1, a + r, t - 1, b); Lump(Cube.Moss, a, b, r - 1, t, t + 1); }
        // A fallen trunk with caps on it.
        Box(Cube.Wood, -28, 0, 17, -13, 4, 21); Box(Cube.Moss, -27, 4, 18, -15, 5, 20); Box(Cube.Air, -14, 1, 18, -13, 3, 20); foreach (int a in new[] { -25, -20 }) { Box(Cube.Plaster, a, 0, 22, a + 1, 2, 23); Box(Cube.RoofOrange, a - 1, 2, 21, a + 2, 3, 24); } LeafPile(20, -20); LeafPile(35, 8);
    }

    /// <summary>The landing below the town: a boat shed, a crane and a deck, all waiting for cargo.</summary>
    void SouthwaterLanding()
    {
        // The shed is open to the road.
        foreach (int a in new[] { 14, 21, 29 }) foreach (int b in new[] { -9, 8 }) Box(Cube.Wood, a, -3, b, a + 1, 11, b + 1); Box(Cube.Plank, 29, 0, -8, 30, 10, 8); Box(Cube.Plank, 14, 0, -9, 30, 5, -8); Add(Shape.GableZ, Cube.RoofTeal, 12, 11, -11, 32, 21, 11); Add(Shape.GableZ, Cube.Air, 14, 11, -9, 30, 18, 9); Box(Cube.Wood, 12, 10, -10, 31, 11, -9); Box(Cube.Wood, 12, 10, 8, 31, 11, 9);
        Boat(22, 2, false, Cube.RoofOrange); Crates(23, -7); Barrel(17, -6);
        // The deck and its crane, on the far side.
        Box(Cube.Plank, -34, 1, -8, -14, 2, 8); foreach (int a in new[] { -34, -24, -15 }) foreach (int b in new[] { -8, 7 }) Box(Cube.Wood, a, -4, b, a + 1, 4, b + 1); Box(Cube.Plank, -14, 0, -3, -12, 1, 3);
        Box(Cube.Wood, -30, 2, -1, -28, 18, 1); Box(Cube.Wood, -30, 16, -1, -17, 18, 1); Box(Cube.Wood, -28, 12, 0, -26, 14, 1); Box(Cube.Wood, -26, 14, 0, -24, 16, 1); Box(Cube.Thatch, -19, 9, 0, -18, 16, 1); Box(Cube.Plank, -21, 6, -2, -16, 9, 3); Barrel(-31, 5); Boat(-32, -13, true, Cube.RoofTeal);
        Box(Cube.Wood, 6, -2, 14, 8, 12, 16); Box(Cube.Plank, 8, 8, 14, 14, 11, 15); Box(Cube.Plank, 1, 5, 14, 6, 8, 15); Lamp(12, 12); NetRack(22, 26);
    }
}
