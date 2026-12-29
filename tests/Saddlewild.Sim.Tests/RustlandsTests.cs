using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World; using Saddlewild.Sim.Balance; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Quests; using Saddlewild.Sim.Save;
using Xunit; using Xunit.Abstractions;

/// <summary>The Rustlands: that everyone can get everywhere, and that its creatures and Old Quarry ask only what a player can answer.</summary>
public class RustlandsTests
{
    static readonly ReachPlan Plan = ReachPlan.Default;
    static LocationDef Place(string id) => Plan.Locations.First(l => l.Id.Value == "location." + id);

    [Theory] [InlineData(7u)] [InlineData(41u)] [InlineData(20261229u)] [InlineData(3u)]
    public void EveryPackChestAndPersonCanBeWalkedToFromTheRoad(uint seed)
    {
        var bad = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(Plan.Locations.Where(l => l.Region == Region.Rustlands), l =>
        {
            var w = new SimWorld(seed); var db = w.Context.Content;
            // From where the first road comes in, so that the way there counts too.
            var (a, b) = Plan.Roads.First(r => Plan.Locations[r.From] == l || Plan.Locations[r.To] == l); var other = Plan.Locations[a] == l ? Plan.Locations[b] : Plan.Locations[a];
            var from = l.Centre + Vector2.Normalize(other.Centre - l.Centre) * (l.FlatRadius - 2); var yard = l.Yard!; var flat = MarrowTests.Walk(w, w.OnGround(from.X, from.Y), l.Centre + yard.Offset / 2, yard.Offset.Length() / 2 + yard.Radius + 8);
            foreach (var p in db.All<PackDef>()) if (p.Location == l.Id && !MarrowTests.Reached(flat, p.Centre, 1.5f)) bad.Add($"seed {seed}: {p.Id}");
            foreach (var s in db.All<SpotDef>()) if (s.Location == l.Id && !MarrowTests.Reached(flat, s.Centre, 2)) bad.Add($"seed {seed}: {s.Id}");
            foreach (var t in w.Treasure.All) if (t.Place == l.Id && w.Treasure.PlaceOf(w.Context, t) is var at && !MarrowTests.Reached(flat, new(at.X, at.Z), 2)) bad.Add($"seed {seed}: {t.Id}");
        });
        Assert.True(bad.IsEmpty, string.Join("\n", bad.Order()));
    }
}

/// <summary>Old Quarry: three phases, limbs that come off, and a fight that everyone can win.</summary>
public class OldQuarryTests(ITestOutputHelper say)
{
    static readonly ContentDb Db = ContentDb.Load();
    static readonly Vector2 Seat = ReachPlan.Default.Locations.First(l => l.Id.Value == "location.quarrys_cradle").Centre + new Vector2(Structure.CradleX, Structure.CradleZ) / 2;
    static (SimWorld W, Hero H, Enemy B) Arena(HeroClass kind = HeroClass.Warden, bool ride = false, float gap = 6, int level = 14)
    {
        var w = new SimWorld(7, Db); var h = w.AddHero(kind, level, w.OnGround(Seat.X, Seat.Y + gap)); var f = new Fighter(kind, ride ? MountKind.Emberjack : null, level); Lab.SpendPoints(h); Lab.Equip(h, f);
        if (ride) { var m = w.AddMount("mount.emberjack", h, w.OnGround(Seat.X + 2.6f, Seat.Y + gap)); MountSystem.Climb(w.Context, m, h); }
        return (w, h, w.AddEnemy("enemy.old_quarry", level, w.OnGround(Seat.X, Seat.Y), 1));
    }
    static int Hurt(SimWorld w, Hero h) => w.Events.Sum(e => e is DamageDealt d && d.Hit.Target == h.Id ? d.Hit.Damage : 0);
    static void Begin(Enemy b, Hero h, string attack)
    {
        b.Mood = EnemyMood.Fight; b.Target = h; b.Attack = b.LastAttack = b.Kind.Attacks.First(a => a.Name == attack); b.AttackTime = 0; b.Struck = false; b.Sent = 0; b.Yaw = Angles.Of(h.Feet - b.Feet); b.AttackDirection = b.Forward;
    }

    [Theory] [InlineData("headbutt", 5)] [InlineData("hammer", 8)] [InlineData("backhand", 4)] [InlineData("stomp", 8)] [InlineData("shrug", 10)] [InlineData("throw", 11)] [InlineData("roll", 12)] [InlineData("drop", 9)] [InlineData("tremor", 9)]
    public void EachOfHisAttacksReachesSomeoneWhoStandsStill(string attack, float gap)
    {
        var (w, h, b) = Arena(gap: gap); Begin(b, h, attack); int hurt = 0;
        for (int t = 0; t < 420 && hurt == 0; t++) { h.Input = new(w.Context.Tick, 0, default, 0, 0); w.Step(); hurt += Hurt(w, h); if (b.Attack is null) b.AttackWait = 9; }
        Assert.True(hurt > 0, attack + " never lands");
    }

    [Fact] public void RollingIntoAnUncutStoneTopplesHim()
    {
        var (w, h, b) = Arena(); var stone = Seat + (new Vector2(Structure.Uncut[0].X, Structure.Uncut[0].Z) - new Vector2(Structure.CradleX, Structure.CradleZ)) / 2;
        b.Place(w.OnGround(stone.X + 10, stone.Y), 0); h.Place(w.OnGround(stone.X - 5, stone.Y), 0); Begin(b, h, "roll"); float down = 0;
        for (int t = 0; t < 200 && down == 0; t++) { h.Health = h.MaxHealth; w.Step(); foreach (var e in w.Events) if (e is Toppled p) down = p.Seconds; }
        Assert.True(down > 3, "he rolled past the stone or through it");
    }

    /// <summary>Careful players of his level, everyday gear. They must win in three to six minutes, see all three phases, take his limbs off, and never be hit with one that is gone.</summary>
    [Theory] [InlineData(false)] [InlineData(true)] public void EveryClassBeatsHimAndHisLimbsStayOff(bool ride)
    {
        foreach (var kind in Enum.GetValues<HeroClass>())
        {
            var all = new (float Seconds, int Phase, int Parts, string? Ghost)[8];
            Parallel.For(0, all.Length, s =>
            {
                var (w, h, b) = Arena(kind, ride, 14); w.Context.Random = new((uint)s * 7919u + 11); var bot = new FieldBot(w, h, .8f, (uint)s * 31 + 7) { Pack = 1, OnFootOnly = !ride, AimError = .3f }; int t = 0; string? ghost = null; int phase = 1;
                for (; t < 60 * 480 && h.Alive && b.Alive; t++)
                {
                    int gone = b.Broken; h.Input = bot.Next(); w.Step(); phase = Math.Max(phase, b.Phase);
                    foreach (var e in w.Events) if (e is ActionStarted a && a.Actor == b.Id && b.Kind.Attacks.FirstOrDefault(x => x.Name == a.Action.Value) is { Needs: { Length: > 0 } arm } && (gone & 1 << b.Kind.Parts!.ToList().FindIndex(p => p.Name == arm)) != 0) ghost = a.Action.Value;
                }
                all[s] = (b.Alive ? 0 : t / 60f, phase, BitOperations.PopCount((uint)b.Broken), ghost);
            });
            var won = all.Where(x => x.Seconds > 0).ToList(); say.WriteLine($"{kind} {(ride ? "mounted" : "on foot")}: won {won.Count} of 8, " + string.Join(" ", won.Select(x => x.Seconds.ToString("0")).Order()));
            Assert.True(won.Count >= 6, $"{kind} won only {won.Count} of 8"); Assert.InRange(won.Select(x => x.Seconds).Order().ElementAt(won.Count / 2), 170, 370);
            Assert.All(won, x => { Assert.Equal(3, x.Phase); Assert.True(x.Parts >= 2, $"{x.Parts} limbs off"); }); Assert.All(all, x => Assert.Null(x.Ghost));
        }
    }
}

/// <summary>The canyon's creatures: stone people on a shift that never ended, skitters under the sand, and lizards that cannot settle.</summary>
public class CanyonFoesTests
{
    static bool Struck(string kind, string attack, float gap, bool dodge)
    {
        var (w, h, m) = FirstField.Create(packs: false); w.Context.Actors.Remove(m); h.Companion = null; h.Place(w.OnGround(0, 0), 0); var e = w.AddEnemy("enemy." + kind, 6, w.OnGround(0, -gap), 1); e.Yaw = MathF.PI;
        e.Kind = e.Kind with { Attacks = [e.Kind.Attacks.First(a => a.Name == attack)] }; bool hurt = false, began = false; int after = 0;
        for (int i = 0; i < 1200 && after < 90; i++)
        {
            Buttons b = 0; Vector2 move = default; began |= e.Attack is not null;
            if (dodge && e.Attack is { } a)
            {   // Walk out of what is marked, and dodge aside just before the rest.
                bool marked = a.Style is AttackStyle.Line or AttackStyle.Leap or AttackStyle.Burrow; if (marked ? e.Aimed : e.AttackTime > a.Windup - .12f) move = new(1, 0); if (!marked && e.AttackTime > a.Windup - .1f && e.AttackTime < a.Windup) b = Buttons.Dodge;
            }
            if (dodge && w.Context.Projectiles.Count > 0) move = new(1, 0);
            h.Input = new(w.Context.Tick, b, move, 0, 0); w.Step(); hurt |= w.Events.Any(x => x is DamageDealt d && d.Hit.Target == h.Id && d.Hit.Damage > 0);
            if (began && e.Attack is null) { e.AttackWait = 9; after++; }
        }
        Assert.True(began, $"{kind} never tries {attack}"); return hurt;
    }

    [Theory] [InlineData("quarryfolk_hewer", "chop", 2.5f)] [InlineData("quarryfolk_hewer", "swing", 2)] [InlineData("quarryfolk_slinger", "sling", 9)] [InlineData("quarryfolk_slinger", "cuff", 1.6f)] [InlineData("quarryfolk_foreman", "maul", 5)] [InlineData("quarryfolk_foreman", "bash", 5)]
    [InlineData("dust_skitter", "rake", 2)] [InlineData("dust_skitter", "dig", 8)] [InlineData("fraught_lizard", "bite", 2)] [InlineData("fraught_lizard", "tail", 2)] [InlineData("fraught_lizard", "spring", 7)]
    public void EveryAttackLandsOnSomeoneWhoStandsStillAndMissesOneWhoMoves(string kind, string attack, float gap)
    {
        Assert.True(Struck(kind, attack, gap, false), $"{kind} {attack} never lands"); Assert.False(Struck(kind, attack, gap, true), $"{kind} {attack} cannot be avoided");
    }

    [Fact] public void OrdinaryOnesLastAFewSecondsAndForemenHalfAMinute()
    {
        var bad = new List<string>();
        foreach (var c in Enum.GetValues<HeroClass>()) foreach (var (foe, least, most) in new[] { ("quarryfolk_hewer", 2.5f, 9), ("quarryfolk_slinger", 1.8f, 8), ("dust_skitter", 2.5f, 7), ("fraught_lizard", 2.5f, 8.5f), ("quarryfolk_foreman", 18, 33) })
            if (Lab.Many(8, i => Lab.Fight(new(c, null, 12), i, ["enemy." + foe])) is var s && (s.Won < .85f || !(s.Seconds >= least && s.Seconds <= most))) bad.Add($"{c} against {foe}: {s.Seconds:0.0} s, won {s.Won:0%}");
        Assert.True(bad.Count == 0, string.Join('\n', bad));
    }
}

public class RustlandsStoryTests
{
    static readonly ContentDb Db = ContentDb.Load();

    /// <summary>All nine quests, played with buttons and answers from Foreman's Rest to the Cradle and back.</summary>
    [Theory] [InlineData(HeroClass.Warden)] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)]
    public void TheWholeOfTheRustlandsCanBePlayed(HeroClass kind)
    {
        var (w, h) = Story.Create(CharacterSave.Fresh("a", kind) with { Level = 11 }, WorldSave.Fresh("w", FirstField.Seed)); Lab.SpendPoints(h); Lab.Equip(h, new(kind, null, 11));
        foreach (var q in Db.All<QuestDef>()) if (q.Region != Region.Rustlands) { h.Facts.Add(Facts.Started(q.Id), 1); h.Facts.Add(Facts.Done(q.Id), 1); }
        h.Place(w.OnGround(-563, -506), 0); var bot = new StoryBot(w, h) { Region = Region.Rustlands }; int t = 0, falls = 0; const int most = 60 * 7200;
        for (; t < most && Db.All<QuestDef>().Any(q => q.Region == Region.Rustlands && QuestLog.StateOf(q, h.Facts) != QuestState.Done); t++) { h.Input = bot.Next(); w.Step(); foreach (var e in w.Events) if (e is ActorDefeated d && d.Actor == h.Id) falls++; }
        Assert.True(t < most, $"level {h.Level} at {h.Feet} after {falls} falls: " + string.Join(", ", QuestLog.All(Db, h.Facts).Where(v => v.State != QuestState.Done).Select(v => $"{v.Def.Id} {v.State} step {v.Step}")));
    }
}
