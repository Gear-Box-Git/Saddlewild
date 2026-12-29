using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Quests; using Saddlewild.Sim.World;
using Xunit; using Xunit.Abstractions;

/// <summary>The snow cliffs: can people get everywhere they are meant to, on foot?</summary>
public class WhitehornTests
{
    static readonly ReachPlan Plan = ReachPlan.Default;
    public static TheoryData<uint, string> Places() { var all = new TheoryData<uint, string>(); foreach (uint seed in new[] { 7u, 41u, 20261229u }) foreach (var l in Plan.Locations) if (l.Region == Region.Whitehorn) all.Add(seed, l.Id.Value); return all; }

    /// <summary>From each road that reaches the place, every pack, person, chest and fire in it, and every other road.</summary>
    [Theory, MemberData(nameof(Places))] public void EverythingInAPlaceCanBeWalkedToFromItsRoads(uint seed, string id)
    {
        var w = new SimWorld(seed); var db = w.Context.Content; var here = Plan.Locations.First(l => l.Id.Value == id); int at = Plan.Locations.ToList().IndexOf(here); var bad = new List<string>();
        var roads = Plan.Roads.Where(r => r.From == at || r.To == at).Select(r => Plan.Locations[r.From == at ? r.To : r.From]).Select(o => here.Centre + Vector2.Normalize(o.Centre - here.Centre) * (here.FlatRadius + 4)).ToList();
        var middle = here.Yard is { } y ? here.Centre + y.Offset / 2 : here.Centre; float within = here.Yard is { } g ? g.Offset.Length() / 2 + g.Radius + 8 : here.FlatRadius + 26;
        var flat = MarrowTests.Walk(w, w.OnGround(roads[0].X, roads[0].Y), middle, within);
        void Can(Vector2 to, float gap, string what) { if (!MarrowTests.Reached(flat, to, gap)) bad.Add(what); }
        foreach (var r in roads) Can(r, 4, $"the road at {r}");
        foreach (var p in db.All<PackDef>()) if (p.Location == here.Id) Can(p.Centre, 1, p.Id.Value);
        foreach (var s in db.All<SpotDef>()) if (s.Location == here.Id) Can(s.Centre, 2, s.Id.Value);
        foreach (var n in db.All<NpcDef>()) if (n.Place == here.Id) Can(n.At(db), 1, n.Id.Value);
        foreach (var t in w.Treasure.All) if (t.Place == here.Id) Can(here.Centre + t.Offset, 2, t.Id.Value);
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }

    /// <summary>An archer knocked off the edge of Snowblind Camp cannot climb back to a fight, and the hero above cannot reach it. It must turn up at home again, or the camp is never cleared.</summary>
    [Theory, InlineData(false), InlineData(true)] public void WhatFallsOffACliffGoesHomeUnlessItIsFollowed(bool followed)
    {
        var w = new SimWorld(FirstField.Seed); var home = w.OnGround(1112, -911); var h = w.AddHero(HeroClass.Warden, 14, home + new Vector3(1, 0, 0)); var e = w.AddEnemy("enemy.frost_archer", 14, home, 1);
        var below = w.OnGround(1136, -911); Assert.True(home.Y - below.Y > 12); if (followed) h.Place(below + new Vector3(3, 0, 0), 0);
        e.Place(below, 0); e.Target = h; e.Mood = EnemyMood.Fight; for (int i = 0; i < 30; i++) w.Step();
        if (followed) { Assert.Equal(EnemyMood.Fight, e.Mood); return; }
        for (int i = 0; i < 720 && Vector3.Distance(e.Feet, home) > 4; i++) w.Step(); Assert.True(Vector3.Distance(e.Feet, home) < 12, $"it is at {e.Feet}");
    }
}

/// <summary>What the four creatures of the cliffs ask of the player.</summary>
public class WhitehornFoesTests
{
    static (SimWorld W, Hero H, Enemy E) Facing(string kind, float gap, string attack)
    {
        var (w, h, m) = FirstField.Create(packs: false); w.Context.Actors.Remove(m); h.Companion = null; h.Place(w.OnGround(0, 0), 0); var e = w.AddEnemy("enemy." + kind, 14, w.OnGround(0, -gap), 1); e.Yaw = MathF.PI;
        e.Mood = EnemyMood.Fight; e.Target = h; e.Attack = e.LastAttack = e.Kind.Attacks.First(a => a.Name == attack); e.AttackDirection = e.Forward; return (w, h, e);
    }
    /// <summary>Does as told for three seconds after the attack begins. True if it hurt.</summary>
    static bool Struck(SimWorld w, Hero h, Enemy e, Func<float, InputFrame>? answer = null)
    {
        bool hurt = false; float windup = e.Attack!.Windup;
        for (int i = 0; i < 180; i++) { h.Input = answer?.Invoke(i / 60f - windup) ?? new(w.Context.Tick, 0, default, 0, 0); w.Step(); hurt |= w.Events.Any(x => x is DamageDealt d && d.Hit.Target == h.Id && d.Hit.Damage > 0); if (e.Attack is null) e.AttackWait = 9; }
        return hurt;
    }

    [Theory] [InlineData("ice_shard", "lance", 5, .3f)] [InlineData("ice_shard", "spin", 1.6f, .12f)] [InlineData("fraught_wolf", "bite", 2.6f, .12f)] [InlineData("fraught_wolf", "spring", 6, .12f)]
    [InlineData("frost_archer", "shoot", 10, .3f)] [InlineData("frost_archer", "lob", 10, -.1f)] [InlineData("frost_archer", "kick", 1.6f, .12f)]
    [InlineData("snow_ogre", "slam", 2.6f, .12f)] [InlineData("snow_ogre", "sweep", 3, .12f)] [InlineData("snow_ogre", "boulder", 10, -.1f)] [InlineData("snow_ogre", "flop", 6, .4f)]
    public void EveryAttackLandsOnSomeoneWhoStandsStillAndMissesOneWhoMoves(string kind, string attack, float gap, float before)
    {
        var (w, h, e) = Facing(kind, gap, attack); Assert.True(Struck(w, h, e), $"{kind} {attack} never lands");
        (w, h, e) = Facing(kind, gap, attack); float left = 0;       // to the side, and a dodge at the end of the warning
        Assert.False(Struck(w, h, e, t => { bool go = t > -before && t < 1.6f; left = MathF.Abs(t + .1f); return new(w.Context.Tick, left < .025f ? Buttons.Dodge : 0, go ? new(1, gap < 4 ? .6f : 0) : default, 0, 0); }), $"{kind} {attack} cannot be avoided");
    }

    /// <summary>It goes off where it fell, a moment later: time enough to step back.</summary>
    [Theory] [InlineData(false)] [InlineData(true)] public void AnIceShardShattersWhereItFalls(bool stepBack)
    {
        var (w, h, e) = Facing("ice_shard", 1.4f, "spin"); e.Attack = null; e.AttackWait = 99; e.Health = 1; int hurt = 0; Vector3? fell = null; bool down = false;
        for (int t = 0; t < 200; t++)
        {
            h.Input = new(w.Context.Tick, fell is null ? !down && t % 12 < 3 ? Buttons.Attack : 0 : stepBack && t % 20 < 3 ? Buttons.Dodge : 0, fell is { } at ? stepBack ? new(0, 1) : Angles.Flat(at - h.Feet).Length() > 1 ? new(0, -1) : default : default, 0, 0); w.Step();
            foreach (var x in w.Events) { down |= x is ActorDefeated; if (x is GroundMarked g) fell = g.At; if (x is DamageDealt { Hit: var hit } && hit.Target == h.Id) hurt += hit.Damage; }
        }
        Assert.NotNull(fell); Assert.Equal(stepBack, hurt == 0);
    }

    /// <summary>The howl hurries the rest of the pack for a while.</summary>
    [Fact] public void AWolfHowlsForThePack()
    {
        var (w, h, e) = Facing("fraught_wolf", 9, "howl"); var friend = w.AddEnemy("enemy.fraught_wolf", 14, w.OnGround(4, -9), 1); friend.Mood = EnemyMood.Fight; friend.Target = h; friend.AttackWait = 9; Struck(w, h, e); Assert.True(friend.Roused > 0);
    }

    [Fact] public void AWolfCanBeCalmed()
    {
        var (w, h, e) = Facing("fraught_wolf", 2, "bite"); e.Attack = null; e.AttackWait = 99; e.Health = e.MaxHealth / 3; bool calm = false;
        for (int t = 0; t < 900 && !calm; t++) { e.AttackWait = 99; h.Input = new(w.Context.Tick, t == 5 ? Buttons.Interact : 0, default, 0, 0); w.Step(); calm |= w.Events.Any(x => x is BeastCalmed); } Assert.True(calm); Assert.True(h.Facts.Has("calmed.enemy.fraught_wolf"));
    }
}

/// <summary>The Pale Antler: what it asks of the player, and that it can be done.</summary>
public class PaleAntlerTests(ITestOutputHelper say)
{
    static readonly Vector2 Crown = ReachPlan.Default.Locations.First(l => l.Id.Value == "location.pale_crown").Centre;
    static (SimWorld W, Hero H, Enemy B) Arena(HeroClass c = HeroClass.Warden, int level = 15, bool ride = false)
    {
        var w = new SimWorld(7); w.AddPacksFromData(p => p.Id.Value == "pack.pale_crown.boss"); var h = w.AddHero(c, level, w.OnGround(Crown.X, Crown.Y + 14)); Saddlewild.Sim.Balance.Lab.SpendPoints(h); Saddlewild.Sim.Balance.Lab.Equip(h, new(c, null, level));
        if (ride) w.AddMount("mount.emberjack", h, w.OnGround(Crown.X + 3, Crown.Y + 16)); for (int i = 0; i < 61; i++) w.Step(); h.Health = h.MaxHealth; return (w, h, w.Context.Actors.OfType<Enemy>().Single());
    }
    static void Begin(Enemy b, Hero h, string attack) { b.Mood = EnemyMood.Fight; b.Target = h; b.Attack = b.LastAttack = b.Kind.Attacks.First(a => a.Name == attack); b.AttackTime = 0; b.Struck = false; b.Sent = 0; b.Yaw = Angles.Of(h.Feet - b.Feet); b.AttackDirection = b.Forward; }
    static int Hurt(SimWorld w, Hero h) => w.Events.Sum(e => e is DamageDealt d && d.Hit.Target == h.Id ? d.Hit.Damage : 0);

    [Theory] [InlineData("stomp", 10)] [InlineData("stampede", 10)] [InlineData("icefall", 12)] [InlineData("storm", 12)] [InlineData("furrow", 10)] [InlineData("rush", 12)] [InlineData("bound", 12)] [InlineData("sweep", 3)] [InlineData("butt", 3.4f)] [InlineData("kick", 3)]
    public void EveryAttackHurtsSomeoneWhoStandsStillAndACarefulOneFarLess(string attack, float gap)
    {
        float Taken(bool careful)
        {
            float sum = 0; for (uint s = 1; s <= 6; s++)
            {
                var (w, h, b) = Arena(); b.Place(w.OnGround(Crown.X, Crown.Y), 0); h.Place(w.OnGround(Crown.X, Crown.Y + gap), 0); Begin(b, h, attack); var bot = new FieldBot(w, h, 1, s) { OnFootOnly = true };
                for (int t = 0; t < 210; t++) { var f = bot.Next(); h.Input = careful ? f with { Held = f.Held & (Buttons.Jump | Buttons.Dodge | Buttons.Skill1) } : new(w.Context.Tick, 0, default, 0, 0); w.Step(); sum += Hurt(w, h); if (b.Attack is null) b.AttackWait = 9; }
            }
            return sum / 6;
        }
        float still = Taken(false), careful = Taken(true); say.WriteLine($"{attack}: standing still {still:0}, careful {careful:0}"); Assert.True(still > 0, $"{attack} never lands"); Assert.True(careful < still * .5f, $"{attack}: {careful} against {still}");
    }

    [Fact] public void ARushIntoAPillarOfIceBringsItDown()
    {
        foreach (var (x, z) in Saddlewild.Sim.World.Structure.CrownPillars)
        {
            var (w, h, b) = Arena(); var pillar = Crown + new Vector2(x, z) / 2; var away = new Vector2(Math.Sign(x), 0); var from = pillar - away * 10; var to = pillar + away * 5; b.Place(w.OnGround(from.X, from.Y), 0); h.Place(w.OnGround(to.X, to.Y), 0); Begin(b, h, "rush"); float down = 0;
            for (int t = 0; t < 150 && down == 0; t++) { w.Step(); foreach (var e in w.Events) if (e is Toppled p) down = p.Seconds; } Assert.True(down > 3, $"it ran past or through the pillar at {x}, {z}");
        }
    }

    [Fact] public void ItShedsAnAntlerWithEachPhaseAndCallsTheIce()
    {
        var (w, h, b) = Arena(); b.Mood = EnemyMood.Fight; b.Target = h; b.AttackWait = 99; var phases = new List<int>(); int most = 0; Assert.True(b.Has("antler_left") && b.Has("antler_right"));
        for (int t = 0; t < 1500; t++)
        {
            h.Health = h.MaxHealth; if (t == 60) b.Health = b.MaxHealth / 2; if (t == 700) { Assert.True(b.Has("antler_left") && !b.Has("antler_right")); b.Health = b.MaxHealth / 4; } w.Step(); foreach (var e in w.Events) if (e is PhaseBegan p) phases.Add(p.Phase); most = Math.Max(most, w.Context.Actors.Count(a => a is Enemy { Alive: true, Boss: false }));
        }
        Assert.Equal([2, 3], phases); Assert.False(b.Has("antler_left")); Assert.True(most >= 3, "nothing answered the bell");
        for (int t = 0; t < 1500; t++) { h.Place(w.OnGround(Crown.X, Crown.Y + 60), 0); w.Step(); }
        Assert.Equal(b.MaxHealth, b.Health); Assert.Equal(1, b.Phase); Assert.True(b.Has("antler_left") && b.Has("antler_right")); Assert.Single(w.Context.Actors, a => a is Enemy { Alive: true });
    }

    public static TheoryData<HeroClass, bool> Everyone() { var all = new TheoryData<HeroClass, bool>(); foreach (var c in Enum.GetValues<HeroClass>()) foreach (bool ride in new[] { false, true }) all.Add(c, ride); return all; }
    /// <summary>A careful player who has only just come up the mountain wins in three to six minutes, whatever they are and whether or not they ride.</summary>
    [Theory, MemberData(nameof(Everyone))] public void ItCanBeBeatenByEveryoneAtItsLowestLevel(HeroClass c, bool ride)
    {
        var times = new System.Collections.Concurrent.ConcurrentBag<float>();
        Parallel.For(0, 8, s =>
        {
            var (w, h, b) = Arena(c, 15, ride); var bot = new FieldBot(w, h, .8f, (uint)s * 7 + 3) { Pack = b.Pack, OnFootOnly = !ride, AimError = .3f }; int t = 0;
            for (; t < 60 * 480 && h.Alive && b.Alive; t++) { h.Input = bot.Next(); w.Step(); } if (!b.Alive) times.Add(t / 60f);
        });
        var won = times.Order().ToArray(); say.WriteLine($"{c} {(ride ? "mounted" : "on foot")}: won {won.Length} of 8, {string.Join(" ", won.Select(t => t.ToString("0")))} s"); Assert.True(won.Length >= 5, $"won only {won.Length} of 8"); Assert.InRange(won[won.Length / 2], 160, 380);
    }
}
