using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.After; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.World;
using Xunit;

public class AfterTests
{
    static readonly IContentDb Db = ContentDb.Load();
    static List<ISimEvent> Run(SimWorld w, int ticks, Hero? press = null, Action? each = null)
    {
        var all = new List<ISimEvent>(); for (int t = 0; t < ticks; t++) { if (press is not null) press.Input = new(w.Context.Tick, t is 1 or 2 ? Buttons.Interact : 0, default, press.Yaw, 0); each?.Invoke(); w.Step(); all.AddRange(w.Events); }
        return all;
    }
    static void Fell(SimWorld w, Hero by) { foreach (var a in w.Context.Actors.ToArray()) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, by.Feet) < 60) { e.Health = 0; w.Context.Events.Add(new ActorDefeated(w.Context.Tick, e.Id, by.Id)); } }

    // ---- races ----

    public static TheoryData<string, uint> Heats() { var d = new TheoryData<string, uint>(); foreach (var r in Db.All<RaceDef>()) foreach (uint s in new uint[] { 7, 9973, 59838 }) d.Add(r.Id.Value, s); return d; }
    [Theory] [MemberData(nameof(Heats))]
    public void EveryRaceCanBeWonInAnyWorld(string id, uint seed)
    {
        var race = Db.Get<RaceDef>(new(id)); var w = new SimWorld(seed); var c = Db.Get<LocationDef>(race.Start).Centre; var h = w.AddHero(HeroClass.Warden, 20, w.OnGround(c.X + 2, c.Y + 2)); w.AddMount("mount." + race.Mount.ToString().ToLowerInvariant(), h, w.OnGround(c.X + 4, c.Y + 2));
        var bot = new RaceBot(w, h, race); RaceFinished? won = null; for (int t = 0; t < 60 * 240 && won is null; t++) { h.Input = bot.Next(); w.Step(); foreach (var e in w.Events) { bot.Hear(e); if (e is RaceLeft l) Assert.Fail($"{l.Why}: {bot.Doing}"); won ??= e as RaceFinished; } }
        Assert.True(won is not null, bot.Doing); Assert.True(won!.Medal >= Medal.Silver, $"{won.Hundredths / 100f} s"); Assert.Equal((int)won.Medal, h.Facts.Get(race.MedalFact)); Assert.Equal(won.Hundredths, AfterStory.BestOf(h.Facts, race.BestFact)); Assert.True(h.Xp > 0);
        var course = RaceCourse.Of(w.Terrain, Db, race); Assert.True(course.SecondsFor(Medal.Gold) is > 45 and < 150); Assert.All(course.Gates, g => Assert.False(w.Terrain.Overlaps(g + new Vector3(0, 0.55f, 0), 0.8f, 2.4f)));
        // A rival leaves the start, never jumps and is home exactly on time.
        var (last, _) = course.Rival(Medal.Gold, 0); Assert.Equal(course.Line[0], last); for (float t = 0.1f; t < course.SecondsFor(Medal.Gold); t += 0.1f) { var (at, _) = course.Rival(Medal.Gold, t); Assert.True(Vector2.Distance(new(at.X, at.Z), new(last.X, last.Z)) < 3); last = at; }
        Assert.True(Vector3.Distance(course.Rival(Medal.Gold, course.SecondsFor(Medal.Gold)).At, course.Line[^1]) < 0.1f);
    }

    static (SimWorld, Hero, Mount) AtHaywain()
    { var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 5, w.OnGround(-398, -18)); var m = w.AddMount("mount.emberjack", h, w.OnGround(-396, -18)); m.Rider = h; h.Riding = m; m.State = Saddlewild.Sim.Mounts.MountState.Ridden; return (w, h, m); }
    [Fact] public void ARaceTakesFriendsAlongAndEndsForWhoeverGetsOff()
    {
        var (w, h, _) = AtHaywain(); var f = w.AddHero(HeroClass.Fletcher, 5, w.OnGround(-404, -22)); var m = w.AddMount("mount.emberjack", f, w.OnGround(-404, -22)); m.Rider = f; f.Riding = m; m.State = Saddlewild.Sim.Mounts.MountState.Ridden; var foot = w.AddHero(HeroClass.Warden, 5, w.OnGround(-399, -21));
        var all = Run(w, 5, h); Assert.Equal([h.Id, f.Id], all.OfType<RaceCalled>().Select(c => c.Hero).OrderBy(i => i.Value)); Assert.DoesNotContain(all.OfType<RaceCalled>(), c => c.Hero == foot.Id);
        m.Rider = null; f.Riding = null; m.State = Saddlewild.Sim.Mounts.MountState.Following; all = Run(w, 60 * 11); Assert.Contains(all, e => e is RaceLeft l && l.Hero == f.Id); Assert.DoesNotContain(all, e => e is RaceLeft l && l.Hero == h.Id); Assert.NotNull(w.After.Races.RunBy(h));
    }
    [Fact] public void MedalsNeverGetWorseAndPayTheirDifferenceOnce()
    {
        long Win(SimWorld w, Hero h, float seconds)
        {
            var race = Db.Get<RaceDef>(new("race.haywain_downs")); var course = RaceCourse.Of(w.Terrain, Db, race); var m = h.Riding!; m.Place(course.Line[0], 0); h.Place(course.Line[0], 0); Run(w, 5, h); long xp = h.Xp; h.Input = default; uint go = w.Context.Tick + 180; while (w.Context.Tick < go + (uint)(seconds * 60) - 40) { m.Place(course.Line[0], 0); w.Step(); }
            var said = new List<ISimEvent>(); foreach (var g in course.Gates.Skip(1)) { m.Place(g, 0); w.Step(); said.AddRange(w.Events); } Assert.Single(said.OfType<RaceFinished>()); return h.Xp - xp;
        }
        var (w, h, _) = AtHaywain(); h.Level = 20; Run(w, 30); long one = Formulas(20), bronze = Win(w, h, 90), again = Win(w, h, 90), gold = Win(w, h, 40), slow = Win(w, h, 90);
        Assert.Equal((one * 6, one * 2, one * 13, one * 2), (bronze, again, gold, slow)); Assert.Equal((int)Medal.Gold, h.Facts.Get("race.haywain_downs.medal")); Assert.InRange(AfterStory.BestOf(h.Facts, "race.haywain_downs.best")!.Value, 3900, 4100);
        static int Formulas(int l) => Saddlewild.Sim.Progression.Formulas.EnemyXp(l);
    }

    // ---- dungeons rung awake again ----

    static (SimWorld, Hero, ReplayDef) AtTheBell(int level = 22)
    { var w = new SimWorld(7); w.AddPacksFromData(); var r = Db.Get<ReplayDef>(new("replay.snapper_hollow")); var h = w.AddHero(HeroClass.Warden, level, w.OnGround(r.Bell.X, r.Bell.Y)); return (w, h, r); }
    [Fact] public void EveryReplayNamesRealPacksNearItsBell()
    {
        foreach (var r in Db.All<ReplayDef>())
        {
            Assert.Contains(r.Last, r.Packs); Assert.NotEmpty(Db.Text(Db.Get<LocationDef>(r.Location).NameKey)); foreach (string p in r.Packs) Assert.True(Vector2.Distance(Db.Get<PackDef>(new("pack." + p)).Centre, r.Bell) < 220, p);
            Assert.All(Db.All<SpotDef>().Where(s => s.Location == r.Location), s => Assert.True(Vector2.Distance(s.Centre, r.Bell) > 3, $"{r.Id} stands on {s.Id}")); Assert.All(Db.All<Saddlewild.Sim.Quests.NpcDef>(), n => Assert.True(Vector2.Distance(n.At(Db), r.Bell) > 5, $"{r.Id} stands on {n.Id}"));
            foreach (uint seed in new uint[] { 7, 99, 4242 }) { var w = new SimWorld(seed); var at = w.OnGround(r.Bell.X, r.Bell.Y); Assert.False(w.Terrain.Overlaps(at, 0.7f, 2.6f), $"{r.Id} is inside something"); Assert.True(at.Y > w.Terrain.WaterLevel); }
        }
    }
    [Fact] public void ABeatenDungeonCanBeRungAwakeHarderAndHarder()
    {
        var (w, h, r) = AtTheBell(); Assert.DoesNotContain(Run(w, 5, h), e => e is ReplayOffered); h.Facts.Add(r.NeedsFact, 1);
        Assert.Contains(Run(w, 5, h), e => e is ReplayOffered o && o.Replay == r.Id); void Ask(int toll) => w.Context.Commands.Add((h, new BeginReplay(r.Id, toll)));
        Ask(2); Assert.Contains(Run(w, 1), e => e is Refused);
        for (int toll = 1; toll <= 2; toll++)
        {
            h.Place(w.OnGround(r.Bell.X, r.Bell.Y), 0); Ask(toll); var all = Run(w, 1); Assert.Equal(21 + toll, all.OfType<ReplayTold>().Single().Level); long xp = h.Xp, level = h.Level;
            foreach (string p in r.Packs)
            {
                var den = Db.Get<PackDef>(new("pack." + p)); h.Place(w.OnGround(den.Centre.X, den.Centre.Y), 0); h.Health = h.MaxHealth; all = Run(w, 62, null, () => h.Health = h.MaxHealth); int number = w.PackNumber("pack." + p); var foes = w.Context.Actors.OfType<Enemy>().Where(e => e.Pack == number).ToList(); Assert.Equal(den.Members.Count, foes.Count(e => e.Alive)); Assert.All(foes, e => Assert.Equal(21 + toll, e.Level));
                foreach (var e in foes) e.Health = 0; w.Context.Tick++; w.Context.Events.Clear(); foreach (var e in foes) w.Context.Events.Add(new ActorDefeated(w.Context.Tick, e.Id, h.Id)); Settle(w);
            }
            Assert.Equal(toll, h.Facts.Get(r.TollFact)); Assert.NotNull(AfterStory.BestOf(h.Facts, r.BestFact)); Assert.Equal(toll + 1, ReplaySystem.Deepest(r, h.Facts)); Assert.True(h.Level > level || h.Xp > xp);
        }
        // Over: the packs go back to their own level and their own time.
        h.Place(w.OnGround(400, 400), 0); Run(w, 60 * 700); h.Place(w.OnGround(20, -334), 0); Run(w, 130, null, () => h.Health = h.MaxHealth); Assert.Contains(w.Context.Actors, a => a is Enemy { Level: 5 } e && e.Pack == w.PackNumber("pack.snapper_hollow.nursery"));
    }
    /// <summary>Lets the systems see events put in by hand: one step of all but the first part of a tick.</summary>
    static void Settle(SimWorld w) => w.Settle();
    [Fact] public void ALeftDungeonGoesBackToSleep()
    {
        var (w, h, r) = AtTheBell(); h.Facts.Add(r.NeedsFact, 1); w.Context.Commands.Add((h, new BeginReplay(r.Id, 1))); Run(w, 200); Assert.Contains(w.Context.Actors, a => a is Enemy { Level: 22 }); h.Place(w.OnGround(-400, 200), 0);
        Assert.Contains(Run(w, 60 * 62), e => e is ReplayEnded { Won: false }); Assert.Equal(0, h.Facts.Get(r.TollFact)); Assert.DoesNotContain(w.Context.Actors, a => a is Enemy { Level: 22 });
    }

    // ---- the Far Reach ----

    static (SimWorld, Hero, FarSite) Beside(FarSiteKind kind, int level = 24, uint seed = 7)
    {
        var w = new SimWorld(seed); var land = ((ReachGenerator)w.Terrain.Generator).Layout(seed).Far!; for (int i = 0; i < 12; i++) for (int j = -4; j < 5; j++) if (land.SiteOf(i, j) is var s && s.Kind == kind && (kind != FarSiteKind.Bell || (i, j) == (0, 0))) { var h = w.AddHero(HeroClass.Warden, level, w.OnGround(s.Centre.X + 1, s.Centre.Y + 1)); return (w, h, s); }
        throw new InvalidOperationException($"no {kind}");
    }
    [Fact] public void ABellSendsThreeWavesAndThenAnswers()
    {
        var (w, h, s) = Beside(FarSiteKind.Bell); var view = new AfterView(); int waves = 0; FarPrize? prize = null; bool rung = false; long xp = h.Xp;
        for (int t = 0; t < 60 * 60 && prize is null; t++)
        {
            h.Health = h.MaxHealth; h.Input = new(w.Context.Tick, t is 70 or 71 ? Buttons.Interact : 0, default, 0, 0); w.Step(); foreach (var e in w.Events) { view.Hear(e, h.Id); if (e is FarSiteTold { Phase: FarPhase.Busy } told) { rung = true; waves = Math.Max(waves, told.Wave); } prize ??= e as FarPrize; }
            if (rung && t % 90 == 0) { var foes = w.Context.Actors.OfType<Enemy>().Where(e => e.Alive && e.Pack >= FarReach.FirstPack && Vector3.Distance(e.Feet, h.Feet) < 40).ToList(); Assert.All(foes, e => Assert.Equal(24, e.Level)); w.Context.Tick++; w.Context.Events.Clear(); foreach (var e in foes) { e.Health = 0; w.Context.Events.Add(new ActorDefeated(w.Context.Tick, e.Id, h.Id)); } w.Settle(); foreach (var e in w.Events) { view.Hear(e, h.Id); prize ??= e as FarPrize; } }
        }
        Assert.Equal(FarReach.Waves, waves); Assert.NotNull(prize); Assert.Equal(1, h.Facts.Get("far.bells")); Assert.Equal(FarPhase.Done, view.At(0, 0)!.Phase); Assert.True(Vector3.Distance(h.Campfire, h.Feet) < 16);
        // The answer comes from a bell that is really there, and it is still silent.
        var next = prize!.Next; var (x, z) = FarLand.CellAt(next.X, next.Z); var (site, phase, _) = w.After.Far.Look(x, z); Assert.Equal((FarSiteKind.Bell, FarPhase.Quiet), (site.Kind, phase)); Assert.True(Vector2.Distance(site.Centre, new(next.X, next.Z)) < 1); Assert.Equal(next, view.Answer);
        Assert.Contains(w.Context.Actors.OfType<Hero>().Single().Items!.Bag, i => i.Level is > 20 and <= 30);
    }
    [Fact] public void ABellFallsSilentWhenEveryoneLeaves()
    {
        var (w, h, _) = Beside(FarSiteKind.Bell); Run(w, 5, h); Assert.Contains(w.Context.Actors, a => a is Enemy); h.Place(w.OnGround(1672, 66), 0); Run(w, 60 * 16); Assert.Equal(FarPhase.Quiet, w.After.Far.Look(0, 0).Phase); Assert.DoesNotContain(w.Context.Actors, a => a is Enemy e && Vector2.Distance(new(e.Feet.X, e.Feet.Z), w.After.Far.Look(0, 0).Site.Centre) < 40);
    }
    [Fact] public void AHoardOpensOncePerHeroAndOnlyAfterItsKeepersFall()
    {
        var (w, h, s) = Beside(FarSiteKind.Hoard); var f = w.AddHero(HeroClass.Fletcher, 22, w.OnGround(s.Centre.X - 1, s.Centre.Y)); void Safe() { h.Health = h.MaxHealth; f.Health = f.MaxHealth; h.Place(w.OnGround(s.Centre.X + 1, s.Centre.Y + 1), 0); f.Place(w.OnGround(s.Centre.X - 1, s.Centre.Y), 0); }
        Run(w, 70, null, Safe); Assert.Contains(Run(w, 5, h, Safe), e => e is Refused); for (int k = 0; k < 3; k++) { foreach (var e in w.Context.Actors.OfType<Enemy>()) if (Vector3.Distance(e.Feet, h.Feet) < 55) e.Health = 0; Run(w, 60, null, Safe); }
        Assert.Contains(Run(w, 5, h, Safe), e => e is FarPrize p && p.Hero == h.Id); Assert.DoesNotContain(Run(w, 5, h, Safe), e => e is FarPrize); Assert.Contains(Run(w, 5, f, Safe), e => e is FarPrize p && p.Hero == f.Id); Assert.Equal((1, 1), (h.Facts.Get("far.hoards"), f.Facts.Get("far.hoards")));
    }
    [Fact] public void CreaturesGrowWithTheLeagueAndRewardsStayWithinReach()
    {
        var w = new SimWorld(7); var land = ((ReachGenerator)w.Terrain.Generator).Layout(7).Far!; var h = w.AddHero(HeroClass.Warden, 20, new(0, 0, 0)); int checkedPacks = 0;
        foreach (int i in new[] { 1, 6, 14 })
        {
            var (site, _, packs) = w.After.Far.Look(i, 0); if (packs.Count == 0) continue; h.Place(packs[0], 0); Run(w, 62, null, () => h.Health = h.MaxHealth); var near = w.Context.Actors.OfType<Enemy>().Where(e => Vector3.Distance(e.Home, packs[0]) < 9).ToList(); Assert.NotEmpty(near); checkedPacks++;
            Assert.All(near, e => Assert.Equal(Math.Max(20, FarReach.BaseLevel + land.League(packs[0].X, packs[0].Z)), e.Level));
        }
        Assert.Equal(3, checkedPacks); Assert.Equal(25, h.RewardLevel(34)); Assert.Equal((1, 2, 4, 4), (N(1), N(4), N(10), N(40))); static int N(int league) => AfterStory.Table(league).Value[^1] - '0';
    }
    [Fact] public void SleepingOutThereIsRemembered()
    {
        var world = Saddlewild.Sim.Save.WorldSave.Fresh("w", 7); var (w, h) = Story.Create(Saddlewild.Sim.Save.CharacterSave.Fresh("a", HeroClass.Warden) with { Level = 22 }, world); var at = w.OnGround(1866, 38); h.Place(at, 0); h.Campfire = at; h.LastSafe = at;
        var (_, back) = Story.Create(Saddlewild.Sim.Save.CharacterSave.Fresh("a", HeroClass.Warden) with { Level = 22, Place = Saddlewild.Sim.Save.HeroSave.PlaceOf(h, world.Id) }, world); Assert.True(Vector3.Distance(at, back.Feet) < 1.5f, $"woke at {back.Feet}");
    }
    [Fact] public void EveryEchoIsABossThatStandsOnItsOwnFeet() => Assert.All(Db.All<EchoDef>(), e => { var foe = Db.Get<EnemyDef>(e.Enemy); Assert.Equal(EnemyRank.Boss, foe.Rank); Assert.False(foe.Swims); });
    /// <summary>One level out there takes about an hour, so that twenty to thirty is ten to fourteen.</summary>
    [Fact] public void ALevelInTheFarReachTakesAboutAnHour()
    {
        var t = Saddlewild.Sim.Balance.Beyond.Play(HeroClass.Warden, 1, new(), 20, 23, 8); Assert.Equal(23, t.Level); Assert.InRange(t.Hours / 3, 0.6f, 1.4f); Assert.True(t.Bells >= 5 && t.Hoards >= 3, $"{t}"); Assert.InRange(t.Falls, 0, t.Fights / 10);
    }
}
