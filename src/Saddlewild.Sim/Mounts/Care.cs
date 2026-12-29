using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Mounts;

/// <summary>Something a player asks to do with one of their mounts, by its MountRecord.Id. Sent with ISession.Do; StableSystem has the last word.</summary>
public abstract record MountOrder(Guid Mount) : IHeroCommand;
/// <summary>Change to this one.</summary>
public sealed record ChooseMount(Guid Mount) : MountOrder(Mount);
/// <summary>An empty name goes back to the name of its kind.</summary>
public sealed record NameMount(Guid Mount, string Name) : MountOrder(Mount);
/// <summary>Gives it one of its food from the bag, for bond.</summary>
public sealed record FeedMount(Guid Mount) : MountOrder(Mount);
/// <summary>Puts on a piece of tack from the bag, in place of whatever is in that slot, and off any other mount that wears it.</summary>
public sealed record PutOnTack(Guid Mount, Guid Item) : MountOrder(Mount);
public sealed record TakeOffTack(Guid Mount, Guid Item) : MountOrder(Mount);
/// <summary>Lets it go back to the wild, for good. Its tack stays in the bag.</summary>
public sealed record ReleaseMount(Guid Mount) : MountOrder(Mount);

public sealed record MountGrew(uint Tick, EntityId Hero, EntityId Mount, int Level) : IPersonalEvent;
/// <param name="Hearts">How many it has now.</param>
public sealed record BondGrew(uint Tick, EntityId Hero, EntityId Mount, int Hearts) : IPersonalEvent;
public sealed record MountFed(uint Tick, EntityId Hero, EntityId Mount) : ISimEvent;
/// <summary>A mount looks different. Empty where nothing is worn.</summary>
public sealed record TackChanged(uint Tick, EntityId Mount, TackLook Look) : ISimEvent;

/// <summary>The tack a mount wears, by item id, for drawing.</summary>
public sealed record TackLook(string Saddle, string Barding, string Bell) { public static readonly TackLook Plain = new("", "", ""); }

public static class TackSlots
{
    public const string Saddle = "saddle", Barding = "barding", Bell = "bell";
    public static readonly IReadOnlyList<string> All = [Saddle, Barding, Bell];
}

/// <summary>What tack does for whichever mount wears it, as bonus fractions, but armour in points. For a common piece of the hero's own level.</summary>
public sealed record TackPerks(float Speed = 0, float Breath = 0, float Rush = 0, float Bite = 0, float Health = 0, float Armour = 0);

/// <summary>Everything that makes this mount better than a plain one of its kind and level: bond, tack and its rider's skills.
/// Kept in steps of 1/200, so that it reaches a joined player exactly.</summary>
/// <param name="Speed">Runs this much faster.</param>
/// <param name="Breath">Its meter comes back this much faster.</param>
/// <param name="Rush">Its saddle skill strikes this much harder.</param>
/// <param name="Bite">So does its bite.</param>
/// <param name="Rest">Driven off, it returns this much sooner.</param>
/// <param name="Call">Comes to a whistle this much faster.</param>
public readonly record struct MountGear(float Speed, float Breath, float Rush, float Bite, float Health, float Rest, float Call)
{
    const float Steps = 200;
    static float Fit(float v) => Math.Clamp(MathF.Round(v * Steps), 0, 255) / Steps;
    public MountGear Rounded() => new(Fit(Speed), Fit(Breath), Fit(Rush), Fit(Bite), Fit(Health), Fit(Rest), Fit(Call));
    internal void Write(Net.WireWriter w) { foreach (float v in (ReadOnlySpan<float>)[Speed, Breath, Rush, Bite, Health, Rest, Call]) w.U8((byte)MathF.Round(v * Steps)); }
    internal static MountGear Read(ref Net.WireReader r) => new(r.U8() / Steps, r.U8() / Steps, r.U8() / Steps, r.U8() / Steps, r.U8() / Steps, r.U8() / Steps, r.U8() / Steps);
}

/// <summary>How a mount grows: its level, its bond and its tack.</summary>
public static class MountCare
{
    public const int MostHearts = 5, FirstBond = 20, FeedBond = 15, MostName = 16;
    /// <summary>Seconds before a mount is hungry again.</summary>
    public const float FedFor = 180;
    /// <summary>Learns at this rate until it has caught up with its hero.</summary>
    public const int CatchUp = 2;
    static readonly int[] Needs = [0, 60, 200, 500, 1000, 2000];

    /// <summary>0 to 5. Reached by riding, fighting side by side, and feeding.</summary>
    public static int Hearts(int bond) { int n = 0; while (n < MostHearts && bond >= Needs[n + 1]) n++; return n; }
    /// <summary>How far along to the next heart, 0 to 1.</summary>
    public static float Along(int bond) { int n = Hearts(bond); return n >= MostHearts ? 1 : (float)(bond - Needs[n]) / (Needs[n + 1] - Needs[n]); }

    /// <summary>What each heart and each skill rank gives.</summary>
    public const float HeartBite = 0.05f, HeartHealth = 0.04f, HeartBreath = 0.02f, BondBite = 0.08f, BondRest = 0.10f, WhistleCall = 0.08f, TackMore = 0.10f, LeapMore = 0.08f, LeapWider = 0.25f, StrikeSooner = 0.10f;

    public static int IndexOf(Hero h, Guid mount) => h.Stable.FindIndex(m => m.Id == mount);
    /// <summary>The name its owner gave it, or that of its kind.</summary>
    public static string NameOf(MountRecord r) => r.Name.Length > 0 ? r.Name : r.Kind.ToString();
    public static ItemInstance? Worn(Hero h, MountRecord r, string slot)
    {
        if (h.Items is { } mine) foreach (var id in r.Tack) if (mine.Find(id) is { } i && mine.Def(i)?.Tack == slot) return i;
        return null;
    }

    /// <summary>Counts what the hero's gear and skills, its tack and its bond do for a mount.</summary>
    public static (MountGear Gear, float Armour) GearOf(Hero h, MountRecord r)
    {
        int hearts = Hearts(r.Bond), bond = Rank(h, "riding.bond"); float more = 1 + TackMore * Rank(h, "riding.tack");
        float speed = 0, breath = hearts * HeartBreath, rush = 0, bite = hearts * HeartBite + bond * BondBite, health = hearts * HeartHealth, armour = 0;
        foreach (string slot in TackSlots.All)
        {
            if (Worn(h, r, slot) is not { } i || h.Items!.Def(i)?.Perks is not { } p) continue;
            float q = PieceIsWorth(i, h.Level) * more; speed += p.Speed * q; breath += p.Breath * q; rush += p.Rush * q; bite += p.Bite * q; health += p.Health * q; armour += p.Armour * q;
        }
        return (new MountGear(speed, breath, rush, bite, health, bond * BondRest, Rank(h, "riding.whistle") * WhistleCall).Rounded(), armour);
    }
    /// <summary>How much of its perks a piece gives a hero of this level, before the Tack skill.</summary>
    public static float PieceIsWorth(ItemInstance i, int heroLevel) => HeroStats.Quality(i.Level, heroLevel) * HeroStats.ArmourRarity(i.Rarity);
    public static int Rank(Hero h, string node) => h.Skills?.Rank(node) ?? 0;

    /// <summary>Brings a living mount up to date with its record.</summary>
    public static void Refresh(Hero h, Mount m)
    {
        if (IndexOf(h, m.Record) is var i && i < 0) return;
        var r = h.Stable[i]; m.Level = r.Level; m.Breed = r.Breed; (m.Gear, m.Armour) = GearOf(h, r); var look = LookOf(h, r); if (look != m.Look) m.Look = look;
    }
    static TackLook LookOf(Hero h, MountRecord r) { string Of(string slot) => Worn(h, r, slot)?.Def.Value ?? ""; var l = new TackLook(Of(TackSlots.Saddle), Of(TackSlots.Barding), Of(TackSlots.Bell)); return l == TackLook.Plain ? TackLook.Plain : l; }

    /// <summary>The mount at a hero's side learns what the hero learns. It never overtakes them, and one that has been left behind learns faster.</summary>
    public static void Learn(SimContext ctx, Hero h, int xp)
    {
        if (h.Companion is not { } m || IndexOf(h, m.Record) is var i && i < 0) return;
        var r = h.Stable[i]; int level = Math.Clamp(r.Level, 1, h.Level); long have = r.Xp + (long)xp * (level < h.Level ? CatchUp : 1);
        while (level < h.Level && have >= Formulas.XpToNext(level)) { have -= Formulas.XpToNext(level); level++; ctx.Events.Add(new MountGrew(ctx.Tick, h.Id, m.Id, level)); }
        if (level == h.Level) have = Math.Min(have, h.Xp);
        h.Stable[i] = r with { Level = level, Xp = have }; m.Level = level;
    }

    public static void AddBond(SimContext ctx, Hero h, int index, int bond)
    {
        var r = h.Stable[index]; int was = Hearts(r.Bond), now = Hearts(r.Bond + bond); if (r.Bond >= Needs[MostHearts]) return;
        h.Stable[index] = r with { Bond = Math.Min(Needs[MostHearts], r.Bond + bond) }; if (now > was && h.Companion is { } m && m.Record == r.Id) ctx.Events.Add(new BondGrew(ctx.Tick, h.Id, m.Id, now));
    }

    /// <summary>What a new hero's friend starts as: level with the hero, so nobody has to begin again for a new mount.</summary>
    public static MountRecord Fresh(Hero h, MountKind kind, Guid id, byte breed = 0) => new(id, kind, breed, "", Math.Max(1, h.Level), h.Xp, FirstBond, []);

    /// <summary>Why this cannot be done, as far as anyone but the host can tell, or null.</summary>
    public static string? WhyNot(Hero h, MountOrder order)
    {
        int at = IndexOf(h, order.Mount); if (at < 0) return "that mount is not yours"; var r = h.Stable[at];
        switch (order)
        {
            case FeedMount: return Hearts(r.Bond) >= MostHearts ? "it could not like you more" : null;
            case PutOnTack o: return h.Items?.Find(o.Item) is not { } i || h.Items.Def(i) is not { } d ? "you no longer have that" : d.Tack is null ? "that is not for a mount" : r.Tack.Contains(o.Item) ? "already in use" : null;
            case TakeOffTack o: return !r.Tack.Contains(o.Item) ? "it is not wearing that" : h.Items is { Full: true } ? "your bag is full" : null;
            case ReleaseMount: return h.Stable.Count < 2 ? "it is the only mount you have" : h.Riding?.Record == r.Id ? "step off first" : null;
            default: return null;
        }
    }

    /// <summary>A name fit to show to others.</summary>
    public static string Clean(string name)
    {
        var s = new string([.. name.Where(c => !char.IsControl(c) && !char.IsSurrogate(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)]).Trim(); return s.Length > MostName ? s[..MostName].Trim() : s;
    }
}
