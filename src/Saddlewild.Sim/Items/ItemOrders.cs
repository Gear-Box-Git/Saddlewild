using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

/// <summary>Something a player asks to do with their things. Sent with ISession.Do; the host has the last word. Ask Inventory.WhyNot first for a reason to show at once.</summary>
public abstract record ItemOrder : IHeroCommand;

public sealed record Equip(Guid Item) : ItemOrder;
public sealed record Unequip(string Slot) : ItemOrder;
public sealed record PlaceCube(Guid Weapon, WeaponCube Cube) : ItemOrder;
/// <summary>The cube goes back in the bag, with any that hung only from it.</summary>
public sealed record RemoveCube(Guid Weapon, sbyte X, sbyte Y, sbyte Z) : ItemOrder;
/// <summary>Moves a whole build to another weapon. Cubes that do not fit there go back in the bag.</summary>
public sealed record MoveCubes(Guid From, Guid To) : ItemOrder;
public sealed record TakeFromChest(Guid Item) : ItemOrder;
public sealed record PutInChest(Guid Item) : ItemOrder;
/// <summary>Turns gear into scrap. Its cubes are returned.</summary>
public sealed record BreakDown(Guid Item) : ItemOrder;
/// <summary>Spends scrap to bring gear up to the hero's level.</summary>
public sealed record Temper(Guid Item) : ItemOrder;
/// <summary>Cooks at the campfire, or has a smith make something, by recipe.</summary>
public sealed record Make(ContentId Recipe) : ItemOrder;
/// <summary>Eats a meal from the bag. It takes the place of the last one.</summary>
public sealed record Eat(ContentId Meal) : ItemOrder;
