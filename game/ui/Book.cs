using System;
using System.Collections.Generic;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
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
    IReadOnlyList<MountRecord> Mounts { get; }
    /// <summary>Which of them is by the hero's side.</summary>
    Guid WithMe { get; }
    MountDef? Kind(MountRecord m); (MountGear Gear, float Armour) GearOf(MountRecord m); ItemInstance? Worn(MountRecord m, string slot); int TackSkill { get; }
    string? Ask(MountOrder order);
    IReadOnlyList<JournalPage> Pages { get; } string? Track(string quest);
    /// <summary>What the journal says when it has no pages.</summary>
    string NoPages { get; }
    string Text(string key);
    BreedDef Breed(MountRecord m);
    MapFacts Map { get; }
}

/// <summary>How an item is spoken of on the screens.</summary>
/// <param name="Kind">In a few words, such as "weapon" or "head".</param>
/// <param name="Slot">Where it is worn, or empty.</param>
public sealed record ItemFace(string Name, string Kind, string About, string Icon, string Slot, ItemDef? Def)
{
    public static string Tell(IBook book, ItemDef d)
    {
        string about = book.Text(d.NameKey + ".about"); return about != d.NameKey + ".about" ? about : d.Kind switch { ItemKind.Material => "Brings gear up to your level, and a smith can make things from it.", ItemKind.Food => "Something a mount may like.", ItemKind.Potion => "Drink one to heal.", ItemKind.Tack => "For a mount. Put it on in the stable.", ItemKind.Cube => "Goes on a weapon, at the smithy.", _ => "" };
    }
    public bool Weapon => Def is { Kind: ItemKind.Weapon };
    public static ItemFace Of(IBook book, ItemInstance i)
    {
        if (book.Items.Def(i) is not { } d) return new("Something new", "thing", "This version of the game does not know it. It is kept safe.", "unknown", "", null);
        return new(book.Text(d.NameKey), d.Kind == ItemKind.Weapon ? book.Text(WeaponWords.KindOf(d).NameKey).ToLowerInvariant() : d.Slot is { } s ? book.Text("slot." + s).ToLowerInvariant() : d.Tack is { } t ? book.Text("tack." + t).ToLowerInvariant() : d.Kind.ToString().ToLowerInvariant(), Tell(book, d), PixelIcons.For(i.Def.Value), d.Slot ?? "", d);
    }
}

/// <summary>What a kind of weapon makes of its wielder, in words.</summary>
public static class WeaponWords
{
    static readonly Saddlewild.Sim.Content.ContentDb Db = Saddlewild.Sim.Content.ContentDb.Load();
    public static WeaponFrameDef KindOf(ItemDef weapon) => Db.Get<WeaponFrameDef>(new(weapon.Model!));
    /// <summary>The specialisation of the weapon in hand, or null below level 10.</summary>
    public static SkillNodeDef? Now(IBook book) => book.Skills.PathOf(WeaponFrameDef.Of(Db, book.Items.Worn(Slots.Weapon)?.Def, book.Class), book.Level);
    /// <summary>Such as "Makes you a Harrier from level 10".</summary>
    public static string Makes(IBook book, ItemDef weapon) { var path = Db.Get<SkillNodeDef>(KindOf(weapon).Path); return $"Makes you a {book.Text(path.NameKey)}{(book.Level < path.UnlockLevel ? $" from level {path.UnlockLevel}" : "")}"; }
}

/// <summary>What tack does, in words.</summary>
public static class TackWords
{
    /// <summary>Each perk of this piece for this hero now, with its size.</summary>
    public static IEnumerable<(string Name, float Size, string Said)> Of(IBook book, ItemInstance i)
    {
        if (book.Items.Def(i)?.Perks is not { } p) yield break; float q = MountCare.PieceIsWorth(i, book.Level) * (1 + MountCare.TackMore * book.TackSkill);
        foreach (var (key, size) in new[] { ("speed", p.Speed), ("breath", p.Breath), ("rush", p.Rush), ("bite", p.Bite), ("health", p.Health) }) if (size > 0) yield return (book.Text("perk." + key), size * q, $"+{size * q * 100:0.#}%");
        if (p.Armour > 0) yield return (book.Text("perk.armour"), p.Armour * q, $"+{p.Armour * q:0}");
    }
}

/// <summary>Record: nothing to do, but something to look back on.</summary>
public enum PageState : byte { Offered, Active, Done, Record }
public sealed record JournalStep(string Text, bool Done, bool Now, int Have, int Need);
public sealed record JournalPage(string Id, string Title, string About, bool Main, int Level, PageState State, bool Tracked, IReadOnlyList<JournalStep> Steps, int Xp);
