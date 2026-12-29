using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

/// <summary>Something for one hero, already in their bag or chest. The others are not told.</summary>
/// <param name="At">Where it came from, so it can be seen flying over.</param>
public sealed record LootGained(uint Tick, EntityId Hero, ContentId Item, Rarity Rarity, int Level, int Count, Vector3 At, bool ToChest) : IPersonalEvent;
public sealed record MealEnded(uint Tick, EntityId Hero) : IPersonalEvent;
public sealed record WeaponChanged(uint Tick, EntityId Hero, ContentId Weapon, IReadOnlyList<WeaponCube> Cubes) : ISimEvent;

/// <summary>Carries out what players ask to do with their things, and tells everyone when a weapon looks different.</summary>
public sealed class ItemSystem : ISimSystem
{
    public void Step(SimContext ctx)
    {
        foreach (var (h, command) in ctx.Commands)
            if (command is ItemOrder order && h.Items is { } mine) { if (mine.Do(order) is { } no) { mine.Resend(); ctx.Events.Add(new Refused(ctx.Tick, h.Id, no)); } else HeroStats.Refresh(h); }
        foreach (var a in ctx.Actors)
        {
            if (a is Hero { MealLeft: > 0 } fed && (fed.MealLeft -= SimConst.Dt) <= 0) { fed.MealLeft = 0; fed.Meal = null; HeroStats.Refresh(fed); ctx.Events.Add(new MealEnded(ctx.Tick, fed.Id)); }
            if (a is not Hero { Items: { } mine, Look: { } look } h || ReferenceEquals(mine.Told, look)) continue;
            if (mine.Told is not null) ctx.Events.Add(new WeaponChanged(ctx.Tick, h.Id, look.Weapon, look.Cubes)); mine.Told = look;
        }
    }
}

/// <summary>Personal loot: every hero near a defeated creature rolls for themselves, and it goes straight to their bag.</summary>
public sealed class LootSystem : ISimSystem
{
    /// <summary>One in this many pieces of gear is tack, for heroes who have a mount.</summary>
    public const int TackShare = 7;
    public const float Near = 60; public const int MostPotions = 5;

    public void Step(SimContext ctx)
    {
        int count = ctx.Events.Count;
        for (int i = 0; i < count; i++)
        {
            if (Actors.CalmSystem.Settled(ctx, ctx.Events[i]) is not { } e) continue;
            foreach (var a in ctx.Actors) if (a is Hero h && Vector3.Distance(h.Feet, e.Feet) < Near) GiveTable(ctx, h, e.Kind.LootTable, h.RewardLevel(e.Level), e.Centre);
        }
    }

    /// <summary>Rolls a table for one hero and hands over whatever comes.</summary>
    public static void GiveTable(SimContext ctx, Hero h, ContentId table, int level, Vector3 at)
    {
        if (h.Items is not { } mine) return;
        foreach (var item in Roll(ctx.Content, ctx.Content.Get<LootTableDef>(table), level, h.Class, ref ctx.Loot, ref mine.Dry, h.Stable.Count > 0 ? TackShare : 0)) Give(ctx, h, item, at);
    }
    public static void Give(SimContext ctx, Hero h, ContentId item, int count, Vector3 at) => Give(ctx, h, new ItemInstance(Guid.NewGuid(), item, h.Level, Rarity.Common, count, []), at);
    public static void Give(SimContext ctx, Hero h, ItemInstance item, Vector3 at)
    {
        if (h.Items is not { } mine || item.Count < 1) return;
        var def = ctx.Content.Get<ItemDef>(item.Def); bool chest = false;
        if (def.Kind == ItemKind.Potion) { int n = Math.Min(item.Count, MostPotions - h.Potions); if (n <= 0) return; h.Potions += n; item = item with { Count = n }; } else chest = mine.Add(item);
        ctx.Events.Add(new LootGained(ctx.Tick, h.Id, item.Def, item.Rarity, item.Level, item.Count, at, chest));
    }

    /// <param name="dry">How overdue gear is, counted in expected pieces. At 3 the next roll always gives one.</param>
    public static List<ItemInstance> Roll(IContentDb content, LootTableDef table, int level, HeroClass kind, ref SimRandom r, ref float dry, int tackShare = 0)
    {
        var got = new List<ItemInstance>();
        foreach (var d in table.Drops)
        {
            if (r.NextFloat() >= d.Chance) continue;
            var id = d.Item == ItemIds.AnyCube ? ItemIds.Cubes[(CubeMaterial)r.Range(0, 4)] : d.Item; got.Add(new(Guid.NewGuid(), id, 1, Rarity.Common, r.Range(d.Min, d.Max + 1), []));
        }
        dry += table.GearChance; if (table.GearChance <= 0 || r.NextFloat() >= table.GearChance && dry < 3) return got;
        dry = 0; var rarity = (Rarity)Pick(table.Rarity, ref r); got.Add(tackShare > 0 && r.Range(0, tackShare) == 0 ? Tack(content, level, rarity, ref r) : Gear(content, level, kind, rarity, ref r)); return got;
    }

    /// <summary>One piece of tack, for any mount. Each slot is equally likely.</summary>
    public static ItemInstance Tack(IContentDb content, int level, Rarity rarity, ref SimRandom r)
    {
        string slot = Mounts.TackSlots.All[r.Range(0, Mounts.TackSlots.All.Count)]; var fits = content.All<ItemDef>().Where(d => d.Tack == slot && d.Weight > 0 && d.MinLevel <= level).ToArray(); return new(Guid.NewGuid(), fits[Pick([.. fits.Select(d => (float)d.Weight)], ref r)].Id, level, rarity, 1, []);
    }

    /// <summary>One piece of gear this class can use. Each slot is equally likely.</summary>
    public static ItemInstance Gear(IContentDb content, int level, HeroClass kind, Rarity rarity, ref SimRandom r)
    {
        var slot = Slots.All[r.Range(0, Slots.All.Count)]; var fits = content.All<ItemDef>().Where(d => d.Slot == slot && d.Weight > 0 && d.MinLevel <= level && d.Suits(kind)).ToArray();
        var def = fits[Pick([.. fits.Select(d => (float)d.Weight)], ref r)];
        var gifts = Enum.GetValues<ItemTrait>().ToList(); while (gifts.Count > Math.Max(0, (int)rarity - 1)) gifts.RemoveAt(r.Range(0, gifts.Count));
        return new(Guid.NewGuid(), def.Id, level, rarity, 1, [], gifts);
    }
    static int Pick(float[] weights, ref SimRandom r)
    {
        float at = r.NextFloat() * weights.Sum(); for (int i = 0; i < weights.Length; i++) if ((at -= weights[i]) < 0) return i; return Array.FindLastIndex(weights, w => w > 0);
    }
}
