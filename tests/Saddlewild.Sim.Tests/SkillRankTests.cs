using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Progression;
using Xunit;

/// <summary>Points put into class skills change them, and each specialisation does what its card says.</summary>
public class SkillRankTests
{
    static (SimWorld W, Hero H) Field(HeroClass c, string? path = null, params string[] ranks)
    {
        var (w, h, m) = FirstField.Create(packs: false, kind: c); w.Context.Actors.Remove(m); h.Companion = null; h.Level = 30; h.Skills!.Respec();
        foreach (string id in ranks) for (int i = 0; i < 5; i++) Assert.Null(h.Skills.Raise(new(id), 30)); if (path is not null) Assert.Null(h.Skills.Raise(new("path." + path), 30)); Run(w, h, 0.2f); return (w, h);
    }
    static Enemy Dummy(SimWorld w, Hero h, float ahead, float side = 0)
    { var e = w.AddEnemy("enemy.snapper", 9, w.OnGround(h.Feet.X + side, h.Feet.Z - ahead), 1); e.Kind = e.Kind with { MoveSpeed = 0, Attacks = [e.Kind.Attacks[0] with { Range = -9, Lunge = 0 }] }; e.MaxHealth = e.Health = 1000000; e.Place(e.Feet, MathF.PI); return e; }
    static List<ISimEvent> Run(SimWorld w, Hero h, float seconds, Vector2 move = default, Buttons held = 0)
    { var seen = new List<ISimEvent>(); for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); seen.AddRange(w.Events); } return seen; }
    static List<ISimEvent> Press(SimWorld w, Hero h, Buttons b, float then = 1, Vector2 move = default) { var a = Run(w, h, 0.05f, move, b); a.AddRange(Run(w, h, then, move)); return a; }
    static int Hurt(IEnumerable<ISimEvent> all, Enemy e) => all.OfType<DamageDealt>().Where(d => d.Hit.Target == e.Id).Sum(d => d.Hit.Damage);
    static readonly Buttons[] Slot = [Buttons.Skill1, Buttons.Skill2, Buttons.Skill3, Buttons.Skill4];

    public static IEnumerable<object[]> EverySkill() => ClassSkills.Slots.SelectMany(c => Enumerable.Range(0, 4).Select(i => new object[] { c.Key, i }));

    /// <summary>Uses each skill untrained and at rank 5, and checks every number its card promises.</summary>
    [Theory] [MemberData(nameof(EverySkill))]
    public void RanksDoWhatTheCardSays(HeroClass c, int slot)
    {
        string id = ClassSkills.Slots[c][slot]; var node = ContentDb.Load().Get<SkillNodeDef>(new(id)); var one = node.Gain!; Assert.True(node.Works);
        (int Damage, float Wait, float Lasts) Use(params string[] ranks)
        {
            var (w, h) = Field(c, null, ranks); var e = Dummy(w, h, c is HeroClass.Fletcher or HeroClass.Stormhand && slot > 0 ? 6 : 1.8f); h.Health = h.MaxHealth / 5; h.SinceHurt = 0; float wait = 0, lasts = 0; int had = h.Health, damage = 0;
            for (int i = 0; i < 300; i++)
            { h.Input = new(w.Context.Tick, i < 3 ? Slot[slot] : 0, default, 0, 0); w.Step(); wait = MathF.Max(wait, h.Cooldowns[slot]); lasts = MathF.Max(lasts, MathF.Max(h.RallyLeft, MathF.Max(h.HawkLeft, MathF.Max(h.HiddenLeft, e.PinnedUntil > w.Context.Tick ? (e.PinnedUntil - w.Context.Tick) / 60f : 0)))); damage += Hurt(w.Events, e); }
            return (id == "skill.mending_rain" ? h.Health - had : damage, wait, lasts);
        }
        var plain = Use(); var best = Use(id);
        float slack = id == "skill.mending_rain" ? 0.12f : 0.06f; if (one.Power > 0) Assert.InRange(best.Damage / (float)plain.Damage, 1 + 5 * one.Power - slack, 1 + 5 * one.Power + slack);      // healing comes in whole points else Assert.InRange(best.Damage, plain.Damage * 0.99f, plain.Damage * 1.01f + 1);
        if (one.Cooldown > 0) Assert.InRange(plain.Wait / best.Wait, 1 + 5 * one.Cooldown - 0.05f, 1 + 5 * one.Cooldown + 0.05f); else Assert.Equal(plain.Wait, best.Wait, 2);
        if (one.Time > 0 && id != "skill.brace") Assert.InRange(best.Lasts / plain.Lasts, 1 + 5 * one.Time - 0.05f, 1 + 5 * one.Time + 0.05f);
    }
    [Theory] [InlineData(HeroClass.Warden, 1, 3.25f)] [InlineData(HeroClass.Warden, 2, 5.4f)]
    public void RanksReachFurther(HeroClass c, int slot, float gap)
    {
        bool Hits(params string[] ranks) { var (w, h) = Field(c, null, ranks); var e = Dummy(w, h, 0); e.Place(w.OnGround(h.Feet.X, h.Feet.Z + gap + e.HalfWidth), 0); return Hurt(Press(w, h, Slot[slot], 1), e) > 0; }
        Assert.False(Hits()); Assert.True(Hits(ClassSkills.Slots[c][slot]));
    }
    [Fact] public void EveryCardSaysWhatARankBringsWithNoBlanks()
    {
        foreach (var c in Enum.GetValues<HeroClass>()) { var b = new SkillBook(ContentDb.Load(), c); foreach (var n in b.Nodes.Where(n => n.Column is SkillColumn.Class or SkillColumn.Path)) { string t = b.PerRank(n); Assert.NotEqual("", t); Assert.DoesNotContain("{", t); Assert.DoesNotContain(" 0%", t); } }
    }
    [Theory] [InlineData(HeroClass.Warden)] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)]
    public void OneOfTwoPathsAtTenFreeUntilTakenBack(HeroClass c)
    {
        var db = ContentDb.Load(); var b = new SkillBook(db, c); var two = b.Nodes.Where(n => n.Column == SkillColumn.Path).ToArray(); Assert.Equal(2, two.Length);
        Assert.Equal("Level 10", b.Raise(two[0].Id, 9)); int left = b.Left(10); Assert.Null(b.Raise(two[0].Id, 10)); Assert.Equal(left, b.Left(10)); Assert.Same(two[0], b.Path); Assert.NotNull(b.Raise(two[0].Id, 10)); Assert.StartsWith("You chose", b.Raise(two[1].Id, 10));
        b.Respec(); Assert.Null(b.Path); Assert.Null(b.Raise(two[1].Id, 10)); Assert.Single(new SkillBook(db, c, two.ToDictionary(n => n.Id.Value, _ => 1)).Ranks);
    }

    [Fact] public void BulwarkAnswersABlockedBlow()
    {
        (int, bool) Block(string? path)
        {
            var (w, h) = Field(HeroClass.Warden, path); var e = Dummy(w, h, 1.8f); Run(w, h, 0.6f, default, Buttons.Skill1); Assert.True(h.Bracing); int had = h.Health;
            new CombatResolver().Resolve(w.Context, new(e.Id, h.Id, w.Context.NewHit(), w.Context.Tick, 50, DamageSource.Enemy, new(0, 0, 1), 2, 0, 0.2f)); Assert.Equal(had, h.Health); return (e.MaxHealth - e.Health, e.StaggerLeft > 0);
        }
        Assert.Equal((0, false), Block(null)); var (hurt, dazed) = Block("bulwark"); Assert.True(hurt > 0 && dazed);
    }
    [Fact] public void RockbreakerCracksTheGroundAhead()
    {
        int Far(string? path) { var (w, h) = Field(HeroClass.Warden, path); var e = Dummy(w, h, 8); return Hurt(Press(w, h, Buttons.Skill3), e); }
        Assert.Equal(0, Far(null)); Assert.True(Far("rockbreaker") > 0);
    }
    [Fact] public void LongshotRewardsDistance()
    {
        int Shot(string? path, float far) { var (w, h) = Field(HeroClass.Fletcher, path); var e = Dummy(w, h, far); return Hurt(Press(w, h, Buttons.Attack), e); }
        int near = Shot("longshot", 3), far = Shot("longshot", 20); Assert.InRange(far / (float)Shot(null, 20), 1.12f, 1.22f); Assert.InRange(near / (float)Shot(null, 3), 1, 1.08f);
    }
    [Fact] public void HarrierShootsFasterOnlyOnTheMove()
    {
        int Shots(string? path, Vector2 move) { var (w, h) = Field(HeroClass.Fletcher, path); int n = 0; for (int i = 0; i < 600; i++) { h.Input = new(w.Context.Tick, i % 4 < 2 ? Buttons.Attack : 0, move, 0, 0); w.Step(); n += w.Events.Count(x => x is ShotLoosed); } return n; }
        Assert.Equal(Shots(null, default), Shots("harrier", default)); Assert.InRange(Shots("harrier", new(0.5f, 0)) / (float)Shots(null, new(0.5f, 0)), 1.04f, 1.15f);
    }
    [Fact] public void ThunderheadBoltsJumpOnce()
    {
        int Second(string? path) { var (w, h) = Field(HeroClass.Stormhand, path); var a = Dummy(w, h, 8); var b = Dummy(w, h, 8, 5); h.Focus = a.Id; var seen = Press(w, h, Buttons.Attack); return Math.Min(Hurt(seen, a), Hurt(seen, b)); }
        Assert.Equal(0, Second(null)); Assert.True(Second("thunderhead") > 0);
    }
    [Fact] public void RainkeeperBoltsMendAndRainLastsLonger()
    {
        (int, float) Go(string? path) { var (w, h) = Field(HeroClass.Stormhand, path); Dummy(w, h, 8); h.Health = h.MaxHealth / 2; h.SinceHurt = 0; int had = h.Health; Press(w, h, Buttons.Attack); int got = h.Health - had; Run(w, h, 0.5f); float most = 0; for (int i = 0; i < 60; i++) { Run(w, h, 0.01f, default, i < 3 ? Buttons.Skill4 : 0); most = MathF.Max(most, h.RainLeft); } return (got, most); }
        var plain = Go(null); var keeper = Go("rainkeeper"); Assert.Equal(0, plain.Item1); Assert.True(keeper.Item1 > 0); Assert.True(keeper.Item2 > plain.Item2 * 1.25f);
    }
    [Fact] public void ShadeVanishesAgainAfterAKillFromTheSmoke()
    {
        float Hidden(string? path) { var (w, h) = Field(HeroClass.Slipknife, path); var e = Dummy(w, h, 1.8f); e.Health = 1; h.HiddenLeft = 1; Press(w, h, Buttons.Attack, 0.35f); Assert.False(e.Alive); return h.HiddenLeft; }
        Assert.Equal(0, Hidden(null)); Assert.True(Hidden("shade") > 0.8f);
    }
    [Fact] public void DancerHitsBringSkillsBackSooner()
    {
        float Wait(string? path) { var (w, h) = Field(HeroClass.Slipknife, path); Dummy(w, h, 1.6f); h.Cooldowns[3] = 10; Press(w, h, Buttons.Attack, 0.5f); return h.Cooldowns[3]; }
        Assert.InRange(Wait("dancer") / Wait(null), 0.95f, 0.98f);
    }
}
