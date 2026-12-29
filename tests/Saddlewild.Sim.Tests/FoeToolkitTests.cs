using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Progression;
using Xunit;

/// <summary>A flat field, one hero, and creatures made up on the spot, so that every piece of the toolkit is tried before a region needs it.</summary>
public abstract class FoeYard
{
    protected static readonly AttackDef Bite = new("bite", 0.5f, 0.2f, 0.6f, 1.8f, 90, 0.1f, "p", "s", true, Cooldown: 1.5f);
    protected static EnemyDef Def(params AttackDef[] attacks) => ContentDb.Load().Get<EnemyDef>(new("enemy.snapper")) with { Attacks = attacks, Sight = 30 };
    protected static (SimWorld W, Hero H) Field(HeroClass kind = HeroClass.Warden)
    {
        var (w, h, m) = FirstField.Create(packs: false); w.Context.Actors.Remove(m); h.Companion = null; h.Place(w.OnGround(0, 0), 0); return (w, h);
    }
    protected static Enemy Add(SimWorld w, Hero h, EnemyDef kind, float x, float z, int pack = 1, bool fight = true)
    {
        var e = EnemySystem.Spawn(w.Context, kind, 6, w.OnGround(x, z), pack, 0); e.Yaw = Angles.Of(h.Feet - e.Feet); if (fight) { e.Mood = EnemyMood.Fight; e.Target = h; } return e;
    }
    protected static int Hurt(SimWorld w, Actor a) => w.Events.Sum(x => x is DamageDealt d && d.Hit.Target == a.Id ? d.Hit.Damage : 0);
    protected static void Go(SimWorld w, Hero h, Vector2 move = default, Buttons b = 0) { h.Input = new(w.Context.Tick, b, move, 0, 0); w.Step(); }
    /// <summary>A blow from the hero's place, as a skill would give it.</summary>
    protected static HitResult Hit(SimWorld w, Actor from, Enemy e, float power, float stagger = 0.3f, DamageSource source = DamageSource.Basic) =>
        new CombatResolver().Resolve(w.Context, new(from.Id, e.Id, w.Context.NewHit(), w.Context.Tick, power, source, Angles.FlatUnit(e.Feet - from.Feet, from.Forward), 0, 0, stagger));
}

public class FoeMoveTests : FoeYard
{
    static readonly AttackDef Line = Bite with { Name = "line", Style = AttackStyle.Line, Windup = 1, Range = 12, Width = 2 }, Leap = Bite with { Name = "leap", Style = AttackStyle.Leap, Windup = 0.6f, Active = 0.7f, Range = 12, Radius = 2.2f },
        Dig = Bite with { Name = "dig", Style = AttackStyle.Burrow, Windup = 0.6f, Active = 2.2f, Range = 14, Radius = 2, Speed = 9 }, Shot = Bite with { Name = "shot", Projectile = true, Speed = 24, Range = 20, Windup = 0.8f, Shot = "arrow" };
    static AttackDef Named(string n) => n switch { "line" => Line, "leap" => Leap, "dig" => Dig, _ => Shot };

    [Theory] [InlineData("line")] [InlineData("leap")] [InlineData("dig")] [InlineData("shot")]
    public void AMarkedAttackHitsWhoeverStaysAndMissesWhoeverLeaves(string attack)
    {
        foreach (bool leave in new[] { false, true })
        {
            var (w, h) = Field(); var e = Add(w, h, Def(Named(attack)), 0, -8); int hurt = 0; bool warned = false, began = false;
            for (int t = 0; t < 420 && !(began && e.Attack is null && w.Context.Projectiles.Count == 0); t++)
            {
                began |= e.Attack is not null; warned |= w.Events.Any(x => x is LineMarked or GroundMarked) || attack == "shot" && e.Attack is not null && e.AttackTime > Shot.Windup * 0.75f;
                Go(w, h, leave && warned ? new(1, 0) : default); hurt += Hurt(w, h); if (e.Attack is null && began) e.AttackWait = 9;
            }
            Assert.True(began && warned, attack); Assert.True(leave ? hurt == 0 : hurt > 0, $"{attack}, {(leave ? "left" : "stayed")}: {hurt}");
        }
    }

    [Theory] [InlineData("line")] [InlineData("leap")] [InlineData("dig")]
    public void ScriptedPlayersStepOffTheMark(string attack)
    {   // or balance runs against creatures that use these would mean nothing
        int hits = 0, tries = 0;
        for (uint seed = 1; seed <= 4; seed++)
        {
            var (w, h) = Field(); var e = Add(w, h, Def(Named(attack)), 0, -8); var bot = new FieldBot(w, h, 1, seed);
            for (int t = 0; t < 1200; t++) { h.Health = h.MaxHealth; e.Health = e.MaxHealth; h.Input = bot.Next(); w.Step(); hits += Hurt(w, h) > 0 ? 1 : 0; tries += w.Events.Any(x => x is LineStruck || x is ActionStarted a && a.Actor == e.Id && attack != "line") ? 1 : 0; }
        }
        Assert.True(tries >= 8, $"only {tries}"); Assert.True(hits <= tries * 0.35f, $"{hits} of {tries}");
    }

    [Fact] public void NothingTouchesADiggerUntilItSurfaces()
    {
        var (w, h) = Field(); var e = Add(w, h, Def(Dig), 0, -8); bool under = false;
        for (int t = 0; t < 400; t++) { Go(w, h); if (!e.Buried) { if (under) break; continue; } under = true; Assert.Equal(0, Hit(w, h, e, 50).Damage); }
        Assert.True(under); Assert.True(Hit(w, h, e, 50).Damage > 0); Assert.True(Vector3.Distance(e.Feet, h.Feet) < 2, "it came up somewhere else");
    }

    [Fact] public void LingeringGroundHurtsOnlyWhoStandsOnItAndThenGoes()
    {
        var (w, h) = Field(); Add(w, h, Def(Leap with { Linger = 3, Power = 0.001f, LingerPower = 50 }), 0, -8); int Stand(int ticks) { int hurt = 0; for (int t = 0; t < ticks; t++) { h.Health = h.MaxHealth; Go(w, h); hurt += Hurt(w, h); } return hurt; }
        for (int t = 0; t < 300 && w.Context.Pools.Count == 0; t++) Go(w, h); var pool = Assert.Single(w.Context.Pools); w.Context.Actors.RemoveAll(a => a is Enemy);
        Assert.True(Stand(60) > 0); var was = h.Feet; h.Place(w.OnGround(pool.At.X + 5, pool.At.Z), 0); Assert.Equal(0, Stand(60)); h.Place(was, 0); Stand(70); Assert.Empty(w.Context.Pools); Assert.Equal(0, Stand(40));
    }

    [Fact] public void AFollowUpComesStraightAfterWithItsOwnWarning()
    {
        var (w, h) = Field(); var second = Bite with { Name = "second", Weight = 0, Windup = 0.4f }; Add(w, h, Def(Bite with { Then = "second" }, second), 0, -2); var said = new List<(string Name, uint Tick)>();
        for (int t = 0; t < 200; t++) { h.Health = h.MaxHealth; Go(w, h); foreach (var x in w.Events) if (x is ActionStarted a && a.Actor != h.Id) said.Add((a.Action.Value, a.Tick)); }
        Assert.Equal(["bite", "second"], said.Take(2).Select(s => s.Name)); Assert.InRange(said[1].Tick - said[0].Tick, 40u, 46u);
    }

    [Fact] public void OneThatBurstsWarnsFirst()
    {
        var pop = Bite with { Name = "pop", Weight = 0, Windup = 0.9f, Radius = 2.5f, Range = 0.1f }; var (w, h) = Field(); var e = Add(w, h, Def(Bite with { Windup = 5 }, pop) with { Parting = "pop" }, 0, -1.6f); Hit(w, h, e, 9999); e.Velocity = default; uint marked = 0, burst = 0; int hurt = 0;
        for (int t = 0; t < 150; t++) { Go(w, h); hurt += Hurt(w, h); foreach (var x in w.Events) { if (x is GroundMarked) marked = x.Tick; if (x is Burst) burst = x.Tick; } }
        Assert.InRange(burst - marked, 52u, 56u); Assert.True(hurt > 0); Assert.DoesNotContain(e, w.Context.Actors);
    }

    [Fact] public void ADrummerRousesItsFriendsAndStaysBehindThem()
    {
        var drum = new AttackDef("drum", 0.8f, 0.2f, 0.5f, 14, 360, 0, "p", "s", false, Cooldown: 1, Style: AttackStyle.Rouse, Boost: 0.25f, Mend: 0.1f, Every: 9);
        var (w, h) = Field(); var a = Add(w, h, Def(Bite), 0, -6); var d = Add(w, h, Def(drum, Bite) with { Tactic = Tactic.Support }, 3, -8); a.Health = a.MaxHealth / 2; bool roused = false; float behind = 0; int n = 0;
        for (int t = 0; t < 600; t++) { h.Health = h.MaxHealth; Go(w, h); if (a.Roused > 0 && !roused) { roused = true; Assert.True(a.Health > a.MaxHealth / 2); Assert.True(a.Boost > 0.2f); } if (t > 200) { n++; if (Vector3.Distance(d.Feet, h.Feet) > Vector3.Distance(a.Feet, h.Feet)) behind++; } }
        Assert.True(roused); Assert.True(behind / n > 0.9f, $"behind its friend {behind / n:0%} of the time");
        a.Health = 0; bool bites = false; for (int t = 0; t < 900 && !bites; t++) { h.Health = h.MaxHealth; Go(w, h); bites = d.Attack?.Name == "bite"; } Assert.True(bites, "alone, it never fights");
    }

    [Fact] public void AFlankerStrikesFromBehindAndASkirmisherRunsClear()
    {
        var (w, h) = Field(); var e = Add(w, h, Def(Bite with { Cooldown = 3 }) with { Tactic = Tactic.Flank }, 0, -5); int back = 0, all = 0; Enemy? s = null;
        for (int t = 0; t < 1800; t++) { h.Health = h.MaxHealth; h.Place(h.Feet, 0); Go(w, h); if (w.Events.Any(x => x is ActionStarted a && a.Actor == e.Id)) { all++; if (e.Feet.Z > h.Feet.Z) back++; } }
        Assert.True(all >= 4 && back >= all * 0.7f, $"{back} of {all} from behind");
        (w, h) = Field(); s = Add(w, h, Def(Bite with { Cooldown = 3 }) with { Tactic = Tactic.Skirmish, Standoff = 6 }, 0, -3); float far = 0; bool bit = false;
        for (int t = 0; t < 600; t++) { h.Health = h.MaxHealth; Go(w, h); if (s.Attack is not null) { bit = true; far = 0; } if (bit) far = MathF.Max(far, Vector3.Distance(s.Feet, h.Feet)); if (far > 7) break; } Assert.True(bit && far > 7, $"{far}");
    }

    [Fact] public void ASwimmerNeverComesAshore()
    {
        var w = new SimWorld(7); var land = w.Terrain; Vector2 deep = default, shore = default; bool found = false;
        // Somewhere south, where the sea begins: walk out from land until it is deep.
        for (int x = -200; x < 900 && !found; x += 20) for (int z = 500; z < 1400 && !found; z += 4)
            if (land.GroundAt(x, z) > land.WaterLevel + 0.4f && land.GroundAt(x, z + 6) < land.WaterLevel - 1.5f && Enumerable.Range(6, 14).All(k => land.GroundAt(x, z + k) < land.WaterLevel - 1.5f)) { shore = new(x, z); deep = new(x, z + 12); found = true; }
        Assert.True(found, "no shore to try"); var h = w.AddHero(HeroClass.Warden, 6, w.OnGround(shore.X, shore.Y)); var e = Add(w, h, Def(Bite) with { Swims = true }, deep.X, deep.Y);
        for (int t = 0; t < 1500; t++) { h.Health = h.MaxHealth; Go(w, h); if (t > 60) Assert.True(land.GroundAt(e.Feet.X, e.Feet.Z) < land.WaterLevel - 0.3f, $"aground after {t} ticks"); }
    }
}

public class FoeGuardAndPartTests : FoeYard
{
    [Fact] public void AShieldHoldsInFrontFailsFromBehindAndBreaks()
    {
        var (w, h) = Field(); var kind = Def(Bite) with { Guard = new(150, 1.5f, 5, 0.2f), Rank = EnemyRank.Elite }; var e = Add(w, h, kind, 0, -4); e.AttackWait = 99; Go(w, h); Assert.True(e.Guarding);
        e.Yaw = MathF.PI; var front = Hit(w, h, e, 40, 0.3f); Assert.True(front.Blocked); e.Yaw = 0; var back = Hit(w, h, e, 40, 0); Assert.False(back.Blocked); Assert.True(back.Damage > front.Damage * 3);
        e.Yaw = MathF.PI; int blows = 1; while (e.Guarding && blows < 20) { Hit(w, h, e, 1, 0.3f); blows++; } Assert.Equal(5, blows); Assert.Contains(w.Context.Events, x => x is GuardBroken); Assert.True(e.StaggerLeft > 1);
        for (int t = 0; t < 60 * 4; t++) { e.AttackWait = 99; Go(w, h); Assert.False(e.Guarding); } for (int t = 0; t < 180; t++) { e.AttackWait = 99; Go(w, h); } Assert.True(e.Guarding, "it never raised it again");
        e.Yaw = Angles.Of(h.Feet - e.Feet); Hit(w, h, e, 1, 0.6f, DamageSource.LeapOff); Assert.False(e.Guarding);         // one leap from the saddle does it
    }

    static EnemyDef Boss() => Def(Bite with { Name = "left", Needs = "left" }, Bite with { Name = "right", Needs = "right" }, Bite with { Name = "kick" }, Bite with { Name = "roll", Weight = 0, Every = 1 }) with
    { Rank = EnemyRank.Boss, Leash = 30, Phases = [0.67f, 0.34f], Stages = [new(), new("roll", 1, 1, 1, "left"), new(null, 1.5f, 0.5f, 1.2f)], Parts = [new("left", 90, 0.1f), new("right", -90, 0.1f, 0.8f)] };

    [Fact] public void ALimbComesOffWhereItIsStruckAndTakesItsAttacksAlong()
    {
        var (w, h) = Field(); var e = Add(w, h, Boss(), 0, -3); e.Place(e.Feet, 0); h.Place(e.Feet + new Vector3(3, 0, 0), 0);        // it faces north, the hero stands east of it: its right
        while (e.Broken == 0) Hit(w, h, e, e.MaxHealth / 40f, 0); Assert.Equal(2, e.Broken); Assert.True(e.StaggerLeft > 2); Assert.True(e.Health > e.MaxHealth * 0.8f); var used = new HashSet<string>();
        for (int t = 0; t < 3000; t++) { h.Health = h.MaxHealth; Go(w, h); if (e.Attack is { } a) used.Add(a.Name); } Assert.DoesNotContain("right", used); Assert.Contains("left", used); Assert.DoesNotContain("roll", used);
    }

    [Fact] public void APhaseOpensWithItsAttackShedsItsLimbAndHealsWhenLeft()
    {
        var (w, h) = Field(); var e = Add(w, h, Boss(), 0, -3); e.Health = e.MaxHealth / 2; string? first = null; bool shed = false;
        for (int t = 0; t < 400 && first is null; t++) { h.Health = h.MaxHealth; Go(w, h); shed |= w.Events.Any(x => x is PartBroken { Part: 0 }); if (t > 5) first = e.Attack?.Name; }
        Assert.True(shed); Assert.Equal("roll", first); Assert.Equal(2, e.Phase);
        for (int t = 0; t < 1500; t++) { h.Place(w.OnGround(0, 60), 0); Go(w, h); } Assert.Equal((byte)0, e.Broken); Assert.Equal(1, e.Phase); Assert.Equal(e.MaxHealth, e.Health);
    }

    [Fact] public void EveryNameInTheDataPointsAtSomething()
    {
        foreach (var e in ContentDb.Load().All<EnemyDef>())
        {
            void Is(string? attack) { if (attack is not null) Assert.True(e.Named(attack) is not null, $"{e.Id} has no attack {attack}"); }
            void Has(string? part) { if (part is not null) Assert.True(e.Parts?.Any(p => p.Name == part) == true, $"{e.Id} has no part {part}"); }
            Is(e.Parting); foreach (var s in e.Stages ?? []) { Is(s.Opens); Has(s.Sheds); }
            Assert.True((e.Stages?.Count ?? 0) <= (e.Phases?.Count ?? 0) + 1, $"{e.Id} has more stages than phases"); Assert.True((e.Parts?.Count ?? 0) <= 8);
            foreach (var a in e.Attacks)
            {
                Is(a.Then); Has(a.Needs); string who = $"{e.Id} {a.Name}"; Assert.True(a.Style is not (AttackStyle.Leap or AttackStyle.Burrow or AttackStyle.Volley) || a.Radius > 0, $"{who} needs a radius");
                Assert.True(a.Style != AttackStyle.Burrow || a.Speed > 0 && a.Active >= 1.2f, $"{who} needs a speed, and time to be seen coming up"); Assert.True(a.Style != AttackStyle.Rouse || a.Boost > 0 || a.Mend > 0, $"{who} rouses nobody"); Assert.True(a.Style != AttackStyle.Call || a.Calls?.Count > 0, $"{who} calls nobody");
            }
        }
    }
}

public class CalmingTests : FoeYard
{
    static EnemyDef Hare => ContentDb.Load().Get<EnemyDef>(new("enemy.fraught_hare"));
    static (SimWorld, Hero, Enemy) Tired(float share = 0.4f) { var (w, h) = Field(); var e = Add(w, h, Hare, 0, -3); e.Health = (int)(e.MaxHealth * share); return (w, h, e); }

    [Fact] public void ATiredBeastIsCalmedByStandingStillAndCountsAsBeaten()
    {
        var (w, h, e) = Tired(); long xp = h.Xp; Go(w, h, default, Buttons.Interact); Assert.Equal(h, e.Soother); int t = 0; bool said = false; while (e.Soother is not null && t++ < 400) { Go(w, h); said |= w.Events.Any(x => x is BeastCalmed); }
        Assert.True(said); Assert.InRange(t, 90, 180); Assert.Equal(EnemyMood.Calm, e.Mood); Assert.False(e.Alive); Assert.Equal(e.MaxHealth, e.Health); Assert.Equal((int)(Formulas.EnemyXp(h.RewardLevel(e.Level)) * CalmSystem.Worth), h.Xp - xp);
        Assert.Equal(1, h.Facts.Get("killed.enemy.fraught_hare")); Assert.Equal(1, h.Facts.Get("calmed.enemy.fraught_hare")); Assert.Equal(0, Hit(w, h, e, 50).Damage);
        for (int i = 0; i < 600; i++) { Go(w, h); Assert.Equal(0, Hurt(w, h)); } h.Place(w.OnGround(0, 60), 0); for (int i = 0; i < 1200; i++) Go(w, h); Assert.DoesNotContain(e, w.Context.Actors);
    }

    [Fact] public void AFreshBeastDoesNotListenButADazedOneDoes()
    {
        var (w, h, e) = Tired(1); Go(w, h, default, Buttons.Interact); Assert.Null(e.Soother); Go(w, h);
        e.StaggerLeft = 2; Go(w, h, default, Buttons.Interact); Assert.Equal(h, e.Soother);
        (w, h, e) = Tired(); e.Kind = e.Kind with { Calmable = false }; Go(w, h, default, Buttons.Interact); Assert.Null(e.Soother);
    }

    [Fact] public void MovingOrBeingHurtBreaksItButNotAllIsLost()
    {
        var (w, h, e) = Tired(); Go(w, h, default, Buttons.Interact); for (int t = 0; t < 60; t++) Go(w, h); float was = e.Calm; Assert.InRange(was, 0.2f, 0.8f); string? why = null; Go(w, h, new(1, 0)); foreach (var x in w.Events) if (x is CalmingBroke b) why = b.Why; Assert.Equal("you moved", why); Assert.True(e.Calm > was * 0.9f);
        (w, h, e) = Tired(); var mate = Add(w, h, Def(Bite), 0, 3); why = null; Go(w, h, default, Buttons.Interact); for (int t = 0; t < 300 && why is null; t++) { Go(w, h); foreach (var x in w.Events) if (x is CalmingBroke b) why = b.Why; if (e.Mood == EnemyMood.Calm) break; e.Calm = MathF.Min(e.Calm, 0.5f); } Assert.Equal("you were hurt", why); Assert.True(mate.Alive);
    }

    [Fact] public void CalmSpreadsThroughAPackAndClearsIt()
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 9, w.OnGround(0, 4)); w.AddPacksFromData(p => p.Id.Value == "pack.hare_warren.1"); var den = w.Context.Content.Get<PackDef>(new("pack.hare_warren.1")); int pack = w.PackNumber(den.Id.Value); string? cleared = null;
        for (int t = 0; t < 61; t++) { h.Place(w.OnGround(den.Centre.X, den.Centre.Y + 30), 0); w.Step(); }
        for (int t = 0; t < 60 * 120 && cleared is null; t++)
        {   // held safe: this is about the count, not the fight
            h.Health = h.MaxHealth; h.SafeLeft = 1; var hares = w.Context.Actors.OfType<Enemy>().Where(e => e.Alive && e.Pack == pack).ToList(); if (hares.Count == 0) { w.Step(); foreach (var x in w.Events) if (x is PackCleared c) cleared = c.Pack.Value; continue; }
            foreach (var o in hares) o.Health = Math.Min(o.Health, o.MaxHealth / 3); var e = hares.MinBy(o => Vector3.Distance(o.Feet, h.Feet))!; bool humming = hares.Any(o => o.Soother == h); if (!humming && Vector3.Distance(e.Feet, h.Feet) > 3) h.Place(w.OnGround(e.Feet.X, e.Feet.Z + 2), 0);
            Go(w, h, default, !humming && t % 4 == 0 ? Buttons.Interact : 0); foreach (var x in w.Events) if (x is PackCleared c) cleared = c.Pack.Value;
        }
        Assert.Equal(den.Id.Value, cleared); Assert.Equal(1, h.Facts.Get("cleared." + den.Id.Value));
    }

    [Fact] public void ATiredBeastWaitsWithinEarshot()
    {
        var (w, h) = Field(); var def = ContentDb.Load().Get<EnemyDef>(new("enemy.fraught_hare")); var e = Add(w, h, def, 0, -6); int near = 0;
        for (int t = 0; t < 360; t++) { h.Health = h.MaxHealth; e.Health = e.MaxHealth / 3; e.AttackWait = 3; Go(w, h); if (t >= 120 && CalmSystem.Near(w.Context, h) == e) near++; }
        Assert.True(near > 200, $"{near} of 240");
    }

    [Fact] public void APackMeetsItsHeroWithinItsLevels()
    {
        var pack = new PackDef(new("pack.test"), new("location.clover_rest"), default, 12, ["enemy.snapper"], UpTo: 17);
        Assert.Equal([12, 14, 17], new[] { 3, 14, 25 }.Select(pack.LevelFor)); Assert.Equal(12, (pack with { UpTo = 0 }).LevelFor(20));
    }
}
