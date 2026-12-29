using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Items;

/// <summary>What a hero's gear adds, as bonus fractions. All zero is a bare hero with a plain weapon of their own level.</summary>
/// <param name="Damage">Can fall below zero with a weapon many levels behind.</param>
/// <param name="Copper">Extra damage of the weapon itself. A charge and its fire are the animal's, so only Damage and Mounted count there.</param>
/// <param name="Speed">Attacks and attacking skills run this much faster.</param>
/// <param name="Handling">Skills come back sooner, and swinging slows the hero less.</param>
/// <param name="Mounted">Extra damage from the saddle: swings, saddle skills, fire and leaping off.</param>
/// <param name="Mending">Potions heal more.</param>
/// <param name="Breath">The mount's meter refills faster.</param>
public readonly record struct HeroGear(float Damage, float Copper, float Speed, float Handling, float Mounted, float Armour, float Health, float Mending, float Breath);

/// <summary>The weapon in a hero's hand, for drawing.</summary>
public sealed record WeaponLook(ContentId Weapon, IReadOnlyList<WeaponCube> Cubes);

public static class HeroStats
{
    /// <summary>Each level a piece of gear is behind its wearer costs 4%, and never more than 20%. A weapon built by hand is always worth keeping.</summary>
    public const float LostPerLevel = 0.04f, MostLost = 0.20f;
    public static float Quality(int itemLevel, int heroLevel) => 1 - Math.Clamp((heroLevel - itemLevel) * LostPerLevel, 0, MostLost);
    public static float WeaponRarity(Rarity r) => 1 + 0.02f * (int)r;
    public static float ArmourRarity(Rarity r) => 1 + 0.15f * (int)r;

    public static HeroGear GearOf(Inventory items, int level)
    {
        float damage = 0, copper = 0, armour = 0, health = 0, speed = 0, handling = 0, mounted = 0, mending = 0, breath = 0;
        foreach (var slot in Slots.All)
        {
            if (items.Worn(slot) is not { } i || items.Def(i) is not { } d) continue;
            float q = Quality(i.Level, level);
            if (d.Kind == ItemKind.Weapon) { var c = CubeBonus.From(i.Cubes); damage = q * WeaponRarity(i.Rarity) - 1; copper += c.Damage; speed += c.Speed; handling += c.Handling; mounted += c.Mounted; }
            armour += d.Armour * q * ArmourRarity(i.Rarity); health += d.Health * q * ArmourRarity(i.Rarity);
            foreach (var t in i.Traits ?? [])
                switch (t)
                {
                    case ItemTrait.Hearty: health += 0.05f; break;
                    case ItemTrait.Sturdy: armour += 6; break;
                    case ItemTrait.Mending: mending += 0.15f; break;
                    case ItemTrait.Breath: breath += 0.08f; break;
                    case ItemTrait.Saddlewise: mounted += 0.03f; break;
                    case ItemTrait.Nimble: handling += 0.03f; break;
                }
        }
        return new(damage, copper, speed, handling, mounted, armour, health, mending, breath);
    }

    static HeroGear Fed(HeroGear g, MealEffect? m) => m is null ? g : g with { Health = g.Health + m.Health, Armour = g.Armour + m.Armour, Mending = g.Mending + m.Mending, Breath = g.Breath + m.Breath };

    /// <summary>Call after anything that changes level, gear or meal. Keeps the share of health the hero had.</summary>
    public static void Refresh(Hero h)
    {
        if (h.Items is { } items) { h.Gear = Fed(GearOf(items, h.Level), h.Meal?.Meal); h.Look = LookOf(items, h.Look); h.Armour = h.Gear.Armour; }
        int most = (int)MathF.Round(Formulas.PlayerHealth(h.Level) * (1 + h.Gear.Health)); if (most == h.MaxHealth) return;
        h.Health = h.Health <= 0 ? 0 : Math.Clamp((int)Math.Round((double)h.Health / h.MaxHealth * most), 1, most); h.MaxHealth = most;
    }
    /// <summary>The same object as before if nothing about the weapon changed.</summary>
    public static WeaponLook? LookOf(Inventory items, WeaponLook? was) =>
        items.Worn(Slots.Weapon) is not { } w ? was : was is not null && was.Weapon == w.Def && (ReferenceEquals(was.Cubes, w.Cubes) || was.Cubes.SequenceEqual(w.Cubes)) ? was : new(w.Def, w.Cubes);
}
