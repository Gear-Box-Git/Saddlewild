using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

/// <summary>Asks a hero near by to trade. If they have asked already, this says yes.</summary>
public sealed record AskToTrade(EntityId With) : IHeroCommand;
/// <summary>Puts this many of something from the bag on the table. None takes it back.</summary>
public sealed record OfferItem(Guid Item, int Count) : IHeroCommand;
/// <summary>Agrees to what was on the table at that version, so nothing can be changed at the last moment.</summary>
public sealed record AgreeToTrade(uint Version) : IHeroCommand;
public sealed record LeaveTrade : IHeroCommand;

public sealed record TradeAsked(uint Tick, EntityId Hero, EntityId From) : IPersonalEvent;
/// <summary>The whole table as one side sees it, after every change.</summary>
public sealed record TradeTable(uint Tick, EntityId Hero, EntityId With, uint Version, IReadOnlyList<ItemInstance> Mine, IReadOnlyList<ItemInstance> Theirs, bool Agreed, bool TheyAgreed) : IPersonalEvent;
/// <param name="Why">In words for the player. Empty if the trade was made.</param>
public sealed record TradeEnded(uint Tick, EntityId Hero, EntityId With, bool Made, string Why) : IPersonalEvent;

/// <summary>Trades between two heroes who stand close. Runs on the host only. Things stay in their owner's bag until both have agreed to the same table, and then change hands in one tick.</summary>
public sealed class TradeSystem : ISimSystem
{
    public const float Reach = 10, AskSeconds = 60; public const int MostItems = 12;
    sealed class Side(Hero hero) { public Hero Hero = hero; public readonly List<(Guid Item, int Count)> Offer = []; public bool Agreed; }
    sealed class Table(Hero a, Hero b) { public readonly Side A = new(a), B = new(b); public uint Version; public bool Told; public Side Of(Hero h) => A.Hero == h ? A : B; public Side Other(Hero h) => A.Hero == h ? B : A; }
    readonly List<Table> _tables = []; readonly List<(Hero From, Hero To, uint Until)> _asked = []; uint _version;

    public void Step(SimContext ctx)
    {
        foreach (var (h, c) in ctx.Commands)
        {
            string? no = c switch { AskToTrade a => Ask(ctx, h, a.With), OfferItem o => Offer(h, o), AgreeToTrade g => Agree(h, g.Version), LeaveTrade => Leave(ctx, h), _ => null };
            if (no is not null) ctx.Events.Add(new Refused(ctx.Tick, h.Id, no));
        }
        _asked.RemoveAll(q => q.Until <= ctx.Tick || !Near(ctx, q.From, q.To));
        for (int i = _tables.Count - 1; i >= 0; i--)
        {
            var t = _tables[i];
            if (!Near(ctx, t.A.Hero, t.B.Hero)) { End(ctx, t, "You are too far apart to trade."); continue; }
            foreach (var s in new[] { t.A, t.B }) if (s.Offer.RemoveAll(o => WhyNot(s.Hero, o.Item, o.Count) is not null) > 0) Change(t);          // used, put on or broken down meanwhile
            if (t.A.Agreed && t.B.Agreed) { Make(ctx, t); continue; }
            if (t.Told) continue; t.Told = true; Tell(ctx, t, t.A, t.B); Tell(ctx, t, t.B, t.A);
        }
    }

    static bool Near(SimContext ctx, Hero a, Hero b) => a.Alive && b.Alive && ctx.Find(a.Id) == a && ctx.Find(b.Id) == b && Vector3.Distance(a.Feet, b.Feet) < Reach;
    Table? At(Hero h) => _tables.Find(t => t.A.Hero == h || t.B.Hero == h);
    void Change(Table t) { t.Version = ++_version; t.A.Agreed = t.B.Agreed = false; t.Told = false; }

    string? Ask(SimContext ctx, Hero h, EntityId with)
    {
        if (ctx.Find(with) is not Hero o || o == h || o.Items is null || h.Items is null) return "nobody to trade with";
        if (!Near(ctx, h, o)) return "too far away to trade"; if (At(h) is not null) return "you are trading already"; if (At(o) is not null) return $"{o.Name} is trading already";
        if (_asked.RemoveAll(q => q.From == o && q.To == h) > 0) { _asked.RemoveAll(q => q.From == h || q.From == o); var t = new Table(o, h); Change(t); _tables.Add(t); return null; }
        if (_asked.Exists(q => q.From == h && q.To == o)) return $"{o.Name} has not answered yet";
        _asked.Add((h, o, ctx.Tick + (uint)(AskSeconds * SimConst.TicksPerSecond))); ctx.Events.Add(new TradeAsked(ctx.Tick, o.Id, h.Id)); return null;
    }

    string? Offer(Hero h, OfferItem o)
    {
        if (At(h) is not { } t) return "you are not trading"; var mine = t.Of(h).Offer; int at = mine.FindIndex(m => m.Item == o.Item);
        if (o.Count <= 0) { if (at >= 0) { mine.RemoveAt(at); Change(t); } return null; }
        if (WhyNot(h, o.Item, o.Count) is { } no) return no; if (at < 0 && mine.Count >= MostItems) return $"only {MostItems} things at a time";
        if (at < 0) mine.Add((o.Item, o.Count)); else mine[at] = (o.Item, o.Count); Change(t); return null;
    }
    /// <summary>Why this cannot be put on the table, in words for the player.</summary>
    public static string? WhyNot(Hero h, Guid item, int count) =>
        h.Items?.Find(item) is not { } i ? "you no longer have that" : h.Items.Def(i) is null ? "made by a newer version of the game" : h.Items.IsWorn(item) ? "take it off first" : count > i.Count ? "you do not have that many" : null;

    string? Agree(Hero h, uint version)
    {
        if (At(h) is not { } t) return "you are not trading"; if (version != t.Version) return "the offer has just changed"; if (t.A.Offer.Count + t.B.Offer.Count == 0) return "there is nothing on the table";
        t.Of(h).Agreed = true; t.Told = false; return null;
    }
    string? Leave(SimContext ctx, Hero h)
    {
        _asked.RemoveAll(q => q.From == h || q.To == h); if (At(h) is not { } t) return null; var other = t.Other(h).Hero; _tables.Remove(t);
        ctx.Events.Add(new TradeEnded(ctx.Tick, h.Id, other.Id, false, "You stopped trading.")); ctx.Events.Add(new TradeEnded(ctx.Tick, other.Id, h.Id, false, $"{h.Name} stopped trading.")); return null;
    }

    void Make(SimContext ctx, Table t)
    {
        List<ItemInstance> Take(Side s) => [.. s.Offer.Select(o => s.Hero.Items!.HandOver(o.Item, o.Count))];
        var (fromA, fromB) = (Take(t.A), Take(t.B));          // both hand over before either receives, so a full bag can still swap
        foreach (var i in fromA) LootSystem.Give(ctx, t.B.Hero, i, t.A.Hero.Centre); foreach (var i in fromB) LootSystem.Give(ctx, t.A.Hero, i, t.B.Hero.Centre);
        End(ctx, t, null);
    }
    void End(SimContext ctx, Table t, string? why)
    {
        _tables.Remove(t); ctx.Events.Add(new TradeEnded(ctx.Tick, t.A.Hero.Id, t.B.Hero.Id, why is null, why ?? "")); ctx.Events.Add(new TradeEnded(ctx.Tick, t.B.Hero.Id, t.A.Hero.Id, why is null, why ?? ""));
    }
    static void Tell(SimContext ctx, Table t, Side me, Side they)
    {
        static List<ItemInstance> Shown(Side s) => [.. s.Offer.Select(o => s.Hero.Items!.Find(o.Item)!).Zip(s.Offer, (i, o) => i with { Count = o.Count, Traits = i.Traits ?? [] })];
        ctx.Events.Add(new TradeTable(ctx.Tick, me.Hero.Id, they.Hero.Id, t.Version, Shown(me), Shown(they), me.Agreed, they.Agreed));
    }
}
