using System;
using System.Collections.Generic;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>Everything the menus may read and ask for. The menus never change the game themselves: each request returns why it was refused, or null.</summary>
public interface IBook
{
    HeroClass Class { get; } int Level { get; } SkillBook Skills { get; }
    /// <summary>Skill points can only be taken back by a campfire.</summary>
    bool ByCampfire { get; }
    string? Raise(ContentId node); string? Respec();
    IGoods Goods { get; }
    IReadOnlyList<JournalPage> Pages { get; } string? Track(string quest);
    /// <summary>What the journal says when it has no pages.</summary>
    string NoPages { get; }
    string Text(string key);
}

/// <summary>What the bag and smithy screens need from the item rules.</summary>
public interface IGoods
{
    /// <summary>Everything carried, worn things too. Chest holds what did not fit.</summary>
    IReadOnlyList<ItemInstance> Bag { get; } IReadOnlyList<ItemInstance> Chest { get; }
    IReadOnlyDictionary<string, Guid> Equipped { get; }
    ItemFace Face(ItemInstance item);
    string? Equip(Guid item); string? Unequip(string slot); string? TakeFromChest(Guid item);
    /// <summary>Why a cube cannot go there, or null.</summary>
    string? CannotPlace(Guid weapon, WeaponCube cube); string? Place(Guid weapon, WeaponCube cube); string? Remove(Guid weapon, sbyte x, sbyte y, sbyte z);
    /// <summary>True where the bare weapon itself is.</summary>
    bool Solid(ItemInstance weapon, int x, int y, int z);
    int Stock(CubeMaterial material);
}

/// <param name="Kind">In a few words, such as "Mace" or "Potion".</param>
/// <param name="Slot">Where it is worn, or empty.</param>
/// <param name="Model">Model id for a weapon, or empty.</param>
public sealed record ItemFace(string Name, string Kind, string About, string Icon, string Slot, string Model);

public enum PageState : byte { Offered, Active, Done }
public sealed record JournalStep(string Text, bool Done, bool Now, int Have, int Need);
public sealed record JournalPage(string Id, string Title, string About, bool Main, int Level, PageState State, bool Tracked, IReadOnlyList<JournalStep> Steps, int Xp);
