using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

public enum ItemKind : byte { Weapon, Gear, Cube, Food, Material, Potion, Tack, Meal }

/// <summary>Gifts found on Rare gear and better: one, two or three. None of them is plain damage, so kill times hold.</summary>
public enum ItemTrait : byte { Hearty, Sturdy, Mending, Breath, Saddlewise, Nimble }

/// <summary>Keys of CharacterSave.Equipped.</summary>
public static class Slots
{
    public const string Weapon = "weapon", Offhand = "offhand", Head = "head", Body = "body", Charm = "charm";
    public static readonly IReadOnlyList<string> All = [Weapon, Offhand, Head, Body, Charm];
}

/// <param name="Slot">Where it is worn, or null for things that are only carried.</param>
/// <param name="Model">A weapon's model in game/models, which also decides where its cubes can go.</param>
/// <param name="Classes">Null if anyone can use it.</param>
/// <param name="Colours">Replaces the model's palette colours by name.</param>
/// <param name="Stack">How many share one place in the bag.</param>
/// <param name="Armour">For a common piece of the wearer's own level.</param>
/// <param name="Health">Share of health added, for the same.</param>
/// <param name="Weight">How often this turns up among gear of its slot. 0 is never found, only given.</param>
/// <param name="Tack">Where a mount wears it, or null.</param>
/// <param name="Perks">What it does for that mount.</param>
/// <param name="MinLevel">Not found from creatures below this level.</param>
/// <param name="Meal">What eating it does, for a meal.</param>
public sealed record ItemDef(ContentId Id, string NameKey, ItemKind Kind, string? Slot = null, string? Model = null, IReadOnlyList<HeroClass>? Classes = null,
    IReadOnlyDictionary<string, string>? Colours = null, int Stack = 1, float Armour = 0, float Health = 0, CubeMaterial? Cube = null, int Weight = 0, int MinLevel = 1,
    string? Tack = null, Mounts.TackPerks? Perks = null, MealEffect? Meal = null) : Content.IContentDef
{
    /// <summary>Worn or held by a hero. Tack is not.</summary>
    public bool Wearable => Slot is not null;
    /// <summary>Made one at a time, with a level and rarity: worn by the hero or by a mount.</summary>
    public bool Made => Slot is not null || Tack is not null;
    public bool Suits(HeroClass c) => Classes is null || Classes.Contains(c);
}

/// <summary>Where weapon cubes may not go on a model, because a hand or a bowstring needs the space.</summary>
/// <param name="KeepClear">Boxes as x, y, z, width, height, depth in the weapon's grid.</param>
public sealed record WeaponFrameDef(ContentId Id, IReadOnlyList<int[]> KeepClear) : Content.IContentDef;

/// <summary>What a creature, box or quest gives each hero. Everyone rolls for themselves.</summary>
/// <param name="GearChance">Chance of one piece of gear for the hero's own class.</param>
/// <param name="Rarity">Weights for Common to Bellforged.</param>
public sealed record LootTableDef(ContentId Id, float GearChance, float[] Rarity, IReadOnlyList<LootDrop> Drops) : Content.IContentDef;

/// <param name="Item">An item id, or "cube.any" for one of the four cube materials.</param>
public sealed record LootDrop(ContentId Item, float Chance, int Min = 1, int Max = 1);

public static class ItemIds
{
    public static readonly ContentId Scrap = new("material.scrap"), Potion = new("potion.red"), AnyCube = new("cube.any");
    public static readonly IReadOnlyDictionary<CubeMaterial, ContentId> Cubes = new Dictionary<CubeMaterial, ContentId>
    {
        [CubeMaterial.Skysteel] = new("cube.skysteel"), [CubeMaterial.Copper] = new("cube.copper"), [CubeMaterial.Oak] = new("cube.oak"), [CubeMaterial.SaddleGold] = new("cube.saddle_gold"),
    };
    public static readonly IReadOnlyDictionary<HeroClass, ContentId> FirstWeapon = new Dictionary<HeroClass, ContentId>
    {
        [HeroClass.Warden] = new("weapon.mace.field"), [HeroClass.Fletcher] = new("weapon.bow.field"), [HeroClass.Stormhand] = new("weapon.staff.field"), [HeroClass.Slipknife] = new("weapon.blades.field"),
    };
}
