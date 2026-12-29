using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.After;

/// <summary>A mount race: gates to ride through in order, against the clock and three riders who never have a bad day.</summary>
/// <param name="Start">The place where it begins, and where it ends if it follows roads.</param>
/// <param name="Mount">Who it was laid out for. Any mount may try.</param>
/// <param name="Pace">Metres a second that earn gold, silver and bronze. Roads wind differently in every world, so the times are worked out from the course.</param>
/// <param name="Via">Places to pass by road, in order, each joined to the next.</param>
/// <param name="Gates">Or the gates themselves, in metres.</param>
/// <param name="Up">Height of each of those above the ground or the water, for flyers; repeated for as long as there are gates; left out for a race that is ridden.</param>
/// <param name="Every">Metres of road from one gate to the next.</param>
public sealed record RaceDef(ContentId Id, string NameKey, ContentId Start, MountKind Mount, IReadOnlyList<float> Pace, IReadOnlyList<ContentId>? Via = null, IReadOnlyList<Vector2>? Gates = null, IReadOnlyList<float>? Up = null, float Every = 70, float Wide = 6) : IContentDef
{
    public string MedalFact => Id.Value + ".medal";
    public string BestFact => Id.Value + ".best";
    /// <summary>How high a gate hangs. The finish always stands on the ground.</summary>
    public float UpAt(int gate, int of) => Up is { } u && gate < of - 1 ? u[gate % u.Count] : 0;
    /// <summary>Whether it is flown rather than ridden.</summary>
    public bool Flown => Up is not null;
}

/// <summary>A race laid out in one world: where every gate stands, and what time earns what. The same on every machine.</summary>
public sealed class RaceCourse
{
    public RaceDef Def { get; }
    /// <summary>The start, then the foot of every gate; the last is the finish.</summary>
    public IReadOnlyList<Vector3> Gates { get; }
    /// <summary>Points a few metres apart along the way, for whoever rides it by rote.</summary>
    public IReadOnlyList<Vector3> Line { get; }
    /// <summary>Metres from the start to each point of the line, and to each gate.</summary>
    public IReadOnlyList<float> Along { get; }
    public IReadOnlyList<float> GateAlong { get; }
    public float Length => Along[^1];
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World.VoxelWorld, Dictionary<ContentId, Task<RaceCourse>>> Laid = [];

    /// <summary>Lays a course out in the background, on a copy of the land, because looking at a kilometre of ground takes longer than a frame.</summary>
    public static Task<RaceCourse> Prepare(World.VoxelWorld land, IContentDb content, RaceDef def)
    {
        var known = Laid.GetOrCreateValue(land); lock (known) { if (!known.TryGetValue(def.Id, out var c)) known[def.Id] = c = Task.Factory.StartNew(() => new RaceCourse(new(land.Generator, land.Seed, land.WaterLevel), content, def), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default); return c; }
    }
    public static RaceCourse Of(World.VoxelWorld land, IContentDb content, RaceDef def) => Prepare(land, content, def).GetAwaiter().GetResult();

    RaceCourse(World.VoxelWorld land, IContentDb content, RaceDef def)
    {
        float On(Vector2 p) => MathF.Max(land.GroundAt(p.X, p.Y), land.WaterLevel); Def = def; var start = content.Get<World.LocationDef>(def.Start).Centre; var way = new List<Vector2> { start }; var marks = new List<int>();
        if (def.Via is { } via && (land.Generator as World.ReachGenerator)?.Layout(land.Seed) is { } layout)
        {
            var from = def.Start; foreach (var to in via) { way.AddRange(layout.Way(from, to).Skip(1)); from = to; }
            // Round the middle of each place on the way, where its walls and stones stand. A town has a street through it.
            foreach (var to in via.SkipLast(1).Where(l => content.Get<World.LocationDef>(l).Kind != World.LocationKind.Town))
            {
                var middle = content.Get<World.LocationDef>(to).Centre; int near = Enumerable.Range(1, way.Count - 2).MinBy(i => Vector2.DistanceSquared(way[i], middle)); var ahead = Vector2.Normalize(way[near + 1] - way[near - 1]); var side = new Vector2(-ahead.Y, ahead.X);
                if (Vector2.Dot(way[near + 1] + way[near - 1] - 2 * middle, side) < 0) side = -side;      // on the inside of the turn
                for (int i = Math.Max(1, near - 4); i <= Math.Min(way.Count - 2, near + 4); i++) { var off = way[i] - middle; float across = Vector2.Dot(off, side), on = Vector2.Dot(off, ahead); if (MathF.Abs(on) < 15) way[i] += side * MathF.Max(0, 13 * Noise(1 - MathF.Abs(on) / 15) - across); }
            }
            float since = 0; for (int i = 1; i < way.Count; i++) { since += Vector2.Distance(way[i - 1], way[i]); if (since >= def.Every) { marks.Add(i); since = 0; } }
            if (since < def.Every * 0.5f && marks.Count > 0) marks.RemoveAt(marks.Count - 1); marks.Add(way.Count - 1);
        }
        else
        {
            var last = start;
            foreach (var g in def.Gates ?? [])
            {
                // Over land there may be banks and trees between two gates, so the way round them is looked for.
                if (def.Up is null && (land.GroundAt(last.X, last.Y) > land.WaterLevel || land.GroundAt(g.X, g.Y) > land.WaterLevel)) way.AddRange(World.Footpath.Find(land, new(last.X, On(last) + 0.01f, last.Y), new(g.X, On(g), g.Y), 1.1f, 3, 8000).Skip(1).Where((_, k) => k % 2 == 1).Select(p => new Vector2(p.X, p.Z)));
                var at = way[^1]; int n = Math.Max(1, (int)(Vector2.Distance(at, g) / 5)); for (int k = 1; k <= n; k++) way.Add(Vector2.Lerp(at, g, k / (float)n)); marks.Add(way.Count - 1); last = g;
            }
        }
        var gates = new List<Vector3> { new(start.X, On(start), start.Y) }; float Up(int n) => def.UpAt(n, marks.Count);
        for (int n = 0; n < marks.Count; n++) { var p = Clear(land, way[marks[n]], Up(n)); way[marks[n]] = p; gates.Add(new(p.X, On(p) + Up(n), p.Y)); }
        for (int i = 1; i < way.Count - 1; i++) if (def.Up is null && !marks.Contains(i)) way[i] = Clear(land, way[i], 0);
        var line = new List<Vector3>(); var along = new List<float>(); var gateAlong = new List<float> { 0 };
        for (int i = 0, n = 0; i < way.Count; i++)
        {
            while (n < marks.Count - 1 && i > marks[n]) n++; float y = On(way[i]);
            if (def.Up is not null) { int before = n == 0 ? 0 : marks[n - 1]; float t = (i - before) / (float)Math.Max(1, marks[n] - before); y = MathF.Max(y, gates[n].Y + (gates[n + 1].Y - gates[n].Y) * t); }
            line.Add(new(way[i].X, y, way[i].Y)); along.Add(i == 0 ? 0 : along[^1] + Vector2.Distance(way[i - 1], way[i])); if (marks.Contains(i)) gateAlong.Add(along[^1]);
        }
        (Gates, Line, Along, GateAlong) = (gates, line, along, gateAlong);
    }

    static float Noise(float t) => t * t * (3 - 2 * t);
    /// <summary>The nearest spot with room for a rider, so that no gate stands in a tree.</summary>
    static Vector2 Clear(World.VoxelWorld land, Vector2 p, float up)
    {
        for (int k = 0; k < 60; k++)
        {
            var at = k == 0 ? p : p + new Vector2(MathF.Cos(k * 2.4f), MathF.Sin(k * 2.4f)) * MathF.Sqrt(k) * 1.6f; float y = MathF.Max(land.GroundAt(at.X, at.Y), land.WaterLevel) + up;
            if (!land.Overlaps(new(at.X, y + 0.55f, at.Y), 1.6f, 3)) return at;
        }
        return p;
    }

    public float SecondsFor(Medal m) => Length / Def.Pace[m switch { Medal.Gold => 0, Medal.Silver => 1, _ => 2 }];
    public Medal MedalFor(float seconds) => seconds <= SecondsFor(Medal.Gold) ? Medal.Gold : seconds <= SecondsFor(Medal.Silver) ? Medal.Silver : seconds <= SecondsFor(Medal.Bronze) ? Medal.Bronze : Medal.None;
    /// <summary>Where a rider who keeps the pace of a medal is after so many seconds. They set off gently.</summary>
    public (Vector3 At, float Yaw) Rival(Medal m, float seconds)
    {
        float whole = SecondsFor(m), far = Math.Clamp(seconds, 0, whole) / whole * Length; if (seconds < 3) far *= Math.Max(0, seconds) / 3;
        int lo = 0, hi = Along.Count - 1; while (hi - lo > 1) { int mid = (lo + hi) / 2; if (Along[mid] <= far) lo = mid; else hi = mid; }
        float t = Math.Clamp((far - Along[lo]) / MathF.Max(0.01f, Along[hi] - Along[lo]), 0, 1); var ahead = Line[Math.Min(hi + 1, Line.Count - 1)] - Line[Math.Max(0, lo - 1)];
        return (Vector3.Lerp(Line[lo], Line[hi], t), Angles.Of(ahead));
    }
}
public enum Medal : byte { None, Bronze, Silver, Gold }

/// <param name="Go">The tick at which the clock starts.</param>
public sealed record RaceCalled(uint Tick, EntityId Hero, ContentId Race, uint Go) : IPersonalEvent;
/// <param name="Passed">How many gates are behind them now.</param>
public sealed record RaceGate(uint Tick, EntityId Hero, ContentId Race, int Passed) : IPersonalEvent;
/// <summary>Everyone hears who came in, and when.</summary>
public sealed record RaceFinished(uint Tick, EntityId Hero, ContentId Race, int Hundredths, Medal Medal, bool Best, int Place, string Name) : ISimEvent;
public sealed record RaceLeft(uint Tick, EntityId Hero, ContentId Race, string Why) : IPersonalEvent;

/// <summary>Starts heats, watches the gates and hands out medals.</summary>
public sealed class RaceSystem(IContentDb content) : ISimSystem
{
    /// <summary>Seconds of countdown, how near the banners you must be to call a race, and how near to be taken along when a friend calls it.</summary>
    public const float CountSeconds = 3, Reach = 8, Together = 14;
    const float WalkSeconds = 10, Astray = 230;
    /// <summary>What a medal is worth the first time, and any time after that, in creatures of the rider's level.</summary>
    static readonly float[] First = [0, 5, 10, 16], Again = [1, 2, 4, 6];

    sealed class Runner { public required Hero Hero; public int Gate; public float Walking; public required Heat In; }
    sealed class Heat { public required RaceDef Def; public uint Go; public int Home; }
    readonly List<Runner> _out = [];
    public IReadOnlyList<RaceDef> All { get; } = content.All<RaceDef>();

    public RaceDef? RunBy(Hero h) => _out.Find(r => r.Hero == h)?.In.Def;

    /// <summary>The race this hero could call from here, on any machine.</summary>
    public static RaceDef? Near(IContentDb content, Hero h)
    {
        if (!h.Alive || h.Riding is null || h.Seat != 0 || Angles.Flat(h.Velocity).Length() > 6) return null;
        foreach (var r in content.All<RaceDef>()) if (Vector2.Distance(content.Get<World.LocationDef>(r.Start).Centre, new(h.Feet.X, h.Feet.Z)) < Reach) return r;
        return null;
    }

    public void Step(SimContext ctx)
    {
        for (int i = 0; i < ctx.Actors.Count; i++) if (ctx.Actors[i] is Hero { Interact: true } h && Near(ctx.Content, h) is { } race) { h.Interact = false; Call(ctx, h, race); }
        for (int i = _out.Count - 1; i >= 0; i--) if (Run(ctx, _out[i])) _out.RemoveAt(i);
    }

    void Call(SimContext ctx, Hero by, RaceDef race)
    {
        if (_out.Exists(r => r.Hero == by && ctx.Tick < r.In.Go)) return;                    // already counting
        if (ctx.World is World.VoxelWorld land) RaceCourse.Prepare(land, ctx.Content, race); var heat = new Heat { Def = race, Go = ctx.Tick + (uint)(CountSeconds * SimConst.TicksPerSecond) };
        foreach (var a in ctx.Actors)
            if (a is Hero { Alive: true, Riding: not null, Seat: 0 } h && (h == by || Vector3.Distance(h.Feet, by.Feet) < Together && !_out.Exists(r => r.Hero == h)))
            { _out.RemoveAll(r => r.Hero == h); _out.Add(new() { Hero = h, In = heat }); ctx.Events.Add(new RaceCalled(ctx.Tick, h.Id, race.Id, heat.Go)); }
    }

    /// <summary>True once they are out of it, one way or the other.</summary>
    bool Run(SimContext ctx, Runner r)
    {
        var (h, race) = (r.Hero, r.In.Def); float clock = (ctx.Tick - (float)r.In.Go) * SimConst.Dt; bool Out(string why) { ctx.Events.Add(new RaceLeft(ctx.Tick, h.Id, race.Id, why)); return true; }
        if (ctx.Find(h.Id) is null) return true;
        if (!h.Alive) return Out("");
        r.Walking = h.Riding is null ? r.Walking + SimConst.Dt : 0; if (r.Walking > WalkSeconds) return Out("You got off");
        if (ctx.World is not World.VoxelWorld land) return Out("");
        if (ctx.Tick < r.In.Go)
        {   // Nobody creeps over the line before the horn.
            var line = ctx.Content.Get<World.LocationDef>(race.Start).Centre; return Vector2.Distance(line, new(h.Feet.X, h.Feet.Z)) > Together + 2 && Out("You left before the start");
        }
        var course = RaceCourse.Of(land, ctx.Content, race); var gate = course.Gates[r.Gate + 1]; if (Vector3.Distance(gate, h.Feet) > Astray) return Out("You left the course");
        if (clock > course.SecondsFor(Medal.Bronze) * 2.5f) return Out("Out of time");
        if (h.Riding is null || !Through(race, course.Gates.Count - 1, r.Gate, gate, h)) return false;
        r.Gate++; ctx.Events.Add(new RaceGate(ctx.Tick, h.Id, race.Id, r.Gate)); if (r.Gate < course.Gates.Count - 1) return false;
        int hundredths = (int)MathF.Round(clock * 100); var medal = course.MedalFor(hundredths / 100f); var had = (Medal)h.Facts.Get(race.MedalFact);
        AfterStory.Raise(h, race.MedalFact, (int)medal); bool best = AfterStory.Best(h, race.BestFact, hundredths); h.Facts.Add("raced.any", 1);
        ctx.Events.Add(new RaceFinished(ctx.Tick, h.Id, race.Id, hundredths, medal, best, ++r.In.Home, h.Name));
        AfterStory.Pay(ctx, h, medal > had ? First[(int)medal] - First[(int)had] + Again[(int)had] : Again[(int)medal], h.Level, medal > had && medal == Medal.Gold ? new("loot.treasure") : null, h.Centre); return true;
    }

    static bool Through(RaceDef race, int of, int n, Vector3 gate, Hero h)
    {
        var at = h.Riding?.Feet ?? h.Feet; float flat = Vector2.Distance(new(at.X, at.Z), new(gate.X, gate.Z)), up = at.Y - gate.Y;
        return flat < race.Wide && (race.UpAt(n, of) > 0 ? MathF.Abs(up) < race.Wide : up > -4 && up < 14);
    }
}
