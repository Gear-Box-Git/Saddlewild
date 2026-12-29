using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.After;

/// <summary>What there is to do for its own sake, once the story is told or before: races, dungeons rung awake again, and the Far Reach. Runs on the host only.</summary>
public sealed class AfterStory(SimWorld world) : ISimSystem
{
    public RaceSystem Races { get; } = new(world.Context.Content);
    public ReplaySystem Replays { get; } = new(world);
    public FarReach Far { get; } = new(world);

    public void Step(SimContext ctx) { Races.Step(ctx); Replays.Step(ctx); Far.Step(ctx); }

    internal const float Near = 60;
    /// <summary>Loot tables grow kinder in four steps, one for every three leagues or tolls.</summary>
    internal static ContentId Table(int league) => new("loot.far." + Math.Clamp((league + 2) / 3, 1, 4));
    /// <summary>Experience counted in creatures of this level, and one roll of a table. Nobody is paid as if they were much stronger than they are.</summary>
    internal static void Pay(SimContext ctx, Hero h, float creatures, int level, ContentId? table, Vector3 at)
    {
        level = h.RewardLevel(level); if (creatures > 0) RewardSystem.Grant(ctx, h, (int)(Formulas.EnemyXp(level) * creatures), at);
        if (table is { } t) LootSystem.GiveTable(ctx, h, t, Math.Min(level, Formulas.LevelCap), at);
    }
    /// <summary>Lifts a fact to a value, for records that only ever get better.</summary>
    internal static bool Raise(Hero h, string fact, int to) { int now = h.Facts.Get(fact); if (to <= now) return false; h.Facts.Add(fact, to - now); return true; }
    const int Slowest = 1_000_000;
    /// <summary>Best times are kept as facts, which only go up, so they are counted down from a large number.</summary>
    internal static bool Best(Hero h, string fact, int hundredths) => Raise(h, fact, Math.Max(1, Slowest - hundredths));
    /// <summary>A best time in hundredths of a second, or null.</summary>
    public static int? BestOf(Quests.IFactStore facts, string fact) => facts.Get(fact) is > 0 and var v ? Slowest - v : null;
}

/// <summary>What a player's machine knows about all this. Fed with events alone, so it is the same for a host and a guest.</summary>
public sealed class AfterView
{
    public sealed class Site { public FarPhase Phase; public int Wave, Waves; public bool Taken; public uint Told; }
    readonly Dictionary<(int, int), Site> _sites = [];
    public Site? At(int cellX, int cellZ) => _sites.GetValueOrDefault((cellX, cellZ));
    /// <summary>The square this hero stands in, as far as anything has happened there.</summary>
    public IReadOnlyDictionary<(int X, int Z), Site> Sites => _sites;
    /// <summary>Where the last bell was answered from.</summary>
    public Vector3? Answer { get; private set; }

    /// <summary>The next silent bell for this hero: the one that answered, or else the nearest.</summary>
    public World.FarSite? Seek(World.VoxelWorld terrain, Hero h)
    {
        if ((terrain.Generator as World.ReachGenerator)?.Layout(terrain.Seed).Far is not { } land) return null;
        bool Silent(World.FarSite s) => s.Kind == World.FarSiteKind.Bell && At(s.CellX, s.CellZ) is not { Phase: FarPhase.Done };
        if (Answer is { } a && World.FarLand.Holds(a.X)) { var (x, z) = World.FarLand.CellAt(a.X, a.Z); var s = land.SiteOf(x, z); if (Silent(s) && Vector2.Distance(s.Centre, new(h.Feet.X, h.Feet.Z)) < 1600) return s; }
        World.FarSite? best = null; float least = float.MaxValue; var (cx, cz) = World.FarLand.CellAt(h.Feet.X, h.Feet.Z);
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) if (cx + i >= 0 && land.SiteOf(cx + i, cz + j) is var s && Silent(s) && Vector2.Distance(s.Centre, new(h.Feet.X, h.Feet.Z)) is var d && d < least) (least, best) = (d, s);
        return best;
    }

    public ContentId? Race { get; private set; }
    public uint Go { get; private set; }
    public int Gate { get; private set; }

    public ReplayTold? Replay { get; private set; }
    /// <summary>When it was last heard of. A guest who walks far away stops hearing.</summary>
    public uint ReplayHeard { get; private set; }

    public void Hear(ISimEvent e, EntityId me)
    {
        switch (e)
        {
            case FarSiteTold t: { if (!_sites.TryGetValue((t.X, t.Z), out var s)) _sites[(t.X, t.Z)] = s = new(); (s.Phase, s.Wave, s.Waves, s.Told) = (t.Phase, t.Wave, t.Waves, t.Tick); break; }
            case FarPrize p when p.Hero == me: if (p.Kind == World.FarSiteKind.Bell) Answer = p.Next; else if (_sites.TryGetValue((p.X, p.Z), out var had)) had.Taken = true; break;
            case RaceCalled c when c.Hero == me: (Race, Go, Gate) = (c.Race, c.Go, 0); break;
            case RaceGate g when g.Hero == me: Gate = g.Passed; break;
            case RaceFinished f when f.Hero == me: Race = null; break;
            case RaceLeft l when l.Hero == me: Race = null; break;
            case ReplayTold r: (Replay, ReplayHeard) = (r, r.Tick); break;
            case ReplayEnded: Replay = null; break;
        }
    }
}
