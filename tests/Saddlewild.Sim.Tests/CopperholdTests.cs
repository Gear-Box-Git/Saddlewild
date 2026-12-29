using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Balance; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit; using Xunit.Abstractions;

/// <summary>Copperhold Keep: three ways in that all lead to its castellan, and the two who must be beaten there.</summary>
public class CopperholdTests(ITestOutputHelper say)
{
    static LocationDef Place(string id) => ReachPlan.Default.Locations.First(l => l.Id.Value == "location." + id);
    static SpotDef Spot(SimWorld w, string id) => w.Context.Content.Get<SpotDef>(new("spot." + id));
    static Vector3 By(SimWorld w, Vector2 at) => w.OnGround(at.X, at.Y);

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void AllThreeWaysLeadToTheCourtAndThePit(uint seed)
    {
        var w = new SimWorld(seed); var keep = Place("copperhold_keep");
        foreach (var from in new[] { new Vector2(674, 50), Spot(w, "copperhold_keep.drain").Centre, Spot(w, "copperhold_keep.winch").Centre })
        {
            var flat = MarrowTests.Walk(w, By(w, from), keep.Centre, 90);
            foreach (var p in w.Context.Content.All<PackDef>()) if (p.Id.Value is "pack.copperhold_keep.vane" or "pack.copperhold_keep.toll") Assert.True(MarrowTests.Reached(flat, p.Centre, 1.5f), $"seed {seed}: {p.Id} cannot be reached from {from}");
        }
    }

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void EveryPackAndSpotInTheKeepCanBeWalkedTo(uint seed)
    {
        var w = new SimWorld(seed); var keep = Place("copperhold_keep"); var ways = new[] { new Vector2(674, 50), Spot(w, "copperhold_keep.drain").Centre, Spot(w, "copperhold_keep.winch").Centre }.Select(v => MarrowTests.Walk(w, By(w, v), keep.Centre, 90)).ToArray();
        foreach (var (id, at) in w.Context.Content.All<PackDef>().Where(p => p.Location == keep.Id && Vector2.Distance(p.Centre, keep.Centre) < 60).Select(p => (p.Id, p.Centre)).Concat(w.Context.Content.All<SpotDef>().Where(s => s.Location == keep.Id).Select(s => (s.Id, s.Centre))))
            Assert.True(ways.Any(f => MarrowTests.Reached(f, at, 1.5f)), $"seed {seed}: {id} cannot be reached");
    }

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)]
    public void ThePlacesRoundTheKeepAreOpen(uint seed)
    {
        var w = new SimWorld(seed); var db = w.Context.Content;
        foreach (string id in new[] { "road_gate", "sewer_mouth", "tollkeepers_house", "siege_line", "watchers_knoll" })
        {
            var at = Place(id); var out_ = at.Centre + Vector2.Normalize(ReachPlan.Default.Locations.First(l => l.Id.Value == "location.copperhold_keep").Centre - at.Centre) * -(at.FlatRadius + 5);
            var flat = MarrowTests.Walk(w, By(w, out_), at.Centre, at.FlatRadius + 14);
            foreach (var s in db.All<SpotDef>()) if (s.Location == at.Id) Assert.True(MarrowTests.Reached(flat, s.Centre, 1.5f), $"seed {seed}: {s.Id} cannot be reached");
        }
    }

    [Theory] [InlineData("sewer_mouth.drain", false)] [InlineData("sewer_mouth.drain", true)] [InlineData("watchers_knoll.winch", false)] [InlineData("watchers_knoll.winch", true)]
    public void APassageTakesYouAndYourMountBothWays(string id, bool ride)
    {
        var w = new SimWorld(7); var one = Spot(w, id); var other = w.Context.Content.Get<SpotDef>(one.To!.Value); var h = w.AddHero(HeroClass.Warden, 18, By(w, one.Centre)); var m = w.AddMount("mount.emberjack", h, By(w, one.Centre) + new Vector3(1.5f, 0, 1.5f)); if (ride) MountSystem.Climb(w.Context, m, h);
        void Press() { h.Input = new() { Held = Buttons.Interact }; w.Step(); h.Input = new(); for (int t = 0; t < 40; t++) w.Step(); }
        for (int t = 0; t < 10; t++) w.Step(); Press();
        Assert.True(Vector2.Distance(new(h.Feet.X, h.Feet.Z), other.Centre) < 2, $"stands at {h.Feet}"); Assert.Equal(ride, h.Riding is not null); Assert.True(Vector3.Distance(m.Feet, h.Feet) < 8, "the mount stayed behind"); Assert.False(w.Terrain.Overlaps(h.Feet + new Vector3(0, .02f, 0), .4f, 1.7f));
        Press(); Assert.True(Vector2.Distance(new(h.Feet.X, h.Feet.Z), one.Centre) < 2, $"came back to {h.Feet}");
    }

    [Fact] public void TheCastellanAndTheBellWaitForTheStory()
    {
        var w = new SimWorld(7); w.AddPacksFromData(p => p.Members.Contains("enemy.castellan_vane")); var h = w.AddHero(HeroClass.Warden, 19, w.OnGround(700, 50));
        for (int t = 0; t < 130; t++) w.Step(); Assert.DoesNotContain(w.Context.Actors, a => a is Enemy);
        h.Facts.Add("quest.started.quest.main.17", 1); for (int t = 0; t < 130; t++) w.Step(); Assert.Equal(19, Assert.Single(w.Context.Actors.OfType<Enemy>()).Level);
    }

    /// <summary>"Come": the wave starts at the edge and closes on the bell. Standing still is hit once and drawn inwards; a jump at the right moment is not.</summary>
    [Theory] [InlineData(false)] [InlineData(true)] public void AWaveThatClosesInMustBeJumped(bool jump)
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 19, w.OnGround(774, 50)); w.AddEnemy("enemy.hollow_toll", 19, w.OnGround(783, 50), 1); var b = w.Context.Actors.OfType<Enemy>().Single(); var come = b.Kind.Named("come")!;
        b.Mood = EnemyMood.Fight; b.Target = h; b.Attack = b.LastAttack = come; b.AttackTime = 0; b.Yaw = Angles.Of(h.Feet - b.Feet); b.AttackDirection = b.Forward; int hurt = 0; var home = b.Feet; float before = Vector3.Distance(h.Feet, home); Buttons last = 0; bool drawn = false;
        for (int t = 0; t < 170; t++)
        {
            Buttons now = 0; foreach (var r in w.Context.Rings) if (jump && last == 0 && (Angles.Flat(h.Feet - r.At).Length() - r.Reach) / r.Speed is > 0 and < .2f) now = Buttons.Jump;
            h.Input = new() { Held = now }; last = now; w.Step(); hurt += w.Events.Count(e => e is DamageDealt d && d.Hit.Target == h.Id); drawn |= Vector3.Distance(h.Feet, home) < before - .5f; if (w.Context.Rings.Count == 0 && t > 90) break; b.AttackWait = 9;
        }
        Assert.Equal(jump ? 0 : 1, hurt); Assert.Equal(!jump, drawn);
    }

    /// <summary>Every class can win alone, in the time a boss should take. The keep's own pillars, ramps and guards are part of it.</summary>
    [Theory] [InlineData("enemy.castellan_vane", 90)] [InlineData("enemy.hollow_toll", 90)]
    public void EveryClassCanBeatThemAlone(string boss, float side)
    {
        foreach (var c in Enum.GetValues<HeroClass>()) foreach (var m in new Saddlewild.Sim.Mounts.MountKind?[] { null, Saddlewild.Sim.Mounts.MountKind.Emberjack })
        {
            var s = Lab.Many(6, seed => Lab.Boss(new(c, m, 19), seed, 19, boss, side, 13)); say.WriteLine($"{boss} {c} {(m is null ? "on foot" : "riding")}: won {s.Won:P0}, {s.Seconds:0} s ({s.Quick:0}-{s.Slow:0}), lost {s.Lost:0.0} bars");
            Assert.True(s.Won >= .6f && s.Seconds is > 150 and < 390, $"{boss} against {c}: won {s.Won:P0} in {s.Seconds:0} s");
        }
    }

    /// <summary>Whoever steers decides about a passage, and a friend on the second seat comes along.</summary>
    [Fact] public void AFriendOnTheSecondSeatComesThroughToo()
    {
        var w = new SimWorld(7); SpotDef Spot(string id) => w.Context.Content.Get<SpotDef>(new(id)); var from = Spot("spot.sewer_mouth.drain"); var to = Spot(from.To!.Value.Value); var at = w.OnGround(from.Centre.X, from.Centre.Y);
        var h = w.AddHero(HeroClass.Warden, 18, at); var f = w.AddHero(HeroClass.Fletcher, 18, at); var m = w.AddMount("mount.pondback", h, at, "tuning.ride.pondback"); MountSystem.Climb(w.Context, m, h); Saddlewild.Sim.Mounts.SecondSeat.Board(w.Context, m, f); w.Step();
        Assert.Null(w.Passages.Near(w.Context, f)); h.Input = new() { Held = Buttons.Interact }; w.Step(); w.Step();
        foreach (Actor a in new Actor[] { h, f, m }) Assert.True(Vector2.Distance(new(a.Feet.X, a.Feet.Z), to.Centre) < 4, $"{a.GetType().Name} is at {a.Feet}"); Assert.Same(f, m.Passenger);
    }

    /// <summary>Guards at the foot of the wall cannot get at somebody on top of it, so they go home. On level ground they stay in the fight.</summary>
    [Theory] [InlineData(true)] [InlineData(false)] public void GuardsBelowAWallGiveUpOnSomebodyOnTopOfIt(bool up)
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 20, up ? By(w, new(790, 21)) : By(w, new(790, -4))); foreach (string id in new[] { "spear", "crossbow", "bell" }) w.AddEnemy("enemy.keepguard_" + id, 18, By(w, new(786 + id.Length, 4)), 1);
        var guards = w.Context.Actors.OfType<Enemy>().ToArray(); Assert.Equal(3, guards.Length); foreach (var g in guards) { g.Target = h; g.Mood = EnemyMood.Fight; }
        if (up) Assert.True(h.Feet.Y - guards[0].Feet.Y > 12, $"{h.Feet} over {guards[0].Feet}"); int fighting = 0;
        for (int t = 0; t < 60 * 20; t++) { h.Health = h.MaxHealth; w.Step(); if (t > 60 * 15) fighting += guards.Count(g => g.Mood == EnemyMood.Fight); }
        if (up) Assert.Equal(0, fighting); else Assert.True(fighting > 0, "they gave up on level ground");
    }

    /// <summary>A guard knocked off the wall goes back up when the fight is over. Left at the foot of it, nobody could clear the wall.</summary>
    [Fact] public void AGuardWhoFellOffTheWallGoesBackUp()
    {
        var w = new SimWorld(7); var top = By(w, new(784, 21)); w.AddEnemy("enemy.keepguard_crossbow", 18, top, 1); var g = w.Context.Actors.OfType<Enemy>().Single(); var home = g.Home; g.Place(By(w, new(784, 10)), 0); Assert.True(home.Y - g.Feet.Y > 12);
        w.AddHero(HeroClass.Warden, 18, By(w, new(900, 21))); for (int t = 0; t < 60 * 15; t++) w.Step(); Assert.True(Vector3.Distance(g.Feet, home) < 8, $"stands at {g.Feet}, home is {home}");
    }

    /// <summary>From the campfire by the toll road to the end of the story, as each class, with buttons and answers only.</summary>
    [Theory] [InlineData(HeroClass.Warden)] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)] public void TheEndingCanBeReached(HeroClass kind)
    {
        var (w, h) = Journey.Arrive(kind, Region.CopperholdKeep); var bot = new StoryBot(w, h) { Region = Region.CopperholdKeep }; int t = 0;
        for (; t < 60 * 60 * 90 && !h.Facts.Has("quest.done.quest.main.20"); t++) { h.Input = bot.Next(); w.Step(); }
        Assert.True(h.Facts.Has("quest.done.quest.main.20"), $"after {t / 3600} minutes at {h.Feet}: " + string.Join(", ", Saddlewild.Sim.Quests.QuestLog.All(w.Context.Content, h.Facts).Where(v => v.Def.Main && v.State == Saddlewild.Sim.Quests.QuestState.Active).Select(v => $"{v.Def.Id} step {v.Step}")));
    }

    /// <summary>The three shards can be won in any order. Whichever comes last opens the last chapter, and nothing before it does.</summary>
    [Fact] public void TheShardsCanBeWonInAnyOrder()
    {
        var db = ContentDb.Load(); var quests = db.All<Saddlewild.Sim.Quests.QuestDef>().Where(q => q.Main).ToDictionary(q => q.Id.Value); string Id(int n) => $"quest.main.{n:00}"; int[][] regions = [[8, 9, 10], [11, 12, 13], [14, 15, 16]];
        foreach (var order in new[] { "012", "021", "102", "120", "201", "210" })
        {
            var f = new Saddlewild.Sim.Quests.FactBook(); void Finish(int n) { f.Add("quest.started." + Id(n), 1); f.Add("quest.done." + Id(n), 1); }
            bool Open(int n) => Saddlewild.Sim.Quests.QuestLog.StateOf(quests[Id(n)], f) != Saddlewild.Sim.Quests.QuestState.Locked;
            for (int n = 1; n <= 7; n++) { Assert.True(Open(n), $"{Id(n)} is shut"); Finish(n); }
            foreach (char r in order) foreach (int n in regions[r - '0']) { Assert.False(Open(17), $"the last chapter opens before {Id(n)} in order {order}"); Assert.True(Open(n), $"{Id(n)} is shut in order {order}"); Finish(n); }
            for (int n = 17; n <= 20; n++) { Assert.True(Open(n), $"{Id(n)} is shut in order {order}"); Finish(n); }
        }
    }

    [Fact] public void TheLastChapterWaitsForEveryRegionThatIsWritten()
    {
        var quests = ContentDb.Load().All<Saddlewild.Sim.Quests.QuestDef>().ToDictionary(q => q.Id.Value); var waits = quests["quest.main.17"].NeedsQuests.Select(q => q.Value).ToArray();
        foreach (string last in new[] { "quest.main.10", "quest.main.13", "quest.main.16" }) Assert.True(!quests.ContainsKey(last) || waits.Contains(last), $"add {last} to needsQuests of quest.main.17 in data/quests/copperhold/quests.json");
    }
}
