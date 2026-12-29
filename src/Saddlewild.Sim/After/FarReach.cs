using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.After;

/// <summary>Quiet: nothing has happened yet. Busy: a bell is waiting for its answer, or something is fighting here. Done: answered, open or beaten.</summary>
public enum FarPhase : byte { Quiet, Busy, Done }
/// <summary>How one square's place stands. Told on every change, and again now and then to whoever is near.</summary>
public sealed record FarSiteTold(uint Tick, int X, int Z, FarPhase Phase, int Wave, int Waves) : ISimEvent;
/// <summary>One hero's share of a bell answered, a hoard opened or an echo beaten.</summary>
/// <param name="Next">For a bell: where the answer came from.</param>
public sealed record FarPrize(uint Tick, EntityId Hero, FarSiteKind Kind, int X, int Z, int League, Vector3 Next) : IPersonalEvent;
/// <summary>They will wake at an answered bell from now on.</summary>
public sealed record FarRested(uint Tick, EntityId Hero) : IPersonalEvent;

/// <summary>Which of the Reach's bosses the far side remembers.</summary>
public sealed record EchoDef(ContentId Id, ContentId Enemy) : IContentDef;

/// <summary>Fills the Far Reach: packs that roam between places, bells to ring, hoards to win and old enemies to meet again.
/// Creatures are at least level 19 and the league, and never below the strongest hero near. Everything lasts for as long as the world stays open.</summary>
public sealed class FarReach(SimWorld world) : ISimSystem
{
    public const int FirstPack = 1_000_000, BaseLevel = 19, Waves = 3; public const float BellReach = 4, ChestReach = 2.4f;
    /// <summary>Where the fire of an answered bell burns, from its middle.</summary>
    public static readonly Vector2 Fire = new(4.6f, 7.2f);
    const int Roaming = 3; const float Wake = 115, Sleep = 190, Again = 300, WaveWait = 28, Leave = 75;
    static readonly float[] Worth = [8, 5, 6];

    sealed class Group { public Vector3 At; public int Id, Turn; public float Empty; public bool Out, Beaten, Nowhere; }
    sealed class Square { public required FarSite Site; public readonly Group[] Packs = [new(), new(), new()]; public bool Laid; public FarPhase Phase; public int Wave, Own; public float Clock, Alone; public readonly HashSet<EntityId> Paid = []; public bool Out; public uint Told; }

    readonly Dictionary<(int, int), Square> _squares = []; int _next = FirstPack;
    readonly Dictionary<Region, List<PackDef>> _kin = []; readonly IReadOnlyList<EchoDef> _echoes = world.Context.Content.All<EchoDef>();
    FarLand? Land => (world.Terrain.Generator as ReachGenerator)?.Layout(world.Terrain.Seed).Far;

    /// <summary>The place in whose reach a hero stands, on any machine.</summary>
    public static FarSite? Near(VoxelWorld terrain, Hero h, float reach)
    {
        if (!h.Alive || h.Riding is not null || !FarLand.Holds(h.Feet.X) || (terrain.Generator as ReachGenerator)?.Layout(terrain.Seed).Far is not { } land) return null;
        var (x, z) = FarLand.CellAt(h.Feet.X, h.Feet.Z); var s = land.SiteOf(x, z); return Vector2.Distance(s.Centre, new(h.Feet.X, h.Feet.Z)) < reach ? s : null;
    }

    /// <summary>For scripted players: how a square stands, and where its packs roam.</summary>
    public (FarSite Site, FarPhase Phase, IReadOnlyList<Vector3> Packs) Look(int cellX, int cellZ)
    {
        var land = Land!; var s = Of(land, cellX, cellZ); if (!s.Laid) Lay(land, s); return (s.Site, s.Phase, [.. s.Packs.Where(p => !p.Nowhere).Select(p => p.At)]);
    }

    public void Step(SimContext ctx)
    {
        if (Land is not { } land) return; bool any = false;
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Hero h || !FarLand.Holds(h.Feet.X)) continue; any = true;
            if (h.Interact && Near(world.Terrain, h, BellReach) is { } s) Use(ctx, h, Of(land, s.CellX, s.CellZ));
            if (ctx.Tick % 15 == 0 && h is { Alive: true, Grounded: true }) Rest(ctx, land, h);
        }
        if (!any && _squares.Count == 0) return;
        if (ctx.Tick % 60 == 0)
        {
            foreach (var a in ctx.Actors) if (a is Hero h && FarLand.Holds(h.Feet.X)) { var (x, z) = FarLand.CellAt(h.Feet.X, h.Feet.Z); for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) if (x + i >= 0) Of(land, x + i, z + j); }
            foreach (var s in _squares.Values) Second(ctx, land, s);
        }
        else if (ctx.Tick % 6 == 0) foreach (var s in _squares.Values) if (s.Phase == FarPhase.Busy) Watch(ctx, land, s);
    }

    Square Of(FarLand land, int x, int z) { if (!_squares.TryGetValue((x, z), out var s)) _squares[(x, z)] = s = new() { Site = land.SiteOf(x, z) }; return s; }
    static float Gap(Hero h, Vector2 at) => Vector2.Distance(new(h.Feet.X, h.Feet.Z), at);
    static float Gap(Hero h, Vector3 at) => Vector2.Distance(new(h.Feet.X, h.Feet.Z), new(at.X, at.Z));
    static bool Standing(SimContext ctx, int pack) { foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && e.Pack == pack) return true; return false; }
    static bool Roused(SimContext ctx, int pack) { foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e && e.Pack == pack && e.Mood != EnemyMood.Idle) return true; return false; }
    static void Away(SimContext ctx, int pack) => ctx.Actors.RemoveAll(a => a is Enemy e && e.Pack == pack);
    static int LevelOf(SimContext ctx, Vector2 at, int league) { int most = 0; foreach (var a in ctx.Actors) if (a is Hero h && Gap(h, at) < 250) most = Math.Max(most, h.Level); return Math.Max(most, BaseLevel + league); }
    static void Tell(SimContext ctx, Square s) { s.Told = ctx.Tick; ctx.Events.Add(new FarSiteTold(ctx.Tick, s.Site.CellX, s.Site.CellZ, s.Phase, s.Wave, s.Site.Kind == FarSiteKind.Bell ? Waves : 0)); }

    // ---- once a second ----

    void Second(SimContext ctx, FarLand land, Square s)
    {
        float near = float.MaxValue; foreach (var a in ctx.Actors) if (a is Hero h) near = MathF.Min(near, Gap(h, s.Site.Centre));
        if (near < 480) { if (!s.Laid) Lay(land, s); for (int k = 0; k < Roaming; k++) Roam(ctx, land, s, k); }
        if (s.Phase != FarPhase.Quiet && near < 600 && ctx.Tick - s.Told > 180) Tell(ctx, s);
        if (s.Phase == FarPhase.Busy) { s.Clock += 1; s.Alone = near > Leave ? s.Alone + 1 : 0; if (s.Alone > 12) Calm(ctx, s); else Watch(ctx, land, s); return; }
        if (s.Phase == FarPhase.Done || s.Site.Kind == FarSiteKind.Bell) return;
        // The keepers of a hoard, and an echo, sleep until someone comes near.
        if (s.Out && near > Sleep && !Roused(ctx, s.Own)) { Away(ctx, s.Own); s.Out = false; }
        if (!s.Out && near < Wake)
        {
            s.Own = _next++; s.Out = true; var at = world.OnGround(s.Site.Centre.X, s.Site.Centre.Y); int level = LevelOf(ctx, s.Site.Centre, s.Site.League);
            if (s.Site.Kind == FarSiteKind.Echo && _echoes.Count > 0) world.Place([_echoes[Dice(s, 40) % _echoes.Count].Enemy.Value], level, at, s.Own); else world.Place(Drawn(s, 41, true, 1), level, at + new Vector3(0, 0, 4), s.Own);
        }
        if (s.Out && (Roused(ctx, s.Own) || !Standing(ctx, s.Own))) { s.Phase = FarPhase.Busy; s.Alone = 0; Tell(ctx, s); }
    }

    /// <summary>Everyone has gone or fallen: the place goes back to how it was.</summary>
    void Calm(SimContext ctx, Square s) { Away(ctx, s.Own); s.Phase = FarPhase.Quiet; s.Wave = 0; s.Out = false; s.Alone = 0; Tell(ctx, s); }

    /// <summary>Finds level ground for the packs of a square, clear of its place and out of the water.</summary>
    void Lay(FarLand land, Square s)
    {
        s.Laid = true; var g = world.Terrain; float west = (FarLand.FirstX + s.Site.CellX * FarLand.Cell) / 2f, north = (FarLand.FirstZ + s.Site.CellZ * FarLand.Cell) / 2f;
        for (int k = 0; k < Roaming; k++)
        {
            var p = s.Packs[k]; p.Nowhere = true;
            for (int t = 0; t < 10 && p.Nowhere; t++)
            {
                int d = Dice(s, 50 + k * 10 + t); var at = new Vector2(west + 20 + d % 360, north + 20 + d / 360 % 360); if (Vector2.Distance(at, s.Site.Centre) < 62) continue; bool close = false; for (int o = 0; o < k; o++) close |= !s.Packs[o].Nowhere && Vector2.Distance(at, new(s.Packs[o].At.X, s.Packs[o].At.Z)) < 80; if (close) continue;
                float h = g.GroundAt(at.X, at.Y); if (h < g.WaterLevel + 0.6f) continue; bool level = true; for (int n = 0; n < 4; n++) { float o = g.GroundAt(at.X + (n - 1) % 2 * 5, at.Y + (n - 2) % 2 * 5); level &= MathF.Abs(o - h) < 2.6f && o > g.WaterLevel; }
                if (level) { p.Nowhere = false; p.At = world.OnGround(at.X, at.Y); }
            }
        }
    }

    void Roam(SimContext ctx, FarLand land, Square s, int k)
    {
        var p = s.Packs[k]; if (p.Nowhere) return; float near = float.MaxValue; foreach (var a in ctx.Actors) if (a is Hero h) near = MathF.Min(near, Gap(h, p.At));
        if (p.Out)
        {
            if (!Standing(ctx, p.Id)) { p.Out = false; p.Beaten = true; p.Empty = 0; p.Turn++; }
            else if (near > Sleep && !Roused(ctx, p.Id)) { Away(ctx, p.Id); p.Out = false; }
            return;
        }
        if (p.Beaten) { if ((p.Empty += 1) > Again && near > Wake) p.Beaten = false; return; }
        if (near >= Wake) return;
        p.Id = _next++; p.Out = true; world.Place(Drawn(s, 90 + k + p.Turn * 7, false, 1), LevelOf(ctx, new(p.At.X, p.At.Z), land.League(p.At.X, p.At.Z)), p.At, p.Id);
    }

    // ---- who lives here ----

    static int Dice(Square s, int salt) => (int)(Noise.Hash(s.Site.CellX, s.Site.CellZ, 9000u + (uint)salt) >> 4);
    /// <summary>A company made up like one from the country this square takes after. The further out, the more there are.</summary>
    /// <param name="strong">Led by something larger, if that country has it.</param>
    IReadOnlyList<string> Drawn(Square s, int salt, bool strong, int extra)
    {
        var from = KinOf(s.Site.Kin); if (strong && from.Where(p => p.Members.Any(Elite)).ToList() is { Count: > 0 } led) from = led;
        var pick = from[Dice(s, salt) % from.Count].Members; var all = pick.ToList(); var plain = pick.Where(m => !Elite(m)).ToList(); if (plain.Count == 0) plain = all;
        int most = Math.Clamp(4 + extra + s.Site.League / 4, 4, 9); for (int i = 0; all.Count < Math.Min(most, 4 + extra + s.Site.League / 4); i++) all.Add(plain[i % plain.Count]);
        return all.Count > most ? all[..most] : all;
    }
    bool Elite(string id) => world.Context.Content.Get<EnemyDef>(new(id)).Rank == EnemyRank.Elite;
    List<PackDef> KinOf(Region r)
    {
        if (_kin.TryGetValue(r, out var all)) return all; var db = world.Context.Content;
        all = [.. db.All<PackDef>().Where(p => p.Members.Count > 1 && db.Get<LocationDef>(p.Location).Region == r && p.Members.All(m => db.Get<EnemyDef>(new(m)) is { Rank: not EnemyRank.Boss, Swims: false }))];
        return _kin[r] = all.Count > 0 || r == Region.MarrowFord ? all : KinOf(Region.MarrowFord);
    }

    // ---- bells, hoards and echoes ----

    void Use(SimContext ctx, Hero h, Square s)
    {
        if (s.Site.Kind == FarSiteKind.Bell && s.Phase == FarPhase.Quiet) { h.Interact = false; s.Phase = FarPhase.Busy; s.Wave = 0; s.Alone = 0; Send(ctx, s); return; }
        if (s.Site.Kind != FarSiteKind.Hoard || Gap(h, s.Site.Centre) > ChestReach || s.Paid.Contains(h.Id)) return;
        h.Interact = false; if (s.Phase != FarPhase.Done) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "beat its keepers first")); return; }
        Reward(ctx, s, h, default);
    }

    /// <summary>The next wave comes out of the land on one side, and knows who rang.</summary>
    void Send(SimContext ctx, Square s)
    {
        s.Wave++; s.Clock = 0; if (s.Wave == 1) s.Own = _next++; float a = Dice(s, 60 + s.Wave) % 628 / 100f; var middle = world.OnGround(s.Site.Centre.X, s.Site.Centre.Y); int first = ctx.Actors.Count;
        world.Place(Drawn(s, 70 + s.Wave, s.Wave == Waves, s.Wave - 1), LevelOf(ctx, s.Site.Centre, s.Site.League), middle + Angles.Forward(a) * 17, s.Own);
        Hero? by = null; foreach (var x in ctx.Actors) if (x is Hero { Alive: true } h && Gap(h, s.Site.Centre) < Leave && (by is null || Gap(h, s.Site.Centre) < Gap(by, s.Site.Centre))) by = h;
        for (int i = first; i < ctx.Actors.Count; i++) if (ctx.Actors[i] is Enemy e) { e.Home = middle; if (by is not null) { e.Target = by; e.Mood = EnemyMood.Alert; e.Wait = 0.6f; e.AttackWait = 1 + (i - first) * 0.4f; ctx.Events.Add(new PackStirred(ctx.Tick, e.Id)); } }
        Tell(ctx, s);
    }

    void Watch(SimContext ctx, FarLand land, Square s)
    {
        bool standing = Standing(ctx, s.Own);
        if (s.Site.Kind == FarSiteKind.Bell) { if (s.Wave < Waves) { if (!standing && s.Clock >= 2 || s.Clock > WaveWait) Send(ctx, s); return; } }
        else if (standing && !Roused(ctx, s.Own)) { s.Phase = FarPhase.Quiet; Tell(ctx, s); return; }           // they gave up the chase
        if (standing) return;
        s.Phase = FarPhase.Done; Tell(ctx, s); if (s.Site.Kind == FarSiteKind.Hoard) return;
        var next = s.Site.Kind == FarSiteKind.Bell ? Answer(land, s) : default;
        for (int i = 0; i < ctx.Actors.Count; i++) if (ctx.Actors[i] is Hero h && (h.Alive || h.DownLeft > 0) && Gap(h, s.Site.Centre) < AfterStory.Near) { Reward(ctx, s, h, next); if (s.Site.Kind == FarSiteKind.Bell) h.Campfire = FireAt(s.Site); }
    }

    static void Reward(SimContext ctx, Square s, Hero h, Vector3 next)
    {
        if (!s.Paid.Add(h.Id)) return; var (kind, league) = (s.Site.Kind, s.Site.League);
        h.Facts.Add(kind switch { FarSiteKind.Bell => "far.bells", FarSiteKind.Hoard => "far.hoards", _ => "far.echoes" }, 1); AfterStory.Raise(h, "far.league", league);
        ctx.Events.Add(new FarPrize(ctx.Tick, h.Id, kind, s.Site.CellX, s.Site.CellZ, league, next));
        AfterStory.Pay(ctx, h, Worth[(int)kind], Math.Max(h.Level, BaseLevel + league), AfterStory.Table(league), h.Centre);
    }

    /// <summary>The nearest bell still silent, and rather one further out.</summary>
    Vector3 Answer(FarLand land, Square from)
    {
        FarSite? best = null; float least = float.MaxValue;
        for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++)
        {
            if (from.Site.CellX + i < 0) continue; var s = land.SiteOf(from.Site.CellX + i, from.Site.CellZ + j); if (s.Kind != FarSiteKind.Bell || (i, j) == (0, 0) || _squares.TryGetValue((s.CellX, s.CellZ), out var known) && known.Phase == FarPhase.Done) continue;
            float d = Vector2.Distance(s.Centre, from.Site.Centre) + (s.League <= from.Site.League ? 700 : 0); if (d < least) (least, best) = (d, s);
        }
        return best is { } b ? world.OnGround(b.Centre.X, b.Centre.Y) : default;
    }

    Vector3 FireAt(in FarSite s) => world.OnGround(s.Centre.X + Fire.X + 1.6f, s.Centre.Y + Fire.Y + 1.6f);
    void Rest(SimContext ctx, FarLand land, Hero h)
    {
        var (x, z) = FarLand.CellAt(h.Feet.X, h.Feet.Z); if (!_squares.TryGetValue((x, z), out var s) || s.Phase != FarPhase.Done || s.Site.Kind != FarSiteKind.Bell || Gap(h, s.Site.Centre + Fire) > 6) return;
        var at = FireAt(s.Site); if (Vector3.Distance(at, h.Campfire) < 7) return; h.Campfire = at; ctx.Events.Add(new FarRested(ctx.Tick, h.Id));
    }
}
