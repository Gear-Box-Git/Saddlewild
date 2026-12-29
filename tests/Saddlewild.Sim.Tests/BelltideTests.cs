using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.World; using Saddlewild.Sim.Quests;
using Xunit; using Xunit.Abstractions;

/// <summary>The Belltide Sea: every isle of the story can be walked to, and nothing stands inside a wall.</summary>
public class BelltideTests
{
    static readonly ReachPlan Plan = ReachPlan.Default; internal static readonly IContentDb Db = ContentDb.Load();
    static LocationDef Place(string id) => Plan.Locations.First(l => l.Id.Value == "location." + id);

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void TheSandbarsCanBeWalkedFromTheHarbourToEveryIsleOfTheStory(uint seed)
    {
        var w = new SimWorld(seed); var land = w.Terrain; var bad = new List<string>();
        foreach (var bar in Plan.Sandbars)
        {   // every cube that can be reached from its first point, keeping to ground that is dry or knee deep
            Vector2 a = bar.Course[0], b = bar.Course[^1], lo = bar.Course.Aggregate(Vector2.Min) - new Vector2(30), hi = bar.Course.Aggregate(Vector2.Max) + new Vector2(30);
            var start = ((int)a.X, (int)a.Y); var seen = new HashSet<(int X, int Z)> { start }; var todo = new Queue<(int X, int Z)>([start]); float High(int x, int z) => land.GroundAt(x + .25f, z + .25f);
            while (todo.TryDequeue(out var p)) foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var q = (X: p.X + dx, Z: p.Z + dz); float h = High(q.X, q.Z); if (q.X < lo.X || q.X > hi.X || q.Z < lo.Y || q.Z > hi.Y || h < land.WaterLevel - .9f || h - High(p.X, p.Z) > 1.05f) continue;
                    if (seen.Add(q)) todo.Enqueue(q);
                }
            if (!seen.Contains(((int)b.X, (int)b.Y))) bad.Add(bar.Id.Value);
        }
        Assert.True(bad.Count == 0, $"seed {seed}: no dry way along {string.Join(", ", bad)}");
    }

    /// <summary>In some worlds an islet stood where the Caller's Spire's finbacks live, and they began ashore.</summary>
    [Fact] public void SwimmersStartInDeepWaterInAThousandWorlds()
    {
        var schools = Db.All<PackDef>().Where(p => p.Members.All(m => Db.Get<EnemyDef>(new(m)).Swims)).ToArray(); Assert.NotEmpty(schools); var ashore = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(1, 1001, seed =>
        {
            var land = new ReachGenerator();
            foreach (var p in schools) for (int k = 0; k < 9; k++)
                {
                    var (z, x) = MathF.SinCos(k * MathF.PI / 4); var at = (p.Centre + new Vector2(x, z) * (k == 0 ? 0 : 6)) * 2;
                    if (land.SurfaceCube((uint)seed, (int)at.X, (int)at.Y) > ReachGenerator.WaterCube - 4) { ashore.Add($"{p.Id} in world {seed}"); break; }
                }
        });
        Assert.True(ashore.IsEmpty, string.Join(", ", ashore.Take(20)));
    }

    /// <summary>The keenest of them sees 14 m, and a pack stands about 3 m wide.</summary>
    [Fact] public void NobodyWakesUpNextToAPack()
    {
        var fires = Db.All<SpotDef>().Where(s => s.Kind == SpotKind.Campfire && Db.Get<LocationDef>(s.Location).Region == Region.BelltideSea).ToArray(); Assert.NotEmpty(fires);
        foreach (var f in fires) foreach (var p in Db.All<PackDef>()) Assert.True(Vector2.Distance(p.Centre, f.Centre) > 17, $"{p.Id} is {Vector2.Distance(p.Centre, f.Centre):0} m from {f.Id}");
    }

    [Theory] [InlineData("belltide_harbour", "belltide_harbour", 0, 0, 50)] [InlineData("lantern_shoals", "lantern_shoals", 0, 0, 36)] [InlineData("sunkbell_isle", "sunkbell_isle", 0, 0, 40)] [InlineData("sunken_stair", "sunken_stair", 0, 0, 30)] [InlineData("long_vesper", "long_vesper", 0, 0, 62)] [InlineData("tidemaw_deep", "tidemaw_deep", 0, 0, 62)]
    [InlineData("crab_flats", null, -20, 10, 34)] [InlineData("magpie_wreck", null, 4, 14, 34)] [InlineData("gull_isle", null, 0, 10, 30)] [InlineData("seal_rocks", null, 0, 0, 30)] [InlineData("callers_spire", null, 0, 12, 32)] [InlineData("turtle_strand", null, 0, 8, 30)] [InlineData("saltwind_point", null, 4, 4, 34)]
    public void EverybodyAndEveryChestThereCanBeReached(string id, string? campfire, float x, float z, float within)
    {
        var place = Place(id); var bad = new List<string>();
        foreach (uint seed in new[] { 7u, 41u, 20261229u })
        {
            var w = new SimWorld(seed); var db = w.Context.Content; var from = place.Centre + new Vector2(x, z); if (campfire is not null) from = db.Get<SpotDef>(new($"spot.{campfire}.campfire")).Centre + new Vector2(2.2f, 1.4f);
            var flat = MarrowTests.Walk(w, w.OnGround(from.X, from.Y), place.Centre, within);
            foreach (var p in db.All<PackDef>()) if (p.Location == place.Id && Vector2.Distance(p.Centre, place.Centre) < within - 4 && !p.Members.All(m => db.Get<EnemyDef>(new(m)).Swims) && !MarrowTests.Reached(flat, p.Centre, 1.5f)) bad.Add($"{seed}: {p.Id}");
            foreach (var s in db.All<SpotDef>()) if (s.Location == place.Id && !MarrowTests.Reached(flat, s.Centre, 2)) bad.Add($"{seed}: {s.Id}");
            foreach (var t in db.All<TreasureDef>()) if (t.Spot is null && t.Place == place.Id && !MarrowTests.Reached(flat, place.Centre + t.Offset, 2)) bad.Add($"{seed}: {t.Id}");
        }
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }
}

/// <summary>Its creatures: each blow lands on someone who stands still, and can be stepped away from.</summary>
public class BelltideFoesTests
{
    static (SimWorld W, Hero H, Enemy E) Facing(string kind, float gap, string attack)
    {
        var (w, h, m) = FirstField.Create(packs: false); w.Context.Actors.Remove(m); h.Companion = null; h.Level = 14; h.MaxHealth = h.Health = (int)Saddlewild.Sim.Progression.Formulas.PlayerHealth(14); h.Place(w.OnGround(0, 0), 0); var e = w.AddEnemy("enemy." + kind, 14, w.OnGround(0, -gap), 1); e.Yaw = MathF.PI;
        e.Kind = e.Kind with { Attacks = [e.Kind.Attacks.First(a => a.Name == attack) with { Then = null }] }; return (w, h, e);
    }
    static bool Struck(SimWorld w, Hero h, Enemy e, Func<float, InputFrame>? answer = null)
    {
        for (int i = 0; i < 900 && e.Attack is null; i++) { h.Input = new(w.Context.Tick, 0, default, 0, 0); w.Step(); }
        Assert.NotNull(e.Attack); bool hurt = false;
        for (int i = 0; i < 300 && (e.Attack is not null || w.Context.Projectiles.Count > 0 || w.Context.Rings.Count > 0 || i < 90); i++) { var a = e.Kind.Attacks[0]; float t = e.Attack is null ? 9 : e.AttackTime - a.Windup; h.Input = answer?.Invoke(t) ?? new(w.Context.Tick, 0, default, 0, 0); w.Step(); e.AttackWait = MathF.Max(e.AttackWait, e.Attack is null ? 9 : 0); hurt |= w.Events.Any(x => x is DamageDealt d && d.Hit.Target == h.Id && d.Hit.Damage > 0); }
        return hurt;
    }

    [Theory] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)]
    public void TheMainQuestsCanBePlayedToTheEnd(HeroClass kind)
    {
        var (w, h) = Saddlewild.Sim.Balance.Journey.Arrive(kind, Region.BelltideSea); w.Context.Random = new(7922); w.Context.Loot = new(104734); var bot = new StoryBot(w, h) { Region = Region.BelltideSea }; var last = BelltideTests.Db.Get<QuestDef>(new("quest.main.13"));
        for (int t = 0; t < 3600 * 80 && QuestLog.StateOf(last, h.Facts) != QuestState.Done; t++) { h.Input = bot.Next(); w.Step(); if (w.Events.Any(e => e is LevelledUp)) Saddlewild.Sim.Balance.Lab.SpendPoints(h); }
        Assert.True(QuestLog.StateOf(last, h.Facts) == QuestState.Done, $"stood at {h.Feet:0} with {string.Join(", ", QuestLog.All(BelltideTests.Db, h.Facts).Where(v => v.State == QuestState.Active && v.Def.Region == Region.BelltideSea).Select(v => v.Def.Id + " " + v.Goals.FirstOrDefault(g => !g.Met).Goal?.Fact))}"); Assert.True(h.Facts.Has("told.dorrit.shard"));
    }

    [Theory] [InlineData("wreck_crab", "pinch", 2.5f)] [InlineData("wreck_crab", "scuttle", 7)] [InlineData("hull_crab", "sweep", 3)] [InlineData("hull_crab", "trample", 9)] [InlineData("drowned_deckhand", "prod", 3)] [InlineData("drowned_deckhand", "swing", 2.4f)] [InlineData("drowned_deckhand", "heave", 5)]
    [InlineData("drowned_lampman", "lob", 9)] [InlineData("drowned_lampman", "swat", 2.2f)] [InlineData("drowned_mate", "swing", 3)] [InlineData("drowned_mate", "heave", 6)] [InlineData("drowned_mate", "vault", 7)] [InlineData("fraught_seal", "slap", 2.4f)] [InlineData("fraught_seal", "slide", 8)] [InlineData("tide_caller", "jet", 10)] [InlineData("tide_caller", "ebb", 8)]
    public void EveryAttackLandsOnSomeoneWhoStandsStillAndMissesOneWhoMoves(string kind, string attack, float gap)
    {
        var (w, h, e) = Facing(kind, gap, attack); Assert.True(Struck(w, h, e), $"{kind} {attack} never lands");
        (w, h, e) = Facing(kind, gap, attack); float from = -(e.Kind.Attacks[0].Windup * .6f); bool marked = e.Kind.Attacks[0].Style is AttackStyle.Line or AttackStyle.Leap or AttackStyle.Volley;
        Assert.False(Struck(w, h, e, t => new(w.Context.Tick, t is > -0.12f and < -0.08f ? Buttons.Dodge : 0, t > (marked ? from : -.2f) ? new Vector2(1, 0) : default, 0, 0)), $"{kind} {attack} cannot be dodged");
    }

    [Theory] [InlineData("hull_crab", "slam")] [InlineData("fraught_seal", "bark")]
    public void TheRingsAreJumped(string kind, string attack)
    {
        var (w, h, e) = Facing(kind, 4, attack); Assert.True(Struck(w, h, e), "the ring never lands"); (w, h, e) = Facing(kind, 4, attack); Buttons last = 0;
        Assert.False(Struck(w, h, e, _ => { Buttons now = 0; foreach (var r in w.Context.Rings) if (last == 0 && (Angles.Flat(h.Feet - r.At).Length() - r.Reach) / r.Speed is > 0 and < .2f) now = Buttons.Jump; return new(w.Context.Tick, last = now, default, 0, 0); }), "the ring cannot be jumped");
    }

    [Fact] public void AFinbackHuntsASwimmerAndStaysInTheWater()
    {
        var w = new SimWorld(7); var pack = w.Context.Content.Get<PackDef>(new("pack.seal_rocks.water")); var at = new Vector3(pack.Centre.X, w.Terrain.WaterLevel - 1, pack.Centre.Y); var h = w.AddHero(HeroClass.Warden, 15, at); var e = w.AddEnemy("enemy.finback", 15, at + new Vector3(8, 0, 0), 1); bool hurt = false;
        for (int i = 0; i < 1800 && !hurt; i++) { h.Input = new(w.Context.Tick, 0, default, 0, 0); w.Step(); hurt = w.Events.Any(x => x is DamageDealt d && d.Hit.Target == h.Id); Assert.True(e.InWater || i < 30, "it left the water"); }
        Assert.True(hurt, $"it never bites: {e.Mood} {e.Feet} {h.Feet} {e.Grounded} {e.InWater} {e.Attack?.Name} {e.AttackWait} {e.Target is not null}"); h.Place(at, 0); h.Health = h.MaxHealth = 99999; for (int i = 0; i < 3600 && e.Alive; i++) { var to = Angles.FlatUnit(e.Feet - h.Feet, Vector3.UnitZ); h.Input = new(w.Context.Tick, i % 30 == 0 ? Buttons.Attack : 0, new(to.X, to.Z), Angles.Of(to), 0); w.Step(); }
        Assert.False(e.Alive, "a swimmer cannot fight back");
    }
}

/// <summary>Tidemaw: what it asks of the player, and that it can be done.</summary>
public class TidemawTests(ITestOutputHelper say)
{
    static (SimWorld W, Hero H, Enemy B) Arena(HeroClass kind, int level = 15, bool ride = false)
    {
        var w = new SimWorld(7); var h = w.AddHero(kind, level, w.OnGround(520, 1248)); if (ride) w.AddMount("mount.emberjack", h, w.OnGround(524, 1246)); w.AddPacksFromData(); int pack = w.PackNumber("pack.tidemaw_deep.boss");
        for (int i = 0; i < 61; i++) { h.Place(w.OnGround(520, 1236), 0); h.Health = h.MaxHealth; w.Step(); }
        w.Context.Actors.RemoveAll(a => a is Enemy e && e.Pack != pack); h.Health = h.MaxHealth; h.Place(w.OnGround(520, 1250), MathF.PI); return (w, h, w.Context.Actors.OfType<Enemy>().Single());
    }
    static void Begin(Enemy b, Hero h, string attack) { b.Mood = EnemyMood.Fight; b.Target = h; b.Attack = b.LastAttack = b.Kind.Named(attack); b.AttackTime = 0; b.Struck = b.Aimed = false; b.Sent = 0; b.Yaw = Angles.Of(h.Feet - b.Feet); b.AttackDirection = b.Forward; }

    [Fact] public void ItStandsInWaterThatAHeroCanWadeAndJumpIn()
    {
        var (w, h, b) = Arena(HeroClass.Warden); Assert.True(b.Feet.Y < w.Terrain.WaterLevel); w.Context.Actors.Remove(b); h.Place(w.OnGround(520, 1262), 0); for (int i = 0; i < 30; i++) { h.Input = new(w.Context.Tick, 0, default, 0, 0); w.Step(); }
        Assert.True(h.Grounded && !h.InWater, "the pool is too deep to stand in"); float y = h.Feet.Y, top = y; for (int i = 0; i < 40; i++) { h.Input = new(w.Context.Tick, Buttons.Jump, default, 0, 0); w.Step(); top = MathF.Max(top, h.Feet.Y); } Assert.True(top > y + .8f, $"a wading hero cannot jump the waves: {y} {top}");
    }

    [Fact] public void ARushIntoCoralTopplesIt()
    {
        var (w, h, b) = Arena(HeroClass.Warden); var (cx, cz) = (520 - 15f, 1270 - 10f); b.Place(w.OnGround(cx + 12, cz), 0); h.Place(w.OnGround(cx - 5, cz), 0); Begin(b, h, "rush"); float down = 0;
        for (int t = 0; t < 170 && down == 0; t++) { w.Step(); foreach (var e in w.Events) if (e is Toppled p) down = p.Seconds; }
        Assert.True(down > 3, "it ran past or through the coral");
    }

    [Fact] public void ItHasThreePhasesAndEachOpensItsOwnWay()
    {
        var (w, h, b) = Arena(HeroClass.Warden); b.Mood = EnemyMood.Fight; b.Target = h; var phases = new List<int>(); var used = new HashSet<string>();
        for (int t = 0; t < 6300; t++)
        {
            h.Health = h.MaxHealth; if (t == 1800) b.Health = b.MaxHealth / 2; if (t == 3600) b.Health = b.MaxHealth / 4; w.Step(); if (b.Attack is { } a) used.Add(b.Phase + a.Name); foreach (var e in w.Events) if (e is PhaseBegan p) phases.Add(p.Phase);
            if (t % 200 == 0) h.Place(w.OnGround(520 + (t % 400 == 0 ? 14 : -14), 1270), 0);
        }
        Assert.Equal([2, 3], phases); foreach (string a in new[] { "2jet", "3breach" }) Assert.Contains(a, used); Assert.True(used.Count(a => a[0] == '1') >= 3, string.Join(" ", used)); Assert.True(Vector2.Distance(new(b.Feet.X, b.Feet.Z), new(520, 1270)) < 40, "it left the pool");
    }

    /// <summary>Every class, alone, on foot and mounted, in three to six minutes. A scripted player says nothing about fun.</summary>
    [Theory] [InlineData(HeroClass.Warden, false)] [InlineData(HeroClass.Warden, true)] [InlineData(HeroClass.Fletcher, false)] [InlineData(HeroClass.Fletcher, true)] [InlineData(HeroClass.Stormhand, false)] [InlineData(HeroClass.Stormhand, true)] [InlineData(HeroClass.Slipknife, false)] [InlineData(HeroClass.Slipknife, true)]
    public void EveryClassCanBeatItAlone(HeroClass kind, bool ride)
    {
        var times = new System.Collections.Concurrent.ConcurrentBag<float>(); var left = new System.Collections.Concurrent.ConcurrentBag<float>();
        Parallel.For(0, 4, s =>
        {
            var (w, h, b) = Arena(kind, 15, ride); Saddlewild.Sim.Balance.Lab.SpendPoints(h); Saddlewild.Sim.Balance.Lab.Equip(h, new(kind, null, 15)); h.Health = h.MaxHealth; var bot = new FieldBot(w, h, .8f, (uint)s * 7 + 3) { Pack = b.Pack, OnFootOnly = !ride, AimError = .3f }; int t = 0;
            for (; t < 60 * 480 && h.Alive && b.Alive; t++) { h.Input = bot.Next(); w.Step(); } if (!b.Alive) times.Add(t / 60f); else left.Add((float)b.Health / b.MaxHealth);
        });
        say.WriteLine($"{kind} {(ride ? "mounted" : "on foot")}: won {times.Count} of 4 in {string.Join(" ", times.Order().Select(t => t.ToString("0")))} s, lost with {string.Join(" ", left.Select(l => l.ToString("P0")))} of its health left"); Assert.True(times.Count >= 2, $"won only {times.Count} of 4");
    }
}
