using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core;
using Xunit;

public class ClassTests
{
    static readonly Vector2 North = new(0, -1);
    static (SimWorld W, Hero H) Field(HeroClass c, bool ride = false)
    {
        var (w, h, m) = FirstField.Create(packs: false, kind: c); if (ride) MountSystem.Climb(w.Context, m, h); else { w.Context.Actors.Remove(m); h.Companion = null; } Run(w, h, 0.2f); return (w, h);
    }
    /// <summary>A snapper that stands still, bites nobody and does not fall.</summary>
    static Enemy Dummy(SimWorld w, Hero h, float ahead, float side = 0)
    { var e = w.AddEnemy("enemy.snapper", 9, w.OnGround(h.Feet.X + side, h.Feet.Z - ahead), 1); e.Kind = e.Kind with { MoveSpeed = 0, Attacks = [e.Kind.Attacks[0] with { Range = -9, Lunge = 0 }] }; e.MaxHealth = e.Health = 100000; e.Place(e.Feet, MathF.PI); return e; }
    static List<ISimEvent> Run(SimWorld w, Hero h, float seconds, Vector2 move = default, Buttons held = 0)
    { var seen = new List<ISimEvent>(); for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); seen.AddRange(w.Events); } return seen; }
    static List<ISimEvent> Press(SimWorld w, Hero h, Buttons b, float then = 1, Vector2 move = default) { var a = Run(w, h, 0.05f, move, b); a.AddRange(Run(w, h, then, move)); return a; }
    static int Hurt(IEnumerable<ISimEvent> all, Enemy e) => all.OfType<DamageDealt>().Where(d => d.Hit.Target == e.Id).Sum(d => d.Hit.Damage);

    [Fact] public void EveryClassHasFourSkillsOpeningAtOneThreeSixAndNine()
    { var w = new SimWorld(1); foreach (var c in Enum.GetValues<HeroClass>()) Assert.Equal([1, 3, 6, 9], w.SkillsOf(c).Select(s => s.UnlockLevel)); }

    static void Practise(Hero h) { while (h.Skills!.Raise(new("riding.saddle_strike"), h.Level) is null) { } }

    [Theory]
    [InlineData(HeroClass.Warden, 2.2f)] [InlineData(HeroClass.Slipknife, 2f)] [InlineData(HeroClass.Fletcher, 18)] [InlineData(HeroClass.Stormhand, 15)]
    public void PlainAttacksLandOnFootAndInTheSaddle(HeroClass c, float far)
    {
        foreach (bool ride in new[] { false, true }) { var (w, h) = Field(c, ride); var e = Dummy(w, h, far); Assert.True(Hurt(Press(w, h, Buttons.Attack, 1.2f), e) > 0, $"{c} riding {ride}"); }
    }

    [Theory] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)] [InlineData(HeroClass.Warden)]
    public void TheDefenceSkillWorksInTheSaddleAndTheRestNeedPoints(HeroClass c)
    {
        var (w, h) = Field(c, true); h.Skills!.Respec(); Assert.Contains(Press(w, h, Buttons.Skill1), x => x is ActionStarted a && a.Actor == h.Id); Assert.Contains(Press(w, h, Buttons.Skill3), x => x is Refused);
        Practise(h); Assert.Contains(Press(w, h, Buttons.Skill3), x => x is ActionStarted a && a.Actor == h.Id); Assert.Contains(Press(w, h, Buttons.Skill4), x => x is ActionStarted a && a.Actor == h.Id); Assert.NotNull(h.Riding);
    }

    [Fact] public void ArrowsStopAtWallsOfGround()
    { var (w, h) = Field(HeroClass.Fletcher); h.AimYaw = 0; Press(w, h, Buttons.Attack, 0.25f); Assert.Single(w.Context.Projectiles); Run(w, h, 3); Assert.Empty(w.Context.Projectiles); }
    [Fact] public void BackspringCarriesTheHeroAwayUnhurt()
    { var (w, h) = Field(HeroClass.Fletcher); Dummy(w, h, 3); var from = h.Feet; Run(w, h, 0.05f, default, Buttons.Skill1); Run(w, h, 0.05f); Assert.True(h.SafeLeft > 0); Run(w, h, 0.8f); Assert.InRange(h.Feet.Z - from.Z, 3.5f, 8); }
    [Fact] public void PinnedCreaturesStayPut()
    {
        var (w, h) = Field(HeroClass.Fletcher); var e = w.AddEnemy("enemy.snapper", 9, w.OnGround(h.Feet.X, h.Feet.Z - 11), 1); e.MaxHealth = e.Health = 100000; Press(w, h, Buttons.Skill2, 0.9f); Assert.True(e.PinnedUntil > w.Context.Tick);
        var at = e.Feet; Run(w, h, 1.5f); Assert.True(Angles.Flat(e.Feet - at).Length() < 0.1f); Run(w, h, 2.5f); Assert.True(Angles.Flat(e.Feet - at).Length() > 1);
    }
    [Fact] public void SplitVolleyFindsEveryoneInFront()
    { var (w, h) = Field(HeroClass.Fletcher); var all = Enumerable.Range(-2, 5).Select(i => Dummy(w, h, 11, i * 2.5f)).ToArray(); var seen = Press(w, h, Buttons.Skill3); Assert.All(all, e => Assert.True(Hurt(seen, e) > 0)); }
    [Fact] public void HawkeyeSharpensArrows()
    {
        var (w, h) = Field(HeroClass.Fletcher); var near = Dummy(w, h, 8); var far = Dummy(w, h, 12); int plain = Hurt(Press(w, h, Buttons.Attack), near); Run(w, h, 1); Press(w, h, Buttons.Skill4, 0.7f); var seen = Press(w, h, Buttons.Attack);
        Assert.True(Hurt(seen, near) > plain); Assert.True(Hurt(seen, far) > 0, "it did not pass through");
    }

    [Theory] [InlineData(false, 7.5f)] [InlineData(true, 11)]
    public void ThunderstepCrossesGroundAtOnceButNeverIntoIt(bool ride, float far)
    {
        for (uint seed = 0; seed < 12; seed++)
        {
            var (w, h) = Field(HeroClass.Stormhand, ride); float a = seed * 0.52f; var way = new Vector2(MathF.Cos(a), MathF.Sin(a)); var hop = Press(w, h, Buttons.Skill1, 0.1f, way).OfType<Blinked>().Single();
            Assert.InRange(Angles.Flat(hop.B - hop.A).Length(), 0, far + 0.6f); Actor body = (Actor?)h.Riding ?? h; Assert.False(w.Terrain.Overlaps(body.Feet, body.HalfWidth, body.Height));
        }
    }
    [Fact] public void LightningJumpsAlongButNotToTheFarOne()
    {
        var (w, h) = Field(HeroClass.Stormhand); var a = Dummy(w, h, 8); var b = Dummy(w, h, 13); var c = Dummy(w, h, 18); var d = Dummy(w, h, 32); var seen = Press(w, h, Buttons.Skill2);
        Assert.True(Hurt(seen, a) > Hurt(seen, b) && Hurt(seen, b) > Hurt(seen, c) && Hurt(seen, c) > 0); Assert.Equal(0, Hurt(seen, d)); Assert.Equal(3, seen.Count(x => x is Arced));
    }
    [Fact] public void RainMendsAndMakesLightningWorse()
    {
        var (w, h) = Field(HeroClass.Stormhand); var e = Dummy(w, h, 5); int dry = Hurt(Press(w, h, Buttons.Skill2), e); Run(w, h, 7); h.SinceHurt = 0; h.Health = h.MaxHealth / 3; int low = h.Health; Press(w, h, Buttons.Skill4, 1.5f); e.Place(w.OnGround(h.Feet.X, h.Feet.Z - 5), MathF.PI); Run(w, h, 0.6f);
        int wet = Hurt(Press(w, h, Buttons.Skill2), e); Assert.True(wet > dry * 1.2f, $"{dry} dry, {wet} wet"); Run(w, h, 4); Assert.InRange(h.Health - low, h.MaxHealth / 4, h.MaxHealth / 2);
    }

    [Fact] public void SmokeThrowsCreaturesOffAndTheNextCutIsHeavy()
    {
        var (w, h) = Field(HeroClass.Slipknife); var e = Dummy(w, h, 2); int plain = Hurt(Press(w, h, Buttons.Attack, 0.4f), e); Run(w, h, 1.2f); Assert.Same(h, e.Target);
        Press(w, h, Buttons.Skill1, 0.4f); Assert.Null(e.Target); Assert.True(h.HiddenLeft > 1); h.Place(w.OnGround(e.Feet.X, e.Feet.Z + 2), 0); e.Place(e.Feet, MathF.PI); var seen = Press(w, h, Buttons.Attack, 0.3f);
        Assert.True(Hurt(seen, e) > plain * 1.35f); Assert.Contains(seen, x => x is DamageDealt { Source: DamageSource.Ambush }); Assert.Equal(0, h.HiddenLeft);
    }
    [Fact] public void SlipcutEndsBehindTheTargetHavingCutItOnce()
    { var (w, h) = Field(HeroClass.Slipknife); var e = Dummy(w, h, 5); var seen = Press(w, h, Buttons.Skill2, 0.5f); Assert.True(h.Feet.Z < e.Feet.Z - 0.5f, "not behind"); Assert.Equal(1, seen.Count(x => x is DamageDealt)); }
    [Fact] public void FinishIsWorseForTheWounded()
    {
        int On(float share) { var (w, h) = Field(HeroClass.Slipknife); var e = Dummy(w, h, 2.2f); e.Health = (int)(e.MaxHealth * share); return Hurt(Press(w, h, Buttons.Skill4), e); }
        Assert.True(On(0.1f) > On(1) * 1.9f);
    }

    /// <summary>The scripted player beats every kind of pack with every class, on foot and riding, in a sensible time.</summary>
    [Theory] [InlineData(HeroClass.Warden)] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)]
    public void EveryClassCanWinAlone(HeroClass c)
    {
        foreach (bool foot in new[] { true, false }) foreach (int pack in new[] { 1, 3, 4 })
        {
            var (w, h, m) = FirstField.Create(kind: c); if (foot) { w.Context.Actors.Remove(m); h.Companion = null; } var first = w.Context.Actors.OfType<Enemy>().First(e => e.Pack == pack); h.Place(w.OnGround(first.Home.X + 8, first.Home.Z + 24), 0); m.Place(w.OnGround(first.Home.X + 10, first.Home.Z + 24), 0);
            w.Context.Actors.RemoveAll(a => a is Enemy e && e.Pack != pack); var bot = new FieldBot(w, h, 0.8f, 4) { Pack = pack, OnFootOnly = foot }; int fight = 0, t = 0;
            while (w.Context.Actors.Any(a => a is Enemy { Alive: true }) && t++ < 60 * 120) { h.Input = bot.Next(); w.Step(); if (w.Context.Actors.Any(a => a is Enemy { Mood: EnemyMood.Fight })) fight++; Assert.True(h.Alive, $"{c} fell to pack {pack}, on foot {foot}"); }
            Assert.InRange(fight / 60f, 2, 80);      // these heroes have no cubes, which creatures of level 9 allow for
        }
    }
    [Theory] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)]
    public void RandomButtonsNeverBreakTheRules(HeroClass c) => Parallel.For(0, 8, s =>
    {
        var (w, h, m) = FirstField.Create((uint)s, kind: c); Practise(h); var r = new SimRandom((ulong)s + 7);
        for (int i = 0; i < 60 * 60; i++)
        {
            if (i % 12 == 0) h.Input = new(0, (Buttons)(r.NextULong() & 0x3FFF & r.NextULong()), new(r.NextFloat() * 2 - 1, r.NextFloat() * 2 - 1), r.NextFloat() * 6, 0); w.Step();
            Assert.InRange(h.Health, 0, h.MaxHealth); Assert.Equal(h.Riding is not null, m.Rider is not null); Assert.True(w.Context.Projectiles.Count < 200);
            Assert.True(float.IsFinite(h.Feet.Length()) && !w.Terrain.Overlaps(h.Riding is null ? h.Feet : m.Feet, 0.3f, 1.2f), $"seed {s} tick {i}: stuck at {h.Feet}");
        }
    });
}
