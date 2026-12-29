namespace Saddlewild.Sim.World;

/// <summary>What stands in Fernreach. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.
/// The same for every seed, so data/world/fernreach can name points in it. Roads meet in the middle of every place, so that is left open.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InFernreach(string id)
    {
        switch (id)
        {
            case "amberfall": Amberfall(); return true;
            case "cracked_bell": CrackedBell(); return true;
            case "stag_stones": StagStones(); return true;
            case "mushroom_ring": MushroomRing(); return true;
            case "owl_stair": OwlStair(); return true;
            case "honeycomb_den": Honeycomb(); return true;
            case "leafcutter_camp": Leafcutters(); return true;
            case "hushwing_roost": Roost(); return true;
            case "fallen_giant": FallenGiant(); return true;
            case "rustle_gate": Banners(); Haystack(-17, 12); Haystack(18, 10); Crates(16, -12); Fence(-20, -10, -20, 6); Fence(20, -8, 20, 6); return true;
            case "odiles_hideaway": Hideaway(); return true;
            case "bramble_court": BrambleCourt(); return true;
            case "thornworks": Thornworks(); return true;
            default: return false;
        }
    }

    /// <summary>A round clump, the building block of hedges, hills and crowns.</summary>
    void Clump(Cube c, int x, int z, int r, int y0, int y1) => Add(Shape.Disc, c, x - r, y0, z - r, x + r, y1, z + r);
    void LeafPile(int x, int z) { Clump(Cube.LeafAutumn, x, z, 4, 0, 1); Clump(Cube.LeafAutumn, x, z, 3, 1, 2); Clump(Cube.RoofOrange, x + 1, z, 1, 2, 3); }
    /// <summary>Thorn: dark hedge with a paler, uneven top and a few red hips.</summary>
    void Thorn(int x, int z, int r, int tall)
    {
        Clump(Cube.Pine, x, z, r, -2, tall); Clump(Cube.Moss, x, z, r - 1, tall, tall + 1); int k = Math.Abs(x * 7 + z * 3) % 4;
        Box(Cube.RoofOrange, x - r + 1, 2 + k, z, x - r + 2, 3 + k, z + 1); Box(Cube.RoofOrange, x + k - 1, 5, z + r - 1, x + k, 6, z + r); Box(Cube.RoofOrange, x - k + 1, 4, z - r, x - k + 2, 5, z - r + 1);
    }

    /// <summary>The last village before the deep wood: three houses, a forge, a stall and one very good fire.</summary>
    void Amberfall()
    {
        Clump(Cube.Path, 0, 0, 15, -1, 0); Clump(Cube.Masonry, 0, 0, 3, -1, 0);
        House(-12, -28, 14, 14, 9, Cube.RoofOrange, Cube.Plank, true, Way.South); House(28, -6, 16, 18, 12, Cube.Thatch, Cube.Plaster, false, Way.West); House(-27, -2, 14, 14, 9, Cube.RoofOrange, Cube.Plaster, false, Way.East);
        Smithy(-10, 32); Stall(24, 17, Cube.RoofOrange);
        // Maud's handbells, one of every size, on a rail by her door.
        Box(Cube.Wood, -2, 0, -24, -1, 7, -23); Box(Cube.Wood, 9, 0, -24, 10, 7, -23); Box(Cube.Wood, -2, 7, -24, 10, 8, -23); for (int k = 0; k < 3; k++) Box(Cube.Copper, k * 3, 6 - k, -24, k * 3 + 1 + k / 2, 7, -23);
        foreach (var (x, z) in new[] { (14, -14), (-16, 13), (18, 10), (4, 17) }) Lamp(x, z);
        LeafPile(-20, -14); LeafPile(34, 14); LeafPile(-34, -14); Garden(6, -34, 6, 4); Fence(20, -20, 36, -20); Crates(12, 24);
        Orchard((-34, -26), (-36, 34), (38, 30)); Haystack(-36, 26);
    }

    /// <summary>The forest bell, down from its frame and split. Nothing hangs inside it.</summary>
    void CrackedBell()
    {
        foreach (int s in new[] { -17, 14 }) { Box(Cube.Masonry, s - 1, -3, 18, s + 4, 3, 26); Box(Cube.Wood, s, 3, 20, s + 3, 38, 24); Box(Cube.Moss, s - 1, 3, 19, s + 4, 4, 25); Box(Cube.Copper, s, 26, 20, s + 3, 27, 24); }
        Box(Cube.Wood, -20, 36, 20, -4, 40, 24); Box(Cube.Wood, 6, 36, 20, 20, 40, 24); Box(Cube.Wood, -5, 33, 21, -2, 37, 23); Box(Cube.RoofOrange, 8, 25, 21, 9, 36, 22);   // the beam broke; a red rope end still hangs from it
        Clump(Cube.Soil, 0, 22, 13, -1, 0);
        for (int y = 0, r = 11; y < 17; y++) { if (y is 3 or 5 or 9 or 13 or 15) r--; Clump(y is 2 or 8 ? Cube.RoofOrange : Cube.Copper, 0, 22, r, y, y + 1); if (y < 15) Clump(Cube.Air, 0, 22, r - 2, y, y + 1); }
        Box(Cube.Copper, -2, 17, 20, 2, 19, 24);
        // The split, wide enough to walk in by.
        Box(Cube.Air, -3, 0, 9, 3, 8, 17); Box(Cube.Air, -2, 8, 10, 1, 11, 18); Box(Cube.Air, 0, 11, 11, 1, 15, 18); Box(Cube.Copper, -7, 0, 7, -5, 3, 9);
        // The keepers' lean-to, and stones set out for people who used to come and listen.
        Add(Shape.GableX, Cube.Thatch, -30, 0, -14, -16, 9, -2); Box(Cube.Air, -28, 0, -10, -16, 5, -6); Lamp(-14, -14); Lamp(12, 14);
        foreach (var (x, z) in new[] { (-10, 14), (10, 27), (-24, 10), (-9, 29), (6, 30), (-3, 31) }) { Box(Cube.Stone, x, -1, z, x + 3, 1, z + 2); Box(Cube.Moss, x, 1, z, x + 2, 2, z + 2); }
        LeafPile(-22, 2); LeafPile(25, 4);
    }

    /// <summary>A ring of stones about a stone stag, antlers and all.</summary>
    void StagStones()
    {
        foreach (var (x, z, t) in new[] { (17, -11, 11), (19, 4, 14), (13, 15, 9), (-2, -20, 12), (9, -19, 8), (-12, 13, 13), (-7, 19, 10), (-19, -5, 15) }) { Box(Cube.Stone, x - 2, -3, z - 2, x + 2, t, z + 2); Box(Cube.Moss, x - 2, t, z - 1, x + 1, t + 1, z + 2); Box(Cube.CaveGlow, x - 1, t / 2, z - 3, x + 1, t / 2 + 2, z - 2); }
        const int X = 10, Z = -5; Clump(Cube.Masonry, X, Z, 6, -2, 1);
        foreach (var (a, b) in new[] { (-2, -4), (1, -4), (-2, 3), (1, 3) }) Box(Cube.Stone, X + a, 1, Z + b, X + a + 1, 7, Z + b + 1);
        Box(Cube.Stone, X - 2, 7, Z - 5, X + 2, 11, Z + 4); Box(Cube.Moss, X - 2, 11, Z - 4, X + 1, 12, Z + 2); Box(Cube.Stone, X - 1, 9, Z + 3, X + 1, 16, Z + 6); Box(Cube.Stone, X - 1, 14, Z + 5, X + 1, 17, Z + 9);
        foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) { int x = X + s * (2 + k * 2) - 1; Box(Cube.Wood, x, 16 + k * 2, Z + 4, x + 2, 18 + k * 2, Z + 5); Box(Cube.Wood, x, 18 + k * 2, Z + 4 + k % 2, x + 1, 21 + k * 2, Z + 5 + k % 2); }
    }

    void MushroomRing()
    {
        for (int k = 0; k < 8; k++)
        {
            var (x, z) = Round(k, 8, 17); int t = 6 + k * 5 % 7; if (k is 2 or 7) t = 4;            // two small ones beside the roads
            Box(Cube.Plaster, x - 1, 0, z - 1, x + 1, t, z + 1); Clump(Cube.RoofOrange, x, z, 4, t, t + 2); Clump(Cube.RoofOrange, x, z, 2, t + 2, t + 3); Box(Cube.Plaster, x - 3, t + 1, z - 1, x - 2, t + 2, z + 1); Box(Cube.Plaster, x + 1, t + 2, z, x + 2, t + 3, z + 1);
        }
        // The big one, with a door somebody gave up on.
        Clump(Cube.Plaster, 14, 13, 4, -1, 14); Clump(Cube.RoofOrange, 14, 13, 11, 13, 16); Clump(Cube.RoofOrange, 14, 13, 9, 16, 19); Clump(Cube.RoofOrange, 14, 13, 5, 19, 21); Clump(Cube.CaveGlow, 14, 13, 9, 12, 13);
        foreach (var (a, b) in new[] { (8, 9), (19, 8), (10, 19), (18, 17) }) Box(Cube.Plaster, a, 18, b, a + 2, 19, b + 2); Box(Cube.Wood, 12, 0, 8, 16, 7, 10); Box(Cube.Copper, 15, 3, 7, 16, 4, 8);
        foreach (var (x, z) in new[] { (-6, -4), (5, -7), (-3, 6), (7, 3) }) { Box(Cube.Plaster, x, 0, z, x + 1, 1, z + 1); Box(Cube.CaveGlow, x - 1, 1, z - 1, x + 2, 2, z + 2); }
    }

    /// <summary>A stair that winds twice round a pillar and stops in the air. Owls find that very sensible.</summary>
    void OwlStair()
    {
        const int X = -1, Z = 18; Clump(Cube.Masonry, X, Z, 13, -4, 0); Clump(Cube.Masonry, X, Z, 4, 0, 40);
        foreach (int y in new[] { 9, 19, 29 }) Clump(Cube.Moss, X, Z, 5, y, y + 1);
        for (int k = 0; k <= 34; k++) { var (a, b) = Round((k + 11) % 16, 16, 8); Box(Cube.Masonry, X + a - 3, Math.Max(-2, k - 3), Z + b - 3, X + a + 3, k + 1, Z + b + 3); if (k % 5 == 2) Box(Cube.Moss, X + a - 3, k, Z + b - 3, X + a, k + 1, Z + b + 1); }
        Clump(Cube.Masonry, X, Z, 9, 33, 35); Clump(Cube.Air, X, Z, 9, 35, 41); Clump(Cube.Thatch, X, Z, 6, 35, 36);
        // Two owls of stone keep the first step.
        foreach (int x in new[] { -17, 13 }) { Box(Cube.Stone, x, -2, 3, x + 4, 7, 7); Box(Cube.Stone, x, 7, 3, x + 1, 9, 5); Box(Cube.Stone, x + 3, 7, 3, x + 4, 9, 5); Box(Cube.Glow, x, 5, 2, x + 1, 6, 3); Box(Cube.Glow, x + 3, 5, 2, x + 4, 6, 3); Box(Cube.Copper, x + 1, 4, 2, x + 3, 5, 3); }
        Add(Shape.Crumble, Cube.Masonry, -24, -3, -16, -21, 13, 2); Add(Shape.Crumble, Cube.Masonry, -24, -3, -19, -10, 11, -16);
    }

    /// <summary>A hive as big as a barn, open on the side nearest the road.</summary>
    void Honeycomb()
    {
        const int X = 11, Z = 14; int r = 14; for (int y = 0; y < 24; y += 3) { Clump(y / 3 % 2 == 0 ? Cube.Thatch : Cube.RoofOrange, X, Z, r, y == 0 ? -3 : y, y + 3); if (y > 8) r -= 2; }
        Clump(Cube.Air, X, Z, 10, 0, 9); Clump(Cube.Air, X, Z, 8, 9, 13); Clump(Cube.Soil, X, Z, 10, -1, 0); Box(Cube.Air, -6, 0, 6, X, 7, 13); Box(Cube.Soil, -6, -1, 6, X, 0, 13);
        for (int k = 0; k < 7; k++) { var (a, b) = Round((k + 13) % 16, 16, 9); Box(Cube.Glow, X + a - 1, 2 + k % 3 * 2, Z + b - 1, X + a + 2, 5 + k % 3 * 2, Z + b + 2); Box(Cube.RoofOrange, X + a, 3 + k % 3 * 2, Z + b, X + a + 1, 4 + k % 3 * 2, Z + b + 1); }
        Box(Cube.Glow, X - 1, 11, Z - 1, X + 1, 13, Z + 1); Clump(Cube.Glow, X + 3, Z + 4, 3, -1, 0);
        // Beatrix Oddy's own hives, in a row, each painted.
        for (int k = 0; k < 4; k++) { int x = -19 + k * 5; Box(Cube.Wood, x, 0, 20, x + 3, 1, 23); Box(k % 2 == 0 ? Cube.RoofTeal : Cube.Plaster, x, 1, 20, x + 3, 4, 23); Box(Cube.Thatch, x - 1, 4, 19, x + 4, 5, 24); Box(Cube.Copper, x + 1, 2, 19, x + 2, 3, 20); }
        Box(Cube.FlowerWhite, -20, 0, 14, -6, 1, 17); Box(Cube.FlowerViolet, 14, 0, -8, 22, 1, -4); Lamp(-4, 20);
    }

    /// <summary>A timber camp that stopped in the middle of a morning.</summary>
    void Leafcutters()
    {
        foreach (var (x, z, c) in new[] { (-14, 18, Cube.Thatch), (2, 21, Cube.RoofTeal), (17, 15, Cube.Thatch) }) { Add(Shape.GableZ, c, x - 5, 0, z - 6, x + 5, 9, z + 6); Box(Cube.Air, x - 1, 0, z - 6, x + 1, 5, z + 4); }
        void Logs(int x, int z, int n) { for (int row = 0; row < 3; row++) for (int k = 0; k < n - row; k++) { Box(Cube.Wood, x + k * 3 + row, row * 2, z, x + k * 3 + row + 2, row * 2 + 2, z + 11); Box(Cube.Plank, x + k * 3 + row, row * 2, z + 11, x + k * 3 + row + 2, row * 2 + 2, z + 12); } }
        Logs(-23, -25, 4); Logs(12, -26, 3);
        // The saw bench, blade and all.
        Box(Cube.Plank, -6, 0, -20, 6, 3, -15); Box(Cube.Wood, -8, 3, -19, 8, 5, -16); Clump(Cube.Ice, 0, -18, 1, 5, 6); Box(Cube.Ice, 0, 3, -21, 1, 8, -14); Box(Cube.Plank, -9, -1, -23, 9, 0, -12);
        // Fence panels waiting for a cart: copper posts, growing thorns.
        for (int k = 0; k < 3; k++) { int x = -26, z = 4 + k * 4; Box(Cube.Copper, x, 0, z, x + 1, 6, z + 1); Box(Cube.Copper, x + 7, 0, z, x + 8, 6, z + 1); Box(Cube.Pine, x + 1, 1, z, x + 7, 5, z + 1); }
        foreach (var (x, z) in new[] { (22, 6), (-9, -9), (10, -10), (-20, 24) }) { Clump(Cube.Wood, x, z, 2, -1, 1); Clump(Cube.Plank, x, z, 1, 1, 2); } Lamp(9, 9); Lamp(-8, 9); LeafPile(24, 22);
    }

    /// <summary>A dead oak, taller than anything near it, with nests in its elbows.</summary>
    void Roost()
    {
        Clump(Cube.Wood, -4, -16, 6, -4, 5); Clump(Cube.Wood, -4, -16, 4, 5, 26); Clump(Cube.Wood, -4, -16, 3, 26, 44);
        void Bough(int y, int dx, int dz, int length) { for (int k = 0; k < length; k++) Box(Cube.Wood, -5 + dx * k, y + k / 2, -17 + dz * k, -3 + dx * k, y + k / 2 + 2, -15 + dz * k); int x = -4 + dx * length, z = -16 + dz * length, t = y + length / 2; Clump(Cube.Thatch, x, z, 4, t, t + 2); Clump(Cube.Air, x, z, 2, t + 1, t + 2); }
        Bough(14, 1, 0, 14); Bough(20, -1, 0, 13); Bough(27, 0, 1, 10); Bough(33, 1, 0, 8); Bough(38, -1, 0, 7); Clump(Cube.LeafAutumn, -4, -16, 5, 44, 47); Clump(Cube.LeafAutumn, 8, -13, 3, 24, 27);
        foreach (var (x, z, t) in new[] { (17, -6, 8), (-20, 4, 10), (16, 12, 6), (-14, 16, 7) }) { Box(Cube.Stone, x - 2, -3, z - 2, x + 2, t, z + 2); Box(Cube.Moss, x - 2, t, z - 2, x + 2, t + 1, z + 1); }
        foreach (var (x, z) in new[] { (2, -9), (-10, -8), (6, -20) }) Box(Cube.Plaster, x, 0, z, x + 2, 1, z + 1);
        Add(Shape.GableX, Cube.RoofTeal, 11, 0, 17, 23, 8, 25); Box(Cube.Air, 11, 0, 20, 21, 4, 22);
    }

    /// <summary>An oak that fell before anyone was born. Hollow end to end, with a gap sawn for carts.</summary>
    void FallenGiant()
    {
        Box(Cube.Wood, -28, -1, 5, 24, 9, 18); Box(Cube.Wood, -28, 9, 7, 22, 11, 16); Box(Cube.Moss, -24, 11, 8, 16, 12, 15); Box(Cube.Moss, -20, 9, 5, 4, 10, 7);
        Clump(Cube.Wood, 27, 11, 11, -2, 3); foreach (var (z, t) in new[] { (0, 13), (5, 18), (11, 21), (17, 16), (21, 10) }) Box(Cube.Wood, 23, -1, z, 27, t, z + 3); Box(Cube.Soil, 26, 0, 6, 29, 12, 17);
        Box(Cube.Air, -28, 0, 8, 21, 7, 15); Box(Cube.Soil, -28, -1, 8, 21, 0, 15); Box(Cube.Air, -7, 0, 4, 6, 14, 19); Box(Cube.Plank, -8, 0, 5, -7, 9, 8); Box(Cube.Plank, 6, 0, 5, 7, 9, 8);
        foreach (var (x, z, t) in new[] { (-20, 4, 4), (12, 4, 5), (-14, 18, 5), (16, 18, 4) }) { Box(Cube.Plaster, x, 0, z, x + 1, t, z + 1); Clump(Cube.CaveGlow, x, z, 2, t, t + 1); }
        // Ames Tully's camp, as tidy as a barracks.
        Box(Cube.RoofTeal, 13, 0, 9, 19, 1, 11); Box(Cube.Plaster, 18, 1, 9, 19, 2, 11); Box(Cube.Copper, 14, 0, 13, 16, 1, 14); Box(Cube.Copper, 18, 0, 13, 19, 4, 14); LeafPile(-18, -14); LeafPile(24, -17);
    }

    /// <summary>A small house dug in under a great tree. Everything in it is put away, except one book.</summary>
    void Hideaway()
    {
        Clump(Cube.Soil, -17, -3, 12, -2, 4); Clump(Cube.Meadow, -17, -3, 11, 4, 6); House(-12, 3, 14, 14, 9, Cube.Thatch, Cube.Plank, false, Way.East);
        Clump(Cube.Wood, -21, -8, 5, 0, 24); Clump(Cube.Wood, -21, -8, 4, 24, 30); Clump(Cube.LeafAutumn, -21, -8, 13, 28, 31); Clump(Cube.LeafAutumn, -21, -8, 16, 31, 37); Clump(Cube.LeafAutumn, -20, -7, 13, 37, 41); Clump(Cube.LeafAutumn, -21, -8, 8, 41, 44);
        // Red rope, wound three times round the door post and tied.
        Box(Cube.Wood, -4, 0, 8, -3, 8, 9); foreach (int y in new[] { 3, 4, 6 }) Box(Cube.RoofOrange, -5, y, 7, -2, y + 1, 10); Box(Cube.RoofOrange, -3, 0, 10, -2, 4, 11);
        Garden(13, -14, 5, 4); Garden(14, 11, 4, 5); Lamp(-3, 14); LeafPile(-18, 15); Haystack(-14, 20);
    }

    // ---- Bramble Court ----
    // A round lawn hedged with thorn, where the Bully lives. Open where the roads come in: east-south-east, north-north-east and north-north-west.
    internal static readonly (int X, int Z)[] CourtPosts = [(-12, 27), (-28, -3), (27, -8), (-3, -29), (19, 22)];
    void BrambleCourt()
    {
        for (int k = 0; k < 40; k++)
        {
            float a = Turn(k, 40).X, b = Turn(k, 40).Z; bool open = false;
            foreach (var (x, z) in new[] { (.944f, .33f), (-.362f, -.932f), (.447f, -.894f) }) open |= a * x + b * z > .965f;
            if (!open) Thorn(Noise.Floor(a * 53 + .5f), Noise.Floor(b * 53 + .5f), 5 + k % 2, 9 + k * 7 % 5);
        }
        // Posts of an older fence: cover, and what he runs into.
        foreach (var (x, z) in CourtPosts) { Clump(Cube.Masonry, x, z, 5, -2, 2); Clump(Cube.Masonry, x, z, 4, 2, 12); Clump(Cube.Copper, x, z, 4, 8, 9); Clump(Cube.Moss, x, z, 5, 12, 13); Box(Cube.Pine, x - 5, 0, z - 1, x - 3, 8, z + 1); }
        // Benches cut in the bank on the west side, for a court that no longer sits.
        for (int k = 0; k < 3; k++) Box(Cube.Masonry, -46 - k * 2, -1, 14, -44 - k * 2, 1 + k, 30);
        foreach (var (x, z) in new[] { (12, 4), (-10, -14), (6, -18), (-16, 24) }) { Box(Cube.Plaster, x, 0, z, x + 3, 1, z + 1); Box(Cube.Pine, x - 2, 0, z + 2, x, 1, z + 3); }
        LeafPile(34, 24); LeafPile(-34, -22);
    }
    /// <summary>A point on a circle by plain arithmetic, so that every machine agrees: along the edges of a square, then drawn in to the circle.</summary>
    static (float X, float Z) Turn(int k, int of)
    {
        float t = k * 8f / of, x = t < 1 ? 1 : t < 3 ? 2 - t : t < 5 ? -1 : t < 7 ? t - 6 : 1, z = t < 1 ? t : t < 3 ? 1 : t < 5 ? 4 - t : t < 7 ? -1 : t - 8, l = ReachLayout.Length(x, z); return (x / l, z / l);
    }

    // ---- The Thornworks ----
    // Where the keep's living fences are grown. Five halls without roofs: the nursery, then either the kilns (north) or the glasshouse and the rope walk (west), and the great hedge where the two ways meet.
    internal static readonly (int X0, int Z0, int X1, int Z1)[] WorksHalls = [(-42, -136, 42, -60), (-140, -134, -64, -74), (-34, -220, 42, -156), (-150, -218, -66, -154), (-106, -308, -14, -240)];
    static readonly (int X0, int Z0, int X1, int Z1)[] WorksDoors = [(-7, -62, 7, -40), (-66, -108, -40, -94), (-6, -158, 8, -134), (-116, -156, -102, -132), (-68, -196, -32, -182), (-32, -242, -18, -218), (-98, -242, -84, -216)];

    void Thornworks()
    {
        const int Tall = 15;
        // Walls first, solid, then the halls are cut out of them.
        foreach (var (a, b, c, d) in WorksHalls) { Box(Cube.Masonry, a - 5, -6, b - 5, c + 5, Tall, d + 5); Box(Cube.Copper, a - 6, Tall - 4, b - 6, c + 6, Tall - 3, d + 6); Box(Cube.Pine, a - 6, Tall, b - 6, c + 6, Tall + 2, d + 6); Box(Cube.Moss, a - 5, Tall + 2, b - 5, c + 5, Tall + 3, d + 5); }
        foreach (var (a, b, c, d) in WorksDoors) { bool x = c - a > d - b; Box(Cube.Masonry, a - (x ? 0 : 4), -5, b - (x ? 4 : 0), c + (x ? 0 : 4), Tall - 1, d + (x ? 4 : 0)); }
        foreach (var (a, b, c, d) in WorksHalls) { Box(Cube.Air, a, 0, b, c, 60, d); Box(Cube.Soil, a, -2, b, c, 0, d); }
        foreach (var (a, b, c, d) in WorksDoors) { Box(Cube.Air, a, 0, b, c, 11, d); Box(Cube.Path, a, -1, b, c, 0, d); }

        // The gate: two brick posts, the maker's plate, and thorn already over the top of it.
        Box(Cube.Masonry, -17, -4, -46, -7, 24, -34); Box(Cube.Masonry, 7, -4, -46, 17, 24, -34); Box(Cube.Copper, -18, 19, -47, -6, 21, -33); Box(Cube.Copper, 6, 19, -47, 18, 21, -33); Box(Cube.Wood, -7, 12, -42, 7, 16, -38); Box(Cube.Copper, -4, 12, -38, 4, 16, -37);
        Box(Cube.Glow, -13, 24, -42, -11, 27, -40); Box(Cube.Glow, 11, 24, -42, 13, 27, -40); foreach (var (x, z) in new[] { (-23, -38), (-28, -44), (23, -40), (29, -46) }) Thorn(x, z, 5, 8 + x % 3);
        Box(Cube.Path, -5, -1, -40, 5, 0, -12);
        // Ivy and buttresses, so that the long walls are not bare.
        foreach (var (x, z) in new[] { (-50, -72), (-50, -92), (49, -74), (49, -98), (49, -122), (-80, -67), (-100, -67), (-122, -67), (-147, -90), (-147, -112), (-157, -170), (-157, -190), (49, -206), (-113, -264), (-113, -288), (-7, -262), (-7, -286) }) { bool side = Math.Abs(x) is 49 or 147 or 157 or 113 or 7 or 50; Box(Cube.Masonry, x - 3, -4, z - 3, x + 3, 9, z + 3); Box(Cube.RoofOrange, x - 3, 9, z - 3, x + 3, 10, z + 3); Box(Cube.Moss, x - (side ? 1 : 9), 0, z - (side ? 9 : 1), x + (side ? 1 : 7), 6 + (x + z) % 4, z + (side ? 7 : 1)); }

        Nursery(); Glasshouse(); Kilns(); RopeWalk(); GreatHedge();

        // The chimney can be seen from the Cracked Bell.
        for (int k = 0; k < 6; k++) Clump(k == 5 ? Cube.RoofOrange : Cube.Masonry, 60, -188, 11 - k, k == 0 ? -4 : k * 12, k * 12 + 12); Clump(Cube.Air, 60, -188, 3, 60, 72); Clump(Cube.Glow, 60, -188, 3, 58, 60); foreach (int y in new[] { 22, 46 }) Clump(Cube.Copper, 60, -188, y == 22 ? 11 : 9, y, y + 2);
    }

    /// <summary>Rows of young fence in brick beds, with gaps that never line up.</summary>
    void Nursery()
    {
        for (int k = 0; k < 4; k++)
        {
            int z = -122 + k * 16, gap = k % 2 == 0 ? -22 : 20;
            foreach (var (a, b) in new[] { (-34, gap - 7), (gap + 7, 34) })
            {
                if (b - a < 6) continue; Box(Cube.RoofOrange, a, -1, z, b, 1, z + 4); Box(Cube.Pine, a + 1, 1, z + 1, b - 1, 4 + k % 2, z + 3); Box(Cube.Moss, a + 1, 4 + k % 2, z + 1, b - 1, 5 + k % 2, z + 2);
                for (int x = a + 3; x < b - 1; x += 7) { Box(Cube.Copper, x, 1, z, x + 1, 7, z + 1); Box(Cube.FlowerWhite, x + 3, 5 + k % 2, z + 2, x + 4, 6 + k % 2, z + 3); }
            }
        }
        // The middle way in stays clear for a cart.
        Box(Cube.Air, -6, 0, -136, 6, 12, -60); Box(Cube.Path, -5, -1, -136, 5, 0, -60);
        Crates(34, -70); Crates(-40, -66); Lamp(-9, -66); Lamp(8, -66); Lamp(-9, -132); Box(Cube.Wood, 30, 0, -134, 40, 2, -130); Box(Cube.Ice, 31, 1, -133, 39, 2, -131);
    }

    /// <summary>Copper ribs and old glass over tables of seedlings that have outgrown their pots.</summary>
    void Glasshouse()
    {
        Box(Cube.Path, -140, -1, -108, -64, 0, -94);
        for (int x = -132; x < -66; x += 15)
        {
            foreach (int z in new[] { -134, -76 }) Box(Cube.Copper, x, 0, z, x + 2, 22, z + 2);
            for (int k = 0; k < 15; k++) { Box(Cube.Copper, x, 21 + k / 2, -134 + k * 2, x + 2, 23 + k / 2, -132 + k * 2); Box(Cube.Copper, x, 21 + k / 2, -76 - k * 2, x + 2, 23 + k / 2, -74 - k * 2); if ((k * 5 + x) % 3 != 0 && x < -80) { Box(Cube.Ice, x + 2, 21 + k / 2, -134 + k * 2, x + 15, 22 + k / 2, -132 + k * 2); } }
        }
        foreach (var (x, z) in new[] { (-124, -124), (-98, -124), (-124, -84), (-96, -84) }) { Box(Cube.Wood, x - 8, 0, z - 3, x + 8, 2, z + 3); Box(Cube.Soil, x - 7, 2, z - 2, x + 7, 3, z + 2); for (int k = 0; k < 5; k++) { int a = x - 6 + k * 3, t = 4 + (k * 7 + x + 200) % 4; Box(Cube.LeafGreen, a, 3, z - 1, a + 1, t, z); Box(k % 2 == 0 ? Cube.RoofOrange : Cube.FlowerViolet, a, t, z - 1, a + 1, t + 1, z); } }
        // One pot was much too small.
        Thorn(-133, -117, 5, 13); Thorn(-134, -82, 4, 9);
    }

    /// <summary>Four copper kilns that dry the canes. Two are still hot.</summary>
    void Kilns()
    {
        Box(Cube.Masonry, -34, -1, -220, 42, 0, -156); Box(Cube.Path, -6, -1, -196, 8, 0, -156);
        foreach (var (x, z, hot) in WorksKilns)
        {
            Clump(Cube.Masonry, x, z, 8, -2, 2); Clump(Cube.Copper, x, z, 7, 2, 12); Clump(Cube.RoofOrange, x, z, 7, 6, 7); Clump(Cube.Copper, x, z, 5, 12, 15); Clump(Cube.Copper, x, z, 2, 15, 24);
            int f = z < -188 ? 1 : -1, at = f > 0 ? z + 6 : z - 8; Box(Cube.Masonry, x - 3, 0, at, x + 3, 7, at + 2); Box(hot ? Cube.Glow : Cube.Soil, x - 2, 1, f > 0 ? at + 1 : at, x + 2, 5, f > 0 ? at + 2 : at + 1);
        }
        // Pipes along the wall to the chimney.
        Box(Cube.Copper, 39, 8, -212, 42, 11, -160); Box(Cube.Copper, 39, 8, -190, 58, 11, -187); Box(Cube.Copper, -34, 9, -219, 40, 11, -217); foreach (int x in new[] { -28, 34 }) Box(Cube.Wood, x, 0, -219, x + 1, 9, -217);
        for (int k = 0; k < 3; k++) Box(Cube.Wood, -33, k * 2, -178 + k, -28, k * 2 + 2, -166 - k);
    }
    internal static readonly (int X, int Z, bool Hot)[] WorksKilns = [(-18, -207, true), (24, -207, false), (-20, -170, false), (26, -170, true)];

    /// <summary>Where canes are twisted into fence. A stair climbs to a gallery along the north wall.</summary>
    void RopeWalk()
    {
        Box(Cube.Plank, -150, -1, -218, -66, 0, -154);
        Box(Cube.Masonry, -150, 0, -218, -84, 6, -207); Box(Cube.Plank, -150, 6, -218, -84, 7, -207); for (int x = -149; x < -84; x += 13) Box(Cube.Wood, x, 0, -207, x + 1, 6, -206); for (int k = 0; k < 7; k++) Box(Cube.Plank, -84 + k * 2, 0, -218, -82 + k * 2, 7 - k, -207);
        Fence(-150, -208, -150, -208); for (int x = -148; x < -86; x += 4) Box(Cube.Wood, x, 7, -208, x + 1, 9, -207); Box(Cube.Wood, -150, 9, -208, -86, 10, -207);
        // Three twisting frames, each with its cane.
        for (int k = 0; k < 3; k++) { int z = -198 + k * 14; if (k == 1) z += 2; foreach (int x in new[] { -142, -92 }) { Box(Cube.Wood, x, 0, z, x + 2, 7, z + 1); Box(Cube.Wood, x, 0, z + 3, x + 2, 7, z + 4); Box(Cube.Copper, x, 4, z + 1, x + 2, 6, z + 3); } if (k == 1) continue; Box(Cube.Pine, -140, 4, z + 1, -92, 5, z + 2); Box(Cube.RoofOrange, -122, 4, z + 1, -119, 5, z + 2); }
        Crates(-74, -164); Lamp(-72, -206); Haystack(-144, -160);
    }

    /// <summary>The mother plant of every fence in the Reach, against the north wall.</summary>
    void GreatHedge()
    {
        foreach (var (x, z, r, t) in new[] { (-60, -302, 9, 22), (-76, -304, 8, 17), (-44, -304, 8, 18), (-92, -306, 7, 13), (-27, -306, 7, 14) }) Thorn(x, z, r, t);
        Clump(Cube.Wood, -60, -296, 4, -2, 14); Clump(Cube.Pine, -60, -302, 7, 22, 26); Box(Cube.CaveGlow, -63, 9, -293, -57, 12, -292); Box(Cube.Copper, -61, 6, -292, -59, 9, -291);
        foreach (var (x, z) in HedgePosts) { Clump(Cube.Masonry, x, z, 5, -2, 2); Clump(Cube.Wood, x, z, 4, 2, 12); Clump(Cube.Pine, x, z, 5, 12, 15); }
        foreach (var (x, z) in new[] { (-102, -262), (-18, -262), (-101, -284), (-19, -284) }) Thorn(x, z, 4, 8); Clump(Cube.Moss, -60, -270, 14, -1, 0);
        foreach (var (x, z) in new[] { (-70, -246), (-48, -246) }) Lamp(x, z);
    }
    internal static readonly (int X, int Z)[] HedgePosts = [(-84, -272), (-36, -272)];
}
