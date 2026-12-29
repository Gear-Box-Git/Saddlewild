namespace Saddlewild.Sim.World;

/// <summary>What stands in the Belltide Sea. Lengths in cubes from the middle of the place; y 0 is the first cube above the ground; z grows to the south.</summary>
sealed partial class Structure
{
    /// <summary>True if the place was built here.</summary>
    bool InBelltide(string id)
    {
        switch (id)
        {
            case "long_vesper": Ship(38); Gate(26); return true;
            default: return false;
        }
    }
}
