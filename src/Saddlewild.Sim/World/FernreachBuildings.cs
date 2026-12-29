namespace Saddlewild.Sim.World;

/// <summary>What stands in Fernreach. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InFernreach(string id)
    {
        switch (id)
        {
            case "fallen_giant": Box(Cube.Wood, -26, 0, 5, 22, 7, 13); Box(Cube.Moss, -20, 7, 6, 12, 8, 12); Box(Cube.Wood, 22, -1, 2, 28, 11, 16); Box(Cube.Air, -26, 2, 7, 18, 5, 11); return true;
            case "mushroom_ring": for (int k = 0; k < 8; k++) { var (x, z) = Round(k, 8, 15); int t = 5 + _r.Range(0, 5); Box(Cube.Masonry, x - 1, 0, z - 1, x + 1, t, z + 1); Add(Shape.Disc, Cube.RoofOrange, x - 4, t, z - 4, x + 4, t + 2, z + 4); Add(Shape.Disc, Cube.RoofOrange, x - 2, t + 2, z - 2, x + 2, t + 3, z + 2); } return true;
            default: return false;
        }
    }
}
