namespace Saddlewild.Sim.World;

/// <summary>What stands on Mount Whitehorn. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InWhitehorn(string id)
    {
        switch (id)
        {
            case "icefall": Crag(Cube.Ice, 9, 22); return true;
            default: return false;
        }
    }
}
