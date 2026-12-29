using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

/// <summary>What a meal gives while it lasts, as HeroGear counts it. Never damage: a fight is no shorter for having eaten.</summary>
public sealed record MealEffect(float Minutes, float Health = 0, float Armour = 0, float Mending = 0, float Breath = 0);

public enum Station : byte { Campfire, Smith }

/// <summary>Something a hero can make.</summary>
/// <param name="Makes">Gear comes out at the hero's own level, with the rarity and gifts given here.</param>
/// <param name="MinLevel">The hero's level from which it can be made.</param>
public sealed record RecipeDef(ContentId Id, Station At, ContentId Makes, IReadOnlyList<Ingredient> Needs, int Count = 1, int MinLevel = 1, Rarity Rarity = Rarity.Fine, IReadOnlyList<ItemTrait>? Gifts = null) : Content.IContentDef;
public sealed record Ingredient(ContentId Item, int Count);
