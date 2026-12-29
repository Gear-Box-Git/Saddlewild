namespace Saddlewild.Sim.World;

/// <summary>Copperhold Keep and its lands. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InCopperhold(string id)
    {
        switch (id)
        {
            case "copperhold_keep": Keep(); return true;
            default: return false;
        }
    }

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
}
