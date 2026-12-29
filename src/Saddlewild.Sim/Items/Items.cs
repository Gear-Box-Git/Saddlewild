using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

public enum Rarity : byte { Common, Fine, Rare, Storied, Bellforged }
public enum CubeMaterial : byte { Skysteel, Copper, Oak, SaddleGold }   // speed, damage, handling, mounted power

/// <summary>A cube placed by hand, on the weapon's own grid. Order of the list does not matter; positions must be unique and touch the weapon.</summary>
public readonly record struct WeaponCube(sbyte X, sbyte Y, sbyte Z, CubeMaterial Material);

/// <summary>Saved and traded by Uid. An item exists in exactly one container; the host moves it in a single transaction.</summary>
/// <param name="Traits">Extra gifts of rare gear. Null and empty mean the same.</param>
public sealed record ItemInstance(Guid Uid, ContentId Def, int Level, Rarity Rarity, int Count, IReadOnlyList<WeaponCube> Cubes, IReadOnlyList<ItemTrait>? Traits = null);

/// <param name="Speed">Each is a bonus fraction. Their sum never exceeds Formulas.MaxCubeBonus.</param>
public readonly record struct CubeBonus(float Speed, float Damage, float Handling, float Mounted)
{
    public float Total => Speed + Damage + Handling + Mounted;
    public static CubeBonus From(IReadOnlyList<WeaponCube> cubes)
    {
        if (cubes.Count > Progression.Formulas.MaxWeaponCubes) throw new ArgumentException("too many cubes", nameof(cubes));
        const float per = Progression.Formulas.MaxCubeBonus / Progression.Formulas.MaxWeaponCubes;
        Span<int> n = stackalloc int[4];
        foreach (var c in cubes) n[(int)c.Material]++;
        return new(n[0] * per, n[1] * per, n[2] * per, n[3] * per);
    }
}
