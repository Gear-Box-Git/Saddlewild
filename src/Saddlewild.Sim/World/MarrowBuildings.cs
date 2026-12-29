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
            case "clover_rest": return true;                                 // the campfire is all it needs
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
    // A ring of rooms inside a rocky hill, open to the sky: the mouth, the nursery, a fork (spitters' ledge west, egg store east), then the arena.

    internal static readonly (int X, int Z, int Radius)[] HollowRooms = [(0, -88, 27), (-50, -130, 23), (50, -130, 23), (0, -196, 42)];
    static readonly (int X0, int Z0, int X1, int Z1)[] HollowTunnels = [(0, -34, 0, -66), (-16, -106, -38, -120), (16, -106, 38, -120), (-40, -146, -26, -168), (40, -146, 26, -168)];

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
        foreach (var (x, z, r, t) in new[] { (-23, -84, 4, 4), (-20, -78, 3, 7), (22, -92, 5, 3), (20, -76, 3, 5), (-68, -126, 5, 5), (-64, -142, 4, 3), (-52, -112, 3, 6), (68, -132, 4, 6), (66, -118, 5, 3), (-38, -190, 4, 5), (38, -200, 5, 4), (-32, -218, 4, 7), (30, -220, 4, 5) }) { Lump(Cube.Stone, x, z, r, 0, t); Lump(Cube.Moss, x, z, r - 1, t, t + 1); }
        // The spitters' ledge.
        Lump(Cube.Stone, -66, -134, 9, 0, 4); Lump(Cube.Moss, -66, -134, 8, 3, 4); Lump(Cube.Stone, -58, -138, 4, 0, 2); Box(Cube.Stone, -58, 0, -132, -55, 1, -127); Box(Cube.Stone, -61, 0, -132, -58, 2, -127); Box(Cube.Stone, -63, 0, -132, -61, 3, -127);

        void Nest(int x, int z, int eggs)
        {
            Lump(Cube.Thatch, x, z, 6, -1, 2); Lump(Cube.Air, x, z, 4, 1, 2); foreach (var (a, b, t) in new[] { (-3, -2, 5), (1, -1, 6), (-2, 1, 4) }.AsSpan(0, eggs)) { Box(Cube.Egg, x + a, 1, z + b, x + a + 3, t, z + b + 3); Box(Cube.Egg, x + a + 1, t, z + b + 1, x + a + 2, t + 1, z + b + 2); }
        }
        Nest(-12, -76, 1); Nest(14, -102, 2); Nest(44, -118, 3); Nest(62, -138, 3); Nest(46, -144, 2); Nest(-12, -231, 3); Nest(2, -233, 3); Nest(15, -230, 2); Nest(-36, -206, 2); Nest(36, -184, 3);
        // Trees along the rim, so the hill reads as a hill from the road.
        foreach (var (x, z, n) in new[] { (49, -208, 0), (37, -230, 1), (-49, -202, 2), (-38, -229, 0), (5, -245, 1), (-33, -76, 2), (34, -98, 0), (-78, -142, 1), (77, -140, 2), (16, -54, 0), (-60, -104, 1), (56, -104, 0) })
        { var leaf = n == 2 ? Cube.LeafAutumn : Cube.LeafGreen; Box(Cube.Wood, x - 1, 8, z - 1, x + 1, 27, z + 1); Lump(leaf, x, z, 4, 25, 27); Lump(leaf, x, z, 6 - n % 2, 27, 31); Lump(leaf, x, z, 3, 31, 33); }
        // Bones of old dinners and glowing caps where the light is poor.
        foreach (var (x, z) in new[] { (8, -78), (-10, -98), (-44, -126), (56, -128), (-14, -180), (18, -212), (6, -168) }) { Box(Cube.Plaster, x, 0, z, x + 4, 1, z + 1); Box(Cube.Plaster, x + 1, 0, z - 1, x + 2, 1, z + 2); }
        foreach (var (x, z, t) in new[] { (-6, -46, 3), (5, -58, 2), (-24, -106, 3), (22, -106, 2), (-32, -114, 2), (30, -119, 3), (-38, -152, 3), (29, -156, 2), (39, -153, 3), (-28, -159, 2), (-22, -92, 3), (71, -128, 3), (-70, -122, 3) }) { Box(Cube.Plaster, x, 0, z, x + 1, t, z + 1); Box(Cube.CaveGlow, x - 1, t, z - 1, x + 2, t + 1, z + 2); }
    }
    internal static readonly (int X, int Z)[] Pillars = [(-21, -176), (21, -176), (-21, -216), (21, -216)];

    void Mill()
    {
        for (int y = 0; y < 26; y += 5) Add(Shape.Disc, Cube.Masonry, -9 + y / 7, y == 0 ? -4 : y, 6 + y / 7, 9 - y / 7, y + 5, 24 - y / 7);
        Add(Shape.Spire, Cube.RoofOrange, -8, 28, 7, 8, 40, 23); Box(Cube.Plank, -2, 0, 5, 2, 6, 8); Box(Cube.Wood, -1, 23, 2, 1, 25, 8);
        for (int k = 2; k < 17; k++) { Box(Cube.Wood, k, 23 + k / 2, 2, k + 1, 25 + k / 2, 3); Box(Cube.Thatch, k, 25 + k / 2, 2, k + 1, 28 + k / 2, 3); Box(Cube.Wood, -k - 1, 23 - k / 2, 2, -k, 25 - k / 2, 3); Box(Cube.Thatch, -k - 1, 20 - k / 2, 2, -k, 23 - k / 2, 3); Box(Cube.Wood, -k / 2 - 1, 24 + k, 2, -k / 2 + 1, 25 + k, 3); Box(Cube.Thatch, -k / 2 - 4, 24 + k, 2, -k / 2 - 1, 25 + k, 3); Box(Cube.Wood, k / 2 - 1, 23 - k, 2, k / 2 + 1, 24 - k, 3); Box(Cube.Thatch, k / 2 + 1, 23 - k, 2, k / 2 + 4, 24 - k, 3); }
    }
}
