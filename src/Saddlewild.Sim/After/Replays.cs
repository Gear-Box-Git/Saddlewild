using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.After;

/// <summary>A place whose master can be rung awake again. The bell answers whoever has beaten it once.</summary>
/// <param name="Bell">Where the small bell stands, in metres.</param>
/// <param name="Packs">Everything that wakes, by the part of its name after "pack.".</param>
/// <param name="Last">The one that ends it.</param>
/// <param name="Par">Minutes in which a good party is through.</param>
public sealed record ReplayDef(ContentId Id, ContentId Location, Vector2 Bell, IReadOnlyList<string> Packs, string Last, float Par) : IContentDef
{
    public string NeedsFact => "cleared.pack." + Last;
    public string TollFact => Id.Value + ".toll";
    public string BestFact => Id.Value + ".best";
}

public sealed record ReplayOffered(uint Tick, EntityId Hero, ContentId Replay) : IPersonalEvent;
/// <summary>Asks for a dungeon again, that many tolls deep.</summary>
public sealed record BeginReplay(ContentId Replay, int Toll) : IHeroCommand;
/// <summary>How a replay stands. Told again every few seconds, so that whoever joins late knows too.</summary>
public sealed record ReplayTold(uint Tick, ContentId Replay, int Toll, int Level, int Cleared, int Seconds) : ISimEvent;
public sealed record ReplayEnded(uint Tick, ContentId Replay, bool Won) : ISimEvent;
public sealed record ReplayWon(uint Tick, EntityId Hero, ContentId Replay, int Toll, int Seconds, bool Best) : IPersonalEvent;

/// <summary>Rings dungeons awake again: everything in them returns at once, at the level the toll asks for, and stays down once beaten.</summary>
public sealed class ReplaySystem(SimWorld world) : ISimSystem
{
    public const int MostTolls = 10; public const float Reach = 3.2f; const float Far = 260, Patience = 60;
    sealed class Run { public required ReplayDef Def; public int Toll, Level; public uint Began; public float Alone; public float Beaten; public readonly HashSet<ContentId> Cleared = []; }
    readonly List<Run> _runs = [];

    /// <summary>The bell this hero could ring from here, on any machine. It keeps quiet for whoever has not beaten the place yet.</summary>
    public static ReplayDef? Near(IContentDb content, Hero h)
    {
        if (!h.Alive || h.Riding is not null) return null;
        foreach (var r in content.All<ReplayDef>()) if (Vector2.Distance(r.Bell, new(h.Feet.X, h.Feet.Z)) < Reach && h.Facts.Has(r.NeedsFact)) return r;
        return null;
    }
    /// <summary>The deepest toll this hero may ask for: one more than they have managed.</summary>
    public static int Deepest(ReplayDef r, Quests.IFactStore facts) => Math.Clamp(facts.Get(r.TollFact) + 1, 1, MostTolls);
    /// <summary>The level of everything inside: the hero's own at the first toll, and one more for each after that.</summary>
    public static int LevelAt(IContentDb content, ReplayDef r, int hero, int toll) => Math.Max(hero, content.Get<World.LocationDef>(r.Location).MinLevel) + toll - 1;

    public void Step(SimContext ctx)
    {
        for (int i = 0; i < ctx.Actors.Count; i++) if (ctx.Actors[i] is Hero { Interact: true } h && Near(ctx.Content, h) is { } r) { h.Interact = false; ctx.Events.Add(_runs.Exists(o => o.Def == r) ? new Refused(ctx.Tick, h.Id, "it is ringing already") : new ReplayOffered(ctx.Tick, h.Id, r.Id)); }
        foreach (var (h, c) in ctx.Commands) if (c is BeginReplay b) Begin(ctx, h, b);
        for (int i = _runs.Count - 1; i >= 0; i--) if (Go(ctx, _runs[i])) _runs.RemoveAt(i);
    }

    void Begin(SimContext ctx, Hero h, BeginReplay b)
    {
        if (Near(ctx.Content, h) is not { } r || r.Id != b.Replay || _runs.Exists(o => o.Def == r) || b.Toll < 1 || b.Toll > Deepest(r, h.Facts)) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "the bell does not answer")); return; }
        int most = h.Level; foreach (var a in ctx.Actors) if (a is Hero o && Vector3.Distance(o.Feet, h.Feet) < AfterStory.Near) most = Math.Max(most, o.Level);
        var run = new Run { Def = r, Toll = b.Toll, Level = LevelAt(ctx.Content, r, most, b.Toll), Began = ctx.Tick }; world.Rouse(r.Packs, run.Level); _runs.Add(run); Tell(ctx, run);
    }
    static int Seconds(SimContext ctx, Run r) => (int)((ctx.Tick - r.Began) / SimConst.TicksPerSecond);
    static void Tell(SimContext ctx, Run r) => ctx.Events.Add(new ReplayTold(ctx.Tick, r.Def.Id, r.Toll, r.Level, r.Cleared.Count, Seconds(ctx, r)));

    bool Go(SimContext ctx, Run r)
    {
        bool won = false; int count = ctx.Events.Count;
        for (int i = 0; i < count; i++)
        {
            if (CalmSystem.Settled(ctx, ctx.Events[i]) is { } e && world.PackOf(e.Pack) is { } from && Ours(r, from)) r.Beaten += Progression.Formulas.RankXp(e.Kind.Rank);
            if (ctx.Events[i] is PackCleared p && Ours(r, p.Pack) && r.Cleared.Add(p.Pack)) { Tell(ctx, r); won |= p.Pack.Value == "pack." + r.Def.Last; }
        }
        if (won) { Won(ctx, r); return End(ctx, r, true); }
        if (ctx.Tick % 60 != 0) return false;
        bool near = false; foreach (var a in ctx.Actors) near |= a is Hero h && Vector2.Distance(new(h.Feet.X, h.Feet.Z), r.Def.Bell) < Far;
        r.Alone = near ? 0 : r.Alone + 1; if (r.Alone > Patience) return End(ctx, r, false);
        if (ctx.Tick % 120 == 0) Tell(ctx, r); return false;
    }
    static bool Ours(Run r, ContentId pack) { foreach (string p in r.Def.Packs) if (pack.Value.AsSpan(5).SequenceEqual(p)) return true; return false; }
    bool End(SimContext ctx, Run r, bool won) { world.Rest(r.Def.Packs); ctx.Events.Add(new ReplayEnded(ctx.Tick, r.Def.Id, won)); return true; }

    static void Won(SimContext ctx, Run r)
    {
        int seconds = Seconds(ctx, r); bool swift = seconds <= r.Def.Par * 60;
        foreach (var a in ctx.Actors)
        {
            if (a is not Hero h || Vector2.Distance(new(h.Feet.X, h.Feet.Z), r.Def.Bell) > Far) continue;
            AfterStory.Raise(h, r.Def.TollFact, r.Toll); bool best = AfterStory.Best(h, r.Def.BestFact, seconds * 100); h.Facts.Add("replayed.any", 1);
            ctx.Events.Add(new ReplayWon(ctx.Tick, h.Id, r.Def.Id, r.Toll, seconds, best));
            // A quarter again for all they fought through, so that clearing the place pays better than running past it, and a second roll for being quick.
            AfterStory.Pay(ctx, h, r.Beaten * 0.25f + 4, r.Level, AfterStory.Table(r.Toll), h.Centre); if (swift) AfterStory.Pay(ctx, h, 0, r.Level, new("loot.treasure"), h.Centre);
        }
    }
}
