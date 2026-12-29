namespace Saddlewild.Sim.World;

/// <summary>What stands in the Rustlands. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InRustlands(string id)
    {
        switch (id)
        {
            case "echo_arch": Box(Cube.Rust, -20, -3, -4, -11, 24, 5); Box(Cube.Rust, 12, -3, -4, 21, 22, 5); Box(Cube.Rust, -20, 21, -4, 21, 30, 5); Box(Cube.Rust, -14, 30, -2, 12, 33, 3); return true;
            default: return false;
        }
    }
}
