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
    /// <summary>To read. Changes go through Ask.</summary>
    Inventory Items { get; }
    /// <summary>Does something with the hero's things, or says why not.</summary>
    string? Ask(ItemOrder order);
    IReadOnlyList<RecipeDef> Recipes { get; }
    /// <summary>What was eaten last and the seconds it still helps, or null.</summary>
    (ItemDef What, float Left)? Meal { get; }
    IReadOnlyList<JournalPage> Pages { get; } string? Track(string quest);
    /// <summary>What the journal says when it has no pages.</summary>
    string NoPages { get; }
    string Text(string key);
}

/// <summary>How an item is spoken of on the screens.</summary>
/// <param name="Kind">In a few words, such as "weapon" or "head".</param>
/// <param name="Slot">Where it is worn, or empty.</param>
public sealed record ItemFace(string Name, string Kind, string About, string Icon, string Slot, ItemDef? Def)
{
    public static string Tell(IBook book, ItemDef d)
    {
        string about = book.Text(d.NameKey + ".about"); return about != d.NameKey + ".about" ? about : d.Kind switch { ItemKind.Material => "Brings gear up to your level, and a smith can make things from it.", ItemKind.Food => "Something a mount may like.", ItemKind.Potion => "Drink one to heal.", ItemKind.Cube => "Goes on a weapon, at the smithy.", _ => "" };
    }
    public bool Weapon => Def is { Kind: ItemKind.Weapon };
    public static ItemFace Of(IBook book, ItemInstance i)
    {
        if (book.Items.Def(i) is not { } d) return new("Something new", "thing", "This version of the game does not know it. It is kept safe.", "unknown", "", null);
        return new(book.Text(d.NameKey), d.Slot is { } s ? book.Text("slot." + s).ToLowerInvariant() : d.Kind.ToString().ToLowerInvariant(), Tell(book, d), PixelIcons.For(i.Def.Value), d.Slot ?? "", d);
    }
}

public enum PageState : byte { Offered, Active, Done }
public sealed record JournalStep(string Text, bool Done, bool Now, int Have, int Need);
public sealed record JournalPage(string Id, string Title, string About, bool Main, int Level, PageState State, bool Tracked, IReadOnlyList<JournalStep> Steps, int Xp);
