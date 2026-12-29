namespace Saddlewild.Sim.World;

/// <summary>The Belltide Sea: its harbour, isles and wrecks, laid out by hand and the same for every seed. data/world/belltide/spots.json names points in them.
/// Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>The first cube above the sand that lies level with the sea, counted from the ground of this place.</summary>
    int Sea => ReachGenerator.WaterCube + 1 - _y;

    /// <summary>True if this place is one of the Belltide Sea's own.</summary>
    bool InBelltide(string id)
    {
        switch (id)
        {
            case "belltide_harbour": Harbour(); return true;
            case "sunkbell_isle": SunkbellIsle(); return true;
            case "long_vesper": LongVesper(); return true;
            case "tidemaw_deep": TidemawDeep(); return true;
            case "lantern_shoals": LanternShoals(); return true;
            case "crab_flats": CrabFlats(); return true;
            case "gull_isle": GullIsle(); return true;
            case "magpie_wreck": Magpie(); return true;
            case "seal_rocks": SealRocks(); return true;
            case "callers_spire": CallersSpire(); return true;
            case "sunken_stair": SunkenStair(); return true;
            case "turtle_strand": TurtleStrand(); return true;
            case "saltwind_point": SaltwindPoint(); return true;
            default: return false;
        }
    }

    // ---- pieces ----

    void Lump(Cube c, int x, int z, int r, int y0, int y1) => Add(Shape.Disc, c, x - r, y0, z - r, x + r, y1, z + r);
    /// <summary>A sea-worn rock with weed on its head and a skirt of sand.</summary>
    void Rock(int x, int z, int r, int tall) { Lump(Cube.Stone, x, z, r, -8, tall * 2 / 3); Lump(Cube.Stone, x + 1, z - 1, Math.Max(1, r - 2), tall * 2 / 3, tall); Lump(Cube.Moss, x + 1, z - 1, Math.Max(1, r - 3), tall, tall + 1); }
    /// <summary>Coral: a stout stem that forks. Solid enough to stop anything that runs into it.</summary>
    void Coral(int x, int z, int tall, Cube c, int foot = 0)
    {
        Lump(Cube.Stone, x, z, 5, foot - 4, foot + 2); Lump(c, x, z, 4, foot + 2, foot + tall); Lump(c, x - 4, z + 1, 2, foot + tall / 2, foot + tall + 4); Lump(c, x + 4, z - 2, 2, foot + tall / 3, foot + tall + 1); Lump(c, x + 1, z + 4, 2, foot + tall / 2, foot + tall + 6); Lump(c, x, z, 2, foot + tall, foot + tall + 3);
    }
    void Lantern(int x, int z, int tall, int foot = 0) { Box(Cube.Wood, x, foot - 4, z, x + 1, foot + tall, z + 1); Box(Cube.Wood, x - 1, foot + tall, z - 1, x + 2, foot + tall + 1, z + 2); Box(Cube.Glow, x - 1, foot + tall + 1, z - 1, x + 2, foot + tall + 4, z + 2); Box(Cube.RoofTeal, x - 2, foot + tall + 4, z - 2, x + 3, foot + tall + 5, z + 3); }
    /// <summary>A rowing boat drawn up on the sand.</summary>
    void Boat(int x, int z, bool alongX, Cube paint)
    {
        void Part(Cube c, int a0, int y0, int b0, int a1, int y1, int b1) { if (alongX) Box(c, x + a0, y0, z + b0, x + a1, y1, z + b1); else Box(c, x + b0, y0, z + a0, x + b1, y1, z + a1); }
        Part(Cube.Plank, -7, 0, -3, 7, 3, 3); Part(paint, -7, 2, -3, 7, 3, 3); Part(Cube.Air, -6, 1, -2, 6, 3, 2); Part(Cube.Plank, 7, 1, -2, 9, 4, 2); Part(Cube.Plank, 9, 2, -1, 10, 5, 1); Part(Cube.Wood, -3, 2, -2, -2, 3, 2); Part(Cube.Wood, 2, 2, -2, 3, 3, 2);
    }
    void NetRack(int x, int z) { foreach (int a in new[] { x - 6, x + 5 }) Box(Cube.Wood, a, 0, z, a + 1, 7, z + 1); Box(Cube.Wood, x - 6, 6, z, x + 6, 7, z + 1); for (int k = x - 5; k < x + 5; k += 2) Box(Cube.Thatch, k, 2 + (k & 3), z, k + 1, 6, z + 1); Box(Cube.RoofOrange, x - 3, 2, z, x - 2, 3, z + 1); Box(Cube.RoofOrange, x + 3, 1, z, x + 4, 2, z + 1); }

    /// <summary>Both sides of a wooden hull along x, open to the sky, with a level floor. The half width and the height may change along it, by at most a cube in each step of two.</summary>
    void Hull(int x0, int x1, Func<int, int> half, Func<int, int> tall)
    {
        for (int x = x0; x < x1; x += 2)
        {
            int w = half(x), t = tall(x); Box(Cube.Plank, x, -1, -w, x + 2, 0, w);
            foreach (int s in new[] { -1, 1 })
            {
                int a = s < 0 ? -w - 3 : w, b = a + 3; Box(Cube.Wood, x, -5, a, x + 2, 3, b); Box(Cube.Plank, x, 3, a, x + 2, t, b); if (t > 11) Box(Cube.RoofTeal, x, 9, a, x + 2, 11, b); if (t > 4) Box(Cube.Wood, x, t - 1, a, x + 2, t, b);
                if (x % 12 == 0) Box(Cube.Wood, x, 0, s < 0 ? a + 3 : a - 1, x + 2, t + 4, s < 0 ? a + 4 : a);          // a rib
            }
        }
    }
    /// <summary>A wall across a hull with a doorway in it.</summary>
    void Bulkhead(int x, int half, int tall, int door) { Box(Cube.Plank, x, 0, -half, x + 2, tall, half); Box(Cube.Wood, x, 0, door - 6, x + 2, 9, door + 6); Box(Cube.Air, x, 0, door - 5, x + 2, 8, door + 5); }
    void Barrel(int x, int z) { Lump(Cube.Plank, x, z, 2, 0, 4); Lump(Cube.Wood, x, z, 2, 1, 2); }

    // ---- places ----

    void Harbour()
    {
        Add(Shape.Disc, Cube.Path, -24, -1, -24, 24, 0, 24); Add(Shape.Disc, Cube.Sand, -14, -1, -14, 14, 0, 14);
        Inn(-40, -8); House(40, -30, 18, 14, 9, Cube.RoofTeal, Cube.Plaster, true, Way.South); House(-34, 40, 16, 14, 9, Cube.Thatch, Cube.Plank, true, Way.East); House(46, 14, 14, 16, 9, Cube.RoofOrange, Cube.Plank, false, Way.West); House(-6, -58, 14, 16, 9, Cube.RoofTeal, Cube.Plank, false, Way.West);
        // The light at the harbour mouth, dark since the bell fell silent.
        for (int y = 0; y < 40; y += 8) Lump(y % 16 == 0 ? Cube.Plaster : Cube.RoofOrange, 40, 50, 8 - y / 14, y == 0 ? -6 : y, y + 8);
        Lump(Cube.Wood, 40, 50, 8, 40, 41); Lump(Cube.Masonry, 40, 50, 4, 41, 46); Add(Shape.Spire, Cube.RoofTeal, 33, 46, 43, 47, 55, 57);
        Boat(-8, 46, true, Cube.RoofTeal); Boat(12, 56, false, Cube.RoofOrange); Boat(-58, 14, false, Cube.RoofTeal); NetRack(16, 34); NetRack(-14, 28); Crates(24, 20); Crates(-22, -26); Barrel(26, -10); Barrel(30, -8); Stall(-20, 16, Cube.RoofTeal); Stall(24, 4, Cube.RoofOrange);
        foreach (var (x, z) in new[] { (17, -14), (-16, -16), (-22, 24), (28, 36), (0, 38) }) Lamp(x, z);
        // Two piers that now end over dry sand, for the tide has not come back.
        foreach (int x in new[] { -46, 74 })
        {
            int deck = Sea + 5; for (int z = 92; z < 190; z += 8) foreach (int a in new[] { x, x + 9 }) Box(Cube.Wood, a, Sea - 18, z, a + 1, deck + 2, z + 1);
            Box(Cube.Plank, x, deck - 1, 88, x + 10, deck, 192); Box(Cube.Wood, x, deck - 2, 88, x + 1, deck - 1, 192); Box(Cube.Wood, x + 9, deck - 2, 88, x + 10, deck - 1, 192); Lantern(x + 4, 188, 7, deck);
        }
    }

    void SunkbellIsle()
    {
        Lump(Cube.Masonry, 0, 0, 30, -1, 0); Lump(Cube.Sand, 0, 0, 24, -1, 0); Lump(Cube.Masonry, 0, 0, 8, -1, 0); Lump(Cube.CaveGlow, 0, 0, 3, -1, 0);
        // The tower sank on one side when the tide left it, so each course stands a little further over than the one below.
        const int z = -40; int Lean(int y) => y / 5; Box(Cube.Masonry, -13, -6, z - 13, 13, 2, z + 13); Box(Cube.Air, -3, 0, z + 8, 3, 8, z + 13);
        for (int y = 0; y < 44; y += 2) { int l = Lean(y); Box(y % 12 < 2 ? Cube.RoofTeal : Cube.Plaster, l - 9, y, z - 9, l + 9, y + 2, z + 9); Box(Cube.Air, l - 6, y, z - 6, l + 6, y + 2, z + 6); }
        Box(Cube.Air, -3, 0, z + 5, 3, 8, z + 13); Box(Cube.Wood, -4, 8, z + 8, 5, 10, z + 10);
        for (int y = 44; y < 62; y += 2) { int l = Lean(y); foreach (int a in new[] { -9, 6 }) foreach (int b in new[] { -9, 6 }) Box(Cube.Masonry, l + a, y, z + b, l + a + 3, y + 2, z + b + 3); }
        { int l = Lean(44); Box(Cube.Wood, l - 10, 43, z - 10, l + 10, 45, z + 10); int m = Lean(62); Box(Cube.Wood, m - 10, 60, z - 10, m + 10, 62, z + 10); Add(Shape.Spire, Cube.RoofTeal, m - 12, 62, z - 12, m + 12, 80, z + 12); }
        // The Sunkbell, with a piece gone from its lip.
        Lump(Cube.Copper, 10, z, 6, 46, 49); Lump(Cube.Copper, 10, z, 5, 49, 53); Lump(Cube.Copper, 11, z, 4, 53, 56); Box(Cube.Wood, 10, 56, z - 1, 12, 60, z + 1); Box(Cube.Air, 5, 46, z + 2, 11, 50, z + 7);
        for (int k = 0; k < 8; k++) { var (x, w) = Round(k, 8, 27); if (w < -20) continue; int t = k % 3 == 0 ? 5 : 13; Lump(Cube.Masonry, x, w, 3, -3, 1); Lump(Cube.Masonry, x, w, 2, 1, t); if (t > 5) Lump(Cube.Masonry, x, w, 3, t, t + 2); }
        Box(Cube.Masonry, 24, 0, 30, 40, 4, 34); Box(Cube.Masonry, -48, 0, 24, -44, 4, 40); Coral(-46, -34, 8, Cube.RoofOrange); Coral(46, -30, 7, Cube.Egg); Rock(50, 28, 7, 9); Rock(-52, 8, 6, 7);
    }

    void LanternShoals()
    {
        // Huts on stilts around a fire, and a wood of lantern poles to steer by.
        foreach (var (x, z, along) in new[] { (-28, -14, true), (22, -26, true), (-22, 26, false) })
        {
            foreach (int a in new[] { -7, 6 }) foreach (int b in new[] { -7, 6 }) Box(Cube.Wood, x + a, -4, z + b, x + a + 1, 13, z + b + 1);
            Box(Cube.Plank, x - 8, 5, z - 8, x + 8, 6, z + 8); Box(Cube.Plank, x - 6, 6, z - 6, x + 6, 12, z + 6); Box(Cube.Air, x - 5, 6, z - 5, x + 5, 12, z + 5); Box(Cube.Air, x - 2, 6, z + 5, x + 2, 11, z + 6); Box(Cube.Glow, x - 6, 8, z - 2, x - 5, 10, z + 2); Box(Cube.Glow, x + 5, 8, z - 2, x + 6, 10, z + 2);
            Add(along ? Shape.GableX : Shape.GableZ, along ? Cube.Thatch : Cube.RoofTeal, x - 8, 12, z - 8, x + 8, 19, z + 8); for (int k = 0; k < 6; k++) Box(Cube.Plank, x - 2, k, z + 18 - k * 2, x + 2, k + 1, z + 20 - k * 2);
        }
        foreach (var (x, z, t) in new[] { (-10, -20, 9), (12, 12, 7), (30, 6, 12), (-36, 8, 10), (4, -36, 13), (34, -8, 8), (-6, 36, 11), (18, 34, 9), (-40, -34, 12), (42, 22, 10) }) Lantern(x, z, t);
        Boat(34, 38, true, Cube.RoofOrange); NetRack(-2, -26); Crates(10, -12); Barrel(-14, 10); Barrel(-12, 14);
    }

    void CrabFlats()
    {
        Lump(Cube.Sand, 0, 0, 46, -1, 0);
        // Shells as big as sheds, some of them lived in.
        void ShellHouse(int x, int z, Cube c) { Lump(c, x, z, 9, -2, 4); Lump(Cube.Plaster, x + 1, z, 7, 4, 7); Lump(c, x + 2, z, 5, 7, 10); Lump(Cube.Plaster, x + 3, z, 3, 10, 12); Lump(Cube.Air, x, z + 1, 6, 0, 5); Box(Cube.Air, x - 4, 0, z + 4, x + 4, 5, z + 10); }
        ShellHouse(-24, -24, Cube.RoofOrange); ShellHouse(26, -14, Cube.Egg); ShellHouse(-22, 24, Cube.Egg);
        foreach (var (x, z, r, t) in new[] { (36, 26, 6, 8), (-42, 0, 6, 6), (8, -40, 7, 10), (12, 40, 5, 5) }) Rock(x, z, r, t);
        foreach (var (x, z) in new[] { (0, -18), (16, 14), (-8, 12), (24, -34) }) { Lump(Cube.Soil, x, z, 5, -1, 0); Lump(Cube.Stone, x, z, 2, -1, 0); }       // holes that something has dug
        Coral(-4, 34, 6, Cube.RoofOrange); Coral(42, 6, 7, Cube.Egg);
    }

    void GullIsle()
    {
        foreach (var (x, z, r, t) in new[] { (-26, -26, 12, 34), (20, -30, 9, 24), (34, 8, 8, 18), (-36, 14, 9, 22) }) { Rock(x, z, r, t); Lump(Cube.Thatch, x + 1, z - 1, 5, t + 1, t + 3); Lump(Cube.Air, x + 1, z - 1, 3, t + 2, t + 3); Box(Cube.Egg, x, t + 2, z - 1, x + 2, t + 4, z + 1); }
        foreach (var (x, z) in new[] { (-6, -22), (14, 14), (-16, 28), (26, 30) }) { Lump(Cube.Thatch, x, z, 4, 0, 1); Lump(Cube.Air, x, z, 2, 0, 1); Box(Cube.Egg, x - 1, 0, z - 1, x + 1, 2, z + 1); }
        // The counter's hut, with a slate of tallies beside the door.
        House(-2, -40, 12, 10, 8, Cube.Thatch, Cube.Plank, true, Way.South); Box(Cube.Wood, 8, 0, -32, 9, 7, -31); Box(Cube.Wood, 15, 0, -32, 16, 7, -31); Box(Cube.Stone, 9, 2, -32, 15, 7, -31); foreach (int k in new[] { 10, 12, 14 }) Box(Cube.Plaster, k, 3, -31, k + 1, 6, -30);
    }

    void Magpie()
    {
        // She lies with her back broken, hung all over with whatever shone.
        for (int x = -40; x < 38; x += 2)
        {
            if (x is >= -4 and < 8) continue; int w = Math.Min(10, Math.Min((x + 48) / 2, (44 - x) / 2)), t = x < -4 ? 12 + (-x - 4) / 8 : 10 - (x - 8) / 8;
            Box(Cube.Plank, x, -3, -w - 14, x + 2, 0, w - 14); foreach (int s in new[] { -1, 1 }) { int a = s < 0 ? -w - 2 : w; Box(Cube.Wood, x, -3, a - 14, x + 2, 3, a - 12); Box(x / 2 % 5 == 0 ? Cube.Glow : Cube.Plank, x, 3, a - 14, x + 2, t, a - 12); }
        }
        Box(Cube.Wood, -20, 0, -15, -18, 44, -13); Box(Cube.Wood, -32, 32, -15, -6, 33, -13); Box(Cube.Plaster, -30, 18, -14, -9, 32, -13); Box(Cube.Air, -24, 20, -14, -19, 26, -13); Box(Cube.Copper, -21, 44, -16, -17, 47, -12); Box(Cube.Wood, 18, 0, 2, 20, 3, 34);
        foreach (var (x, z) in new[] { (-2, 10), (6, -6), (-20, 16), (28, 22) }) { Lump(Cube.Copper, x, z, 3, 0, 1); Lump(Cube.Glow, x, z, 2, 1, 2); Box(Cube.Ice, x - 1, 2, z, x, 3, z + 1); }
        Rock(-40, 26, 7, 10); Rock(40, -32, 8, 12); Coral(36, 34, 7, Cube.RoofOrange); Crates(-34, 6); Barrel(12, 20);
    }

    void SealRocks()
    {
        foreach (var (x, z, r, t) in new[] { (-24, -22, 13, 4), (-28, -26, 8, 8), (20, -26, 12, 3), (28, 14, 13, 5), (33, 18, 7, 10), (-20, 26, 11, 3), (-40, 6, 7, 14), (2, -42, 7, 12) }) { Lump(Cube.Stone, x, z, r, -6, t - 1); Lump(Cube.Moss, x, z, r - 1, t - 1, t); for (int k = 1; k < t; k++) Lump(Cube.Stone, x, z, r + (t - k), -6, k); }
        Lump(Cube.Sand, 0, 0, 12, -1, 0); Coral(4, 38, 6, Cube.Egg);
    }

    void CallersSpire()
    {
        for (int k = 0; k < 9; k++) { int y = k * 8, r = 17 - k * 3 / 2; Lump(k % 3 == 2 ? Cube.Moss : Cube.Stone, k % 2, -26 - k % 3, r, k == 0 ? -8 : y, y + 8); if (k % 2 == 1) Lump(Cube.CaveGlow, k % 2, -26 - k % 3, r + 1, y + 3, y + 4); }
        // Seven stones that hum when the tide turns, and the pool the callers stand around.
        for (int k = 0; k < 7; k++) { var (x, z) = Round(k * 2 + 1, 16, 24); z += 14; if (z < -6) continue; Box(Cube.Stone, x - 2, -3, z - 2, x + 2, 11 + k % 3 * 3, z + 2); Box(Cube.CaveGlow, x - 2, 6, z - 2, x + 2, 7, z + 2); }
        Lump(Cube.Masonry, 0, 14, 10, -1, 0); Lump(Cube.CaveGlow, 0, 14, 6, -1, 0); Coral(-40, -6, 9, Cube.RoofOrange); Coral(38, -12, 8, Cube.Egg);
    }

    void SunkenStair()
    {
        Lump(Cube.Masonry, 4, 0, 26, -1, 0);
        // A flight as wide as a street that goes down into the sea and does not stop.
        for (int k = 0; k < 44; k++) { int x = -18 - k * 2, y = -k / 2 * 1 - k / 2; Box(Cube.Air, x - 2, y, -9, x, 8, 9); Box(k % 6 == 5 ? Cube.RoofTeal : Cube.Masonry, x - 2, y - 5, -9, x, y, 9); foreach (int z in new[] { -12, 9 }) Box(Cube.Masonry, x - 2, y - 5, z, x, y + 3, z + 3); }
        foreach (int x in new[] { -20, -44, -68 }) foreach (int z in new[] { -13, 9 }) { int y = x == -20 ? 0 : x == -44 ? -12 : -24; Box(Cube.Masonry, x - 2, y - 6, z, x + 2, y + 24, z + 4); Box(Cube.Copper, x - 3, y + 24, z - 1, x + 3, y + 26, z + 5); Box(Cube.CaveGlow, x - 1, y + 26, z + 1, x + 1, y + 28, z + 3); }
        Add(Shape.Crumble, Cube.Masonry, 26, -3, -22, 29, 14, 22); Box(Cube.Air, 26, 0, -7, 29, 14, 13); Box(Cube.Masonry, 0, 0, -3, 6, 3, 3); Box(Cube.Copper, 1, 3, -2, 5, 4, 2);
    }

    void TurtleStrand()
    {
        // Old shells, gone green, that people have walked round for longer than there has been a road.
        void Dome(int x, int z, int r) { for (int k = 0; k < r; k += 2) Lump(k % 4 == 0 ? Cube.Moss : Cube.LeafGreen, x, z, r - k * k / (r + 2), k == 0 ? -3 : k, k + 2); }
        Dome(-24, -18, 14); Dome(24, -22, 10); Dome(26, 20, 8);
        foreach (var (x, z) in new[] { (-6, 14), (4, 20), (-14, 26), (12, 8) }) { Lump(Cube.Sand, x, z, 4, 0, 1); Box(Cube.Egg, x - 1, 1, z - 1, x + 1, 2, z + 1); }
        Boat(-30, 22, true, Cube.RoofTeal); Lantern(-8, -26, 8); Lantern(12, -28, 8); House(0, -36, 14, 12, 8, Cube.Thatch, Cube.Plank, true, Way.South);
    }

    void TidemawDeep()
    {
        // The pool itself is part of the land. Coral stands in it for cover, and to run into; the rim is rock except where the bank of sand comes in from the north.
        foreach (var (x, z) in DeepCorals) Coral(x, z, 9, x * z > 0 ? Cube.RoofOrange : Cube.Egg, Sea - 2);
        for (int k = 0; k < 16; k++) { var (x, z) = Round(k, 16, 90); if (z < -60) continue; Rock(x, z, 8 + k % 3, 8 + k * 5 % 9); }
        foreach (int x in new[] { -15, 12 }) { Box(Cube.Masonry, x, -6, -94, x + 4, 16, -90); Box(Cube.Copper, x - 1, 16, -95, x + 5, 18, -89); Box(Cube.CaveGlow, x + 1, 18, -93, x + 3, 20, -91); }
        // What is left of others who came to ask it to move.
        Box(Cube.Plank, 52, Sea - 3, 20, 74, Sea + 4, 24); Box(Cube.Wood, 60, Sea - 3, 21, 62, Sea + 22, 23); Box(Cube.Plank, -72, Sea - 3, -14, -56, Sea + 3, -10);
    }
    /// <summary>Cubes from the middle of Tidemaw Deep.</summary>
    internal static readonly (int X, int Z)[] DeepCorals = [(-30, -20), (30, -20), (-26, 30), (28, 28)];

    // ---- the Long Vesper ----
    // A great ferry broken in three on a reef. West to east: the bow, a gully, the hold with a yard on either side of it, a second gully, the stern.

    void LongVesper()
    {
        Lump(Cube.Sand, 0, 0, 92, -1, 0);
        // The reef that shuts the gullies and the yards in.
        foreach (var (x, z, r, t) in new[] { (-40, -26, 9, 13), (-34, -32, 8, 17), (-40, 27, 9, 14), (-32, 32, 8, 16), (30, -30, 9, 15), (38, -34, 8, 18), (30, 31, 9, 14), (39, 35, 8, 17),
            (-28, -44, 8, 15), (-22, -54, 9, 18), (-10, -62, 9, 15), (2, -64, 8, 17), (14, -60, 9, 16), (24, -52, 8, 15), (29, -41, 8, 18), (-27, 44, 8, 16), (-20, 55, 9, 14), (-8, 62, 9, 18), (5, 63, 8, 15), (17, 58, 9, 17), (26, 49, 8, 14), (30, 41, 7, 16) }) Rock(x, z, r, t);

        // The bow. Its nose is stove in: that is the way in.
        Hull(-84, -44, x => Math.Min(17, 7 + (x + 84) / 2), x => 14 + Math.Max(0, (-60 - x) / 3)); Box(Cube.Wood, -96, 12, -2, -80, 15, 2); Box(Cube.Copper, -99, 11, -3, -95, 16, 3); Box(Cube.Path, -96, -1, -5, -84, 0, 5);
        Box(Cube.Wood, -64, 0, -1, -62, 30, 1); Box(Cube.Wood, -70, 24, -1, -54, 25, 1); Box(Cube.Plaster, -69, 15, 0, -57, 24, 1);
        Crates(-58, -14); Crates(-54, 9); Barrel(-74, 8); Barrel(-50, -12); Lump(Cube.CaveGlow, -52, 13, 2, 0, 1);

        // The hold: three bays, with doors to the yards.
        Hull(-24, 24, _ => 20, x => x > 8 ? 13 : 16); Bulkhead(-24, 20, 12, 8); Bulkhead(22, 20, 11, -9); Box(Cube.Plank, -8, 0, -20, -6, 8, -4); Box(Cube.Plank, 6, 0, 4, 8, 8, 20);
        foreach (int s in new[] { -1, 1 }) { int a = s < 0 ? -24 : 19; Box(Cube.Wood, -8 + s * 6, 0, a, 6 + s * 6, 10, a + 5); Box(Cube.Air, -6 + s * 6, 0, a, 4 + s * 6, 8, a + 5); Box(Cube.Plank, -6 + s * 6, -1, a, 4 + s * 6, 0, a + 5); }
        Crates(-20, 12); Crates(-16, -16); Crates(12, 14); Crates(0, -16); Barrel(14, -14); Barrel(18, -16); Barrel(-2, 14); Box(Cube.Wood, 0, 0, -1, 2, 34, 1); Box(Cube.Wood, -9, 26, -1, 12, 27, 1); Box(Cube.Plaster, -7, 18, 0, 9, 26, 1); Box(Cube.Air, 1, 20, 0, 5, 24, 1);
        // The captain's cabin fell into the north yard whole; the galley into the south one.
        Box(Cube.Plank, -4, 0, -54, 14, 9, -42); Box(Cube.Air, -2, 0, -52, 12, 8, -42); Box(Cube.Glow, -4, 3, -50, -3, 6, -46); Box(Cube.Wood, 0, 0, -51, 7, 3, -49); Box(Cube.Plaster, 2, 3, -51, 5, 4, -50); Add(Shape.GableX, Cube.RoofTeal, -6, 9, -56, 16, 14, -41);
        Box(Cube.Masonry, -10, 0, 46, -2, 5, 52); Box(Cube.Glow, -8, 1, 45, -4, 3, 46); Coral(14, 48, 6, Cube.Egg); Barrel(6, 54); Barrel(9, 52); Coral(-16, -44, 5, Cube.RoofOrange);

        // The stern: the widest part, where her own small bell still hangs.
        Hull(42, 88, x => x < 74 ? 26 : 26 - (x - 74) / 2, x => 14 + Math.Max(0, (x - 66) / 2)); Bulkhead(42, 26, 12, 6); Box(Cube.Plank, 86, -4, -21, 89, 26, 21); foreach (int z in new[] { -14, -4, 6 }) Box(Cube.Glow, 86, 10, z, 87, 17, z + 7);
        Box(Cube.Wood, 78, 0, -4, 80, 14, -3); Box(Cube.Wood, 78, 0, 3, 80, 14, 4); Box(Cube.Wood, 78, 13, -4, 80, 15, 4); Box(Cube.Copper, 77, 8, -2, 81, 10, 2); Box(Cube.Copper, 78, 10, -1, 80, 13, 1);
        foreach (var (x, z) in new[] { (54, -17), (56, 18), (72, -19), (70, 20) }) { Barrel(x, z); Barrel(x + 4, z + 1); } foreach (int z in new[] { -12, 12 }) Lump(Cube.Wood, 60, z, 3, 0, 12);
        foreach (var (x, z) in new[] { (-80, 4), (-46, 4), (-32, -10), (-32, 12), (18, 10), (32, -8), (34, 10), (48, -20), (82, 14), (82, -14), (0, 36), (4, -32) }) { Box(Cube.Plaster, x, 0, z, x + 1, 2, z + 1); Box(Cube.CaveGlow, x - 1, 2, z - 1, x + 2, 3, z + 2); }
    }

    /// <summary>The start of the Saltwind Mile: the arch, a stand nobody has sat in, and the cup.</summary>
    void SaltwindPoint()
    {
        Banners(); for (int x = -10; x < 10; x += 2) Box((x & 2) == 0 ? Cube.Plaster : Cube.RoofTeal, x, -1, -1, x + 2, 0, 1);
        for (int k = 0; k < 3; k++) Box(Cube.Plank, -23 - k * 3, 0, -8, -20 - k * 3, 2 + k * 2, 12); foreach (int b in new[] { -8, 2, 11 }) { Box(Cube.Wood, -30, 0, b, -29, 14, b + 1); Box(b == 2 ? Cube.RoofOrange : Cube.RoofTeal, -36, 10, b, -30, 14, b + 1); }
        // The cup, on a plinth of driftwood and stone.
        Box(Cube.Masonry, 14, -1, 10, 20, 2, 16); Box(Cube.Plank, 15, 2, 11, 19, 3, 15); Box(Cube.Glow, 16, 3, 12, 18, 4, 14); Box(Cube.Glow, 15, 5, 11, 19, 8, 15); Box(Cube.Air, 16, 7, 12, 18, 8, 14); Box(Cube.Glow, 16, 4, 12, 18, 5, 14); Box(Cube.Glow, 14, 6, 12, 15, 7, 14); Box(Cube.Glow, 19, 6, 12, 20, 7, 14);
        // Course marks along the sand, a weathersock, and a boat Merrin sleeps under.
        for (int k = 0; k < 4; k++) { int x = 8 + k * 9, z = 24 + k * 5; Box(Cube.Wood, x, -2, z, x + 1, 8, z + 1); Box(k % 2 == 0 ? Cube.RoofOrange : Cube.Plaster, x + 1, 5, z, x + 5, 8, z + 1); }
        Box(Cube.Wood, 26, -2, -2, 27, 20, -1); for (int k = 0; k < 4; k++) Box(k % 2 == 0 ? Cube.RoofOrange : Cube.Plaster, 27 + k * 3, 17, -3, 30 + k * 3, 20 - k / 2, 0);
        Box(Cube.Plank, -26, 3, 20, -12, 6, 26); Box(Cube.RoofTeal, -26, 3, 20, -12, 4, 26); Box(Cube.Air, -25, 0, 21, -13, 5, 25); foreach (int a in new[] { -26, -13 }) foreach (int b in new[] { 20, 25 }) Box(Cube.Wood, a, 0, b, a + 1, 3, b + 1); Rock(30, 12, 5, 6); Rock(-20, -22, 6, 8); Barrel(-14, 16);
    }
}
