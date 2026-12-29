using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit; using Xunit.Abstractions;

/// <summary>Marrow Ford, its valley and Snapper Hollow: can people get everywhere they are meant to?</summary>
public class MarrowTests
{
    static readonly ReachPlan Plan = ReachPlan.Default;
    internal static LocationDef Place(string id) => Plan.Locations.First(l => l.Id.Value == "location." + id);

    /// <summary>Every half metre a person could walk to from a point, by the real collision, climbing one cube at a time.</summary>
    internal static HashSet<(int X, int Z)> Walk(SimWorld w, Vector3 from, Vector2 middle, float within)
    {
        var land = w.Terrain; bool Free(int x, int y, int z) => !land.Overlaps(new(x * .5f + .25f, y * .5f + .01f, z * .5f + .25f), .4f, 1.7f);
        var start = ((int)MathF.Floor(from.X * 2), (int)MathF.Round(from.Y * 2), (int)MathF.Floor(from.Z * 2)); var seen = new HashSet<(int, int, int)> { start }; var todo = new Queue<(int X, int Y, int Z)>([start]); var flat = new HashSet<(int, int)>();
        while (todo.TryDequeue(out var p))
        {
            flat.Add((p.X, p.Z));
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int x = p.X + dx, z = p.Z + dz, y = p.Y + 1; if (Vector2.Distance(new(x * .5f, z * .5f), middle) > within || !Free(x, y, z)) continue;
                while (y > p.Y - 4 && Free(x, y - 1, z)) y--;
                if (y > p.Y - 4 && seen.Add((x, y, z))) todo.Enqueue((x, y, z));
            }
        }
        return flat;
    }
    internal static bool Reached(HashSet<(int X, int Z)> flat, Vector2 at, float gap) { int r = (int)(gap * 2); for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++) if (flat.Contains(((int)MathF.Floor(at.X * 2) + x, (int)MathF.Floor(at.Y * 2) + z))) return true; return false; }

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void EveryDoorAndGateInTownCanBeWalkedTo(uint seed)
    {
        var w = new SimWorld(seed); var town = Place("marrow_ford"); var fire = w.Context.Content.Get<SpotDef>(new("spot.marrow_ford.campfire")); var flat = Walk(w, w.OnGround(fire.Centre.X + 2.2f, fire.Centre.Y + 1.4f), town.Centre, town.FlatRadius + 12);
        foreach (var s in w.Context.Content.All<SpotDef>()) if (s.Location == town.Id) Assert.True(Reached(flat, s.Centre, 1.5f), $"seed {seed}: {s.Id} cannot be reached");
        for (int k = 0; k < Plan.Roads.Count; k++)
        {
            var (a, b) = Plan.Roads[k]; if (Plan.Locations[a] != town && Plan.Locations[b] != town) continue; var other = Plan.Locations[a] == town ? Plan.Locations[b] : Plan.Locations[a];
            Assert.True(Reached(flat, town.Centre + Vector2.Normalize(other.Centre - town.Centre) * (town.FlatRadius + 4), 6), $"seed {seed}: no way out towards {other.Id}");
        }
    }

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void SnapperHollowIsOpenFromItsGateToItsMother(uint seed)
    {
        var w = new SimWorld(seed); var hollow = Place("snapper_hollow"); var fire = w.Context.Content.Get<SpotDef>(new("spot.snapper_hollow.campfire")); var flat = Walk(w, w.OnGround(fire.Centre.X + 2.2f, fire.Centre.Y + 1.4f), hollow.Centre + new Vector2(0, -50), 95);
        foreach (var p in w.Context.Content.All<PackDef>()) if (p.Location == hollow.Id) Assert.True(Reached(flat, p.Centre, 1.5f), $"seed {seed}: {p.Id} cannot be reached");
        foreach (var s in w.Context.Content.All<SpotDef>()) if (s.Location == hollow.Id) Assert.True(Reached(flat, s.Centre, 2), $"seed {seed}: {s.Id} cannot be reached");
    }

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void NobodyInAPackStartsInsideSomethingSolid(uint seed)
    {
        var w = new SimWorld(seed); w.AddPacksFromData(); var h = w.AddHero(HeroClass.Warden, 8, w.OnGround(0, 0)); int seen = 0;
        foreach (var p in w.Context.Content.All<PackDef>())
        {
            if (p.Needs is { } need) h.Facts.Add(need, 1); h.Health = h.MaxHealth; for (int i = 0; i < 61 && !w.Context.Actors.Any(a => a is Enemy e && e.Pack == w.PackNumber(p.Id.Value)); i++) { h.Place(w.OnGround(p.Centre.X, p.Centre.Y + 70), 0); w.Step(); }
            foreach (var e in w.Context.Actors.OfType<Enemy>().Where(e => e.Pack == w.PackNumber(p.Id.Value))) { seen++; Assert.False(w.Terrain.Overlaps(e.Home, e.HalfWidth, e.Height), $"{e.Def} of {p.Id} is stuck"); }
        }
        Assert.Equal(w.Context.Content.All<PackDef>().Sum(p => p.Members.Count), seen);
    }

    /// <summary>A pack that waits for a stronger hero must never be asked for before the quest has seen to it that there is one.</summary>
    [Fact] public void NoQuestSendsAnyoneToAPackThatIsNotOutYet()
    {
        var db = ContentDb.Load(); var bad = new List<string>();
        foreach (var q in db.All<Saddlewild.Sim.Quests.QuestDef>())
        {
            int sure = 0;
            foreach (var g in q.Steps.SelectMany(s => s.Goals)) if (g.Fact == "level") sure = Math.Max(sure, g.Count); else if (g.Fact.StartsWith("cleared.") && db.Get<PackDef>(new(g.Fact[8..])) is var p && p.From > sure) bad.Add($"{q.Id} asks for {p.Id}");
        }
        Assert.True(bad.Count == 0, string.Join('\n', bad));
    }

    [Fact] public void PacksAndSpotsStandOnGoodGround()
    {
        var w = new SimWorld(7); var db = w.Context.Content;
        foreach (var p in db.All<PackDef>())
        {
            var home = db.Get<LocationDef>(p.Location); Assert.InRange(p.Level, 1, 20); Assert.True(p.Level >= home.MinLevel - 1 && p.Level <= home.MaxLevel + 1, $"{p.Id} is level {p.Level} in a place for {home.MinLevel} to {home.MaxLevel}");
            foreach (string m in p.Members) { var kind = db.Get<EnemyDef>(new(m)); Assert.NotEmpty(db.Get<TextDef>(new(kind.NameKey)).Text); }
            var at = w.OnGround(p.Centre.X, p.Centre.Y); bool swims = p.Members.All(m => db.Get<EnemyDef>(new(m)).Swims); if (home.Basin == 0) Assert.True(swims ? at.Y < w.Terrain.WaterLevel - 1.5f : at.Y > w.Terrain.WaterLevel, swims ? $"{p.Id} is aground" : $"{p.Id} stands in water");
        }
        var tight = new List<string>();
        foreach (var s in db.All<SpotDef>())
        {
            if (s.Kind is SpotKind.Chest or SpotKind.Nest) continue; var by = s.Centre + (s.Kind == SpotKind.Person ? default : new Vector2(2.2f, 1.4f)); if (s.Kind is not (SpotKind.Person or SpotKind.Campfire)) by = s.Centre;
            if (w.Terrain.Overlaps(w.OnGround(by.X, by.Y), .4f, 1.7f)) tight.Add(s.Id.Value);
        }
        Assert.True(tight.Count == 0, "no room to stand: " + string.Join(", ", tight));
        Assert.All(db.All<PackDef>(), p => Assert.True(p.Centre.Length() > 15, $"{p.Id} is too near where heroes wake"));
    }

    [Fact] public void ACampfireIsWhereYouWake()
    {
        var w = new SimWorld(7); var fire = w.Context.Content.Get<SpotDef>(new("spot.marrow_ford.campfire")); var h = w.AddHero(HeroClass.Warden, 5, w.OnGround(fire.Centre.X + 3, fire.Centre.Y)); h.Campfire = w.OnGround(0, 4); int lit = 0;
        for (int t = 0; t < 120; t++) { w.Step(); lit += w.Events.Count(e => e is CampfireLit); }
        Assert.Equal(1, lit); Assert.True(Vector2.Distance(new(h.Campfire.X, h.Campfire.Z), fire.Centre) < 4);
    }

    [Fact] public void PacksSleepUntilSomeoneIsNearAndSayWhenTheyAreBeaten()
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 9, w.OnGround(0, 4)); w.AddPacksFromData(); for (int t = 0; t < 61; t++) w.Step(); int far = w.PackNumber("pack.hare_warren.1"), near = w.PackNumber("pack.clover_rest.1");
        Assert.DoesNotContain(w.Context.Actors, a => a is Enemy e && e.Pack == far); Assert.Contains(w.Context.Actors, a => a is Enemy e && e.Pack == near);
        var bot = new FieldBot(w, h) { Pack = near, OnFootOnly = true }; string? cleared = null; for (int t = 0; t < 1800 && cleared is null; t++) { h.Input = bot.Next(); w.Step(); foreach (var e in w.Events) if (e is PackCleared c) cleared = c.Pack.Value; } Assert.Equal("pack.clover_rest.1", cleared);
    }
}

/// <summary>Mother Snapper: what she asks of the player, and that it can be done.</summary>
public class MotherSnapperTests(ITestOutputHelper say)
{
    static (SimWorld W, Hero H, Enemy B) Arena(int level = 6, bool ride = false)
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, level, w.OnGround(20, -374)); if (ride) w.AddMount("mount.emberjack", h, w.OnGround(24, -372)); w.AddPacksFromData(); int pack = w.PackNumber("pack.snapper_hollow.boss"); h.Place(w.OnGround(20, -340), 0);
        for (int i = 0; i < 61; i++) { h.Place(w.OnGround(20, -340), 0); h.Health = h.MaxHealth; w.Step(); }
        w.Context.Actors.RemoveAll(a => a is Enemy e && e.Pack != pack); h.Health = h.MaxHealth; h.Place(w.OnGround(20, -374), 0); return (w, h, w.Context.Actors.OfType<Enemy>().Single());
    }
    static void Begin(SimWorld w, Enemy b, Hero h, string attack)
    {
        b.Mood = EnemyMood.Fight; b.Target = h; b.Attack = b.LastAttack = b.Kind.Attacks.First(a => a.Name == attack); b.AttackTime = 0; b.Struck = false; b.Sent = 0; b.Yaw = Angles.Of(h.Feet - b.Feet); b.AttackDirection = b.Forward;
    }
    static int Hurt(SimWorld w, Hero h) => w.Events.Sum(e => e is DamageDealt d && d.Hit.Target == h.Id ? d.Hit.Damage : 0);

    /// <summary>Stepping out through a doorway for a moment does not undo the fight. Staying away does.</summary>
    [Theory] [InlineData(3, false)] [InlineData(20, true)] public void OnlyStayingAwayLetsHerHeal(int seconds, bool healed)
    {
        var (w, h, b) = Arena(); for (int i = 0; i < 120; i++) w.Step(); Assert.Equal(EnemyMood.Fight, b.Mood); b.Health = b.MaxHealth * 9 / 10;
        void Stay(float z, int ticks) { for (int i = 0; i < ticks; i++) { h.Health = h.MaxHealth; h.Place(w.OnGround(b.Home.X, b.Home.Z + z), 0); w.Step(); } }
        Stay(40, seconds * 60); Assert.Equal(healed, b.Health == b.MaxHealth); Stay(12, 90); Assert.Equal(EnemyMood.Fight, b.Mood);
    }

    [Theory] [InlineData(false)] [InlineData(true)] public void TheWaveIsJumped(bool jump)
    {
        var (w, h, b) = Arena(); h.Place(w.OnGround(20, -378), 0); Begin(w, b, h, "stomp"); int hurt = 0; Buttons last = 0;
        for (int t = 0; t < 130; t++)
        {
            Buttons now = 0; foreach (var r in w.Context.Rings) if (jump && last == 0 && (Angles.Flat(h.Feet - r.At).Length() - r.Reach) / r.Speed is > 0 and < .2f) now = Buttons.Jump;
            h.Input = new(w.Context.Tick, last = now, default, 0, 0); w.Step(); hurt += Hurt(w, h); if (b.Attack is null) b.AttackWait = 9;
        }
        Assert.Equal(jump, hurt == 0);
    }

    [Theory] [InlineData(false)] [InlineData(true)] public void MarkedGroundIsLeft(bool leave)
    {
        var (w, h, b) = Arena(); Begin(w, b, h, "spray"); int hurt = 0, marks = 0; var spots = new List<Vector3>();
        for (int t = 0; t < 230; t++)
        {
            foreach (var e in w.Events) if (e is GroundMarked g) { marks++; spots.Add(g.At); }
            var away = Vector3.Zero; if (leave && spots.Count > 0) away = Angles.FlatUnit(h.Feet - spots[^1], Vector3.UnitX); if (away.Z > 0 && h.Feet.Z > -372) away = Vector3.UnitX;
            h.Input = new(w.Context.Tick, 0, new(away.X, away.Z), 0, 0); w.Step(); hurt += Hurt(w, h); if (b.Attack is null) b.AttackWait = 9;
        }
        Assert.Equal(4, marks); if (leave) Assert.True(hurt <= h.MaxHealth * .15f, $"{hurt}"); else Assert.True(hurt > 0);
    }

    [Fact] public void ARushIntoAPillarTopplesHer()
    {
        var (w, h, b) = Arena(); var pillar = Plan("snapper_hollow") + new Vector2(21, -176) / 2; b.Place(w.OnGround(pillar.X - 10, pillar.Y), 0); h.Place(w.OnGround(pillar.X + 5, pillar.Y), 0); Begin(w, b, h, "rush"); float down = 0;
        for (int t = 0; t < 150 && down == 0; t++) { w.Step(); foreach (var e in w.Events) if (e is Toppled p) down = p.Seconds; }
        Assert.True(down > 3, "she ran past or through the pillar"); Assert.True(b.StaggerLeft > 2);
        static Vector2 Plan(string id) => ReachPlan.Default.Locations.First(l => l.Id.Value == "location." + id).Centre;
    }

    [Fact] public void SheHasThreePhasesAndStartsAfreshWhenLeft()
    {
        var (w, h, b) = Arena(); b.Mood = EnemyMood.Fight; b.Target = h; b.AttackWait = 99; var phases = new List<int>(); bool young = false;
        for (int t = 0; t < 1500; t++)
        {
            h.Health = h.MaxHealth; if (t == 60) b.Health = b.MaxHealth / 2; if (t == 700) b.Health = b.MaxHealth / 4; w.Step(); foreach (var e in w.Events) if (e is PhaseBegan p) phases.Add(p.Phase); young |= w.Context.Actors.Count(a => a is Enemy { Alive: true }) > 1;
        }
        Assert.Equal([2, 3], phases); Assert.True(young, "nobody answered her call");
        h.Place(w.OnGround(20, -320), 0); for (int t = 0; t < 1200; t++) { h.Place(w.OnGround(20, -320), 0); w.Step(); }
        Assert.Equal(b.MaxHealth, b.Health); Assert.Equal(1, b.Phase); Assert.Equal(EnemyMood.Idle, b.Mood); Assert.Single(w.Context.Actors, a => a is Enemy { Alive: true });
    }

    [Fact] public void NobodyStandsInsideHer()
    {
        var (w, h, b) = Arena(); b.Mood = EnemyMood.Idle; float least = 9;
        for (int t = 0; t < 300; t++) { b.Place(b.Home, 0); b.Attack = null; b.AttackWait = 9; h.Health = h.MaxHealth; var to = Angles.FlatUnit(b.Feet - h.Feet, Vector3.UnitX); h.Input = new(w.Context.Tick, 0, new(to.X, to.Z), 0, 0); w.Step(); if (t > 200) least = MathF.Min(least, Angles.Flat(h.Feet - b.Feet).Length()); }
        Assert.True(least > 1.4f, $"{least}");
    }

    /// <summary>A careful player of her level wins in a few minutes, on foot and mounted. A scripted player says nothing about fun.</summary>
    [Theory] [InlineData(false)] [InlineData(true)] public void SheCanBeBeatenAtHerOwnLevel(bool ride)
    {
        var times = new System.Collections.Concurrent.ConcurrentBag<float>();
        Parallel.For(0, 8, s =>
        {
            var (w, h, b) = Arena(7, ride); var bot = new FieldBot(w, h, .8f, (uint)s * 7 + 3) { Pack = b.Pack, OnFootOnly = !ride, AimError = .3f }; int t = 0;
            for (; t < 60 * 480 && h.Alive && b.Alive; t++) { h.Input = bot.Next(); w.Step(); } if (!b.Alive) times.Add(t / 60f);
        });
        say.WriteLine($"{(ride ? "mounted" : "on foot")}: won {times.Count} of 8, {string.Join(" ", times.Order().Select(t => t.ToString("0")))} s"); Assert.True(times.Count >= 5, $"won only {times.Count} of 8");
    }
}

/// <summary>The valley's own creatures: hares that pounce from outside your reach, boars that run, bandits with long spears.</summary>
public class ValleyFoesTests
{
    static (SimWorld W, Hero H, Enemy E) Facing(string kind, float gap, string attack)
    {
        var (w, h, m) = FirstField.Create(packs: false); w.Context.Actors.Remove(m); h.Companion = null; h.Place(w.OnGround(0, 0), 0); var e = w.AddEnemy("enemy." + kind, 6, w.OnGround(0, -gap), 1); e.Yaw = MathF.PI;
        e.Kind = e.Kind with { Attacks = [e.Kind.Attacks.First(a => a.Name == attack)] }; return (w, h, e);
    }
    /// <summary>Lets it start its one attack, then does as told until the blow is over. True if it hurt.</summary>
    static bool Struck(SimWorld w, Hero h, Enemy e, Func<float, InputFrame>? answer = null)
    {
        for (int i = 0; i < 900 && e.Attack is null; i++) { h.Input = new(w.Context.Tick, 0, default, 0, 0); w.Step(); } Assert.NotNull(e.Attack); bool hurt = false;
        for (int i = 0; i < 240 && e.Attack is { } a; i++) { h.Input = answer?.Invoke(e.AttackTime - a.Windup) ?? new(w.Context.Tick, 0, default, 0, 0); w.Step(); hurt |= w.Events.Any(x => x is DamageDealt d && d.Hit.Target == h.Id && d.Hit.Damage > 0); }
        return hurt;
    }

    [Theory] [InlineData("fraught_hare", "box", 2)] [InlineData("fraught_hare", "pounce", 6)] [InlineData("fraught_boar", "gore", 2)] [InlineData("fraught_boar", "charge", 9)] [InlineData("reed_bandit", "thrust", 3)] [InlineData("reed_bandit", "sweep", 2)] [InlineData("reed_bandit", "vault", 5)]
    public void EveryAttackLandsOnSomeoneWhoStandsStillAndMissesOneWhoDodges(string kind, string attack, float gap)
    {
        var (w, h, e) = Facing(kind, gap, attack); Assert.True(Struck(w, h, e), $"{kind} {attack} never lands");
        (w, h, e) = Facing(kind, gap, attack); var aside = new Vector2(1, 0);
        Assert.False(Struck(w, h, e, t => new(w.Context.Tick, t is > -0.12f and < -0.08f ? Buttons.Dodge : 0, t > -0.2f ? aside : default, 0, 0)), $"{kind} {attack} cannot be dodged");
    }

    [Fact] public void ABoarThatRunsIntoAWallIsDazed()
    {
        // Across the floor of Snapper Hollow, at its north wall.
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 6, w.OnGround(20, -412)); var e = w.AddEnemy("enemy.fraught_boar", 6, w.OnGround(20, -396), 1);
        e.Mood = EnemyMood.Fight; e.Target = h; e.Attack = e.Kind.Attacks.First(a => a.Name == "charge"); e.Yaw = 0; e.AttackDirection = e.Forward; bool dazed = false;
        for (int i = 0; i < 150; i++) { w.Step(); dazed |= w.Events.Any(x => x is Toppled t && t.Enemy == e.Id && t.Seconds > 2); } Assert.True(dazed); Assert.True(e.StaggerLeft > 0 || e.Attack is null);
    }
}
