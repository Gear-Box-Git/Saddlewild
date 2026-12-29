using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts;
using Xunit;

public class TamingTests
{
    static readonly Vector2 North = new(0, -1);
    static void Run(SimWorld w, Hero h, float seconds, Vector2 move = default, Buttons held = 0, Action<ISimEvent>? see = null)
    { for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); if (see is not null) foreach (var e in w.Events) see(e); } }
    static void Press(SimWorld w, Hero h, Action<ISimEvent>? see = null) { Run(w, h, 0.04f, default, Buttons.Interact, see); Run(w, h, 0.02f, default, 0, see); }
    static (SimWorld, Hero, Mount) Meadow(int peppers = 4, float gap = 5)
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 3, w.OnGround(0, 4)); var m = w.AddWild("mount.emberjack", 0, 4 - gap, 3); Pantry.Give(w.Context, h, m.Kind.Food, peppers, default); return (w, h, m);
    }

    [Fact] public void PatienceAloneWinsAnEmberjack()
    {
        var (w, h, wild) = Meadow(); var parts = new List<int>(); MountTamed? won = null; Press(w, h); float took = 0;
        while (won is null && took < 60) { Run(w, h, 0.1f, see: e => { if (e is TrustGained t) parts.Add(t.Parts); if (e is MountTamed t2) won = t2; }); took += 0.1f; }
        Assert.NotNull(won); Assert.Equal([1, 2, 3, 4], parts); Assert.InRange(took, 10, 28); Assert.Equal(0, Pantry.Count(h, wild.Kind.Food));
        var m = h.Companion!; Assert.Same(h, m.Owner); Assert.Null(m.Wild); Assert.Equal(won.Mount.Id, m.Record); Assert.Single(h.Stable); Assert.Null(w.Context.Find(wild.Id)); Assert.True(h.Xp > 0);
        Run(w, h, 0.1f, default, Buttons.Whistle); Run(w, h, 4); Assert.Same(m, h.Riding);
    }

    [Fact] public void MovingLosesOnlyThePartBeingWon()
    {
        var (w, h, m) = Meadow(); int parts = 0; Press(w, h); while (parts < 2) Run(w, h, 0.05f, see: e => { if (e is TrustGained t) parts = t.Parts; });
        Run(w, h, 2.2f); Assert.True(m.Wild!.Trust > 2.1f); string why = ""; Run(w, h, 0.2f, North, see: e => { if (e is OfferEnded o) why = o.Why; });
        Assert.Equal("you moved", why); Assert.Equal(2, m.Wild.Trust); Assert.Equal(2, Pantry.Count(h, m.Kind.Food)); Assert.Equal(m.MaxHealth, m.Health);
    }
    [Fact] public void LookingAroundIsAllowed()
    {
        var (w, h, m) = Meadow(); Press(w, h); for (int i = 0; i < 180; i++) { h.Input = new(0, 0, default, i * 0.05f, 0.3f); w.Step(); } Assert.True(m.Wild!.Offering || m.Wild.Parts > 0);
    }
    [Fact] public void RunningUpFrightensItAndWalkingDoesNot()
    {
        int Frights(Buttons b) { var (w, h, _) = Meadow(gap: 20); int n = 0; Run(w, h, b == 0 ? 3 : 5.5f, North, b, e => { if (e is MountStartled) n++; }); return n; }
        Assert.True(Frights(0) > 0); Assert.Equal(0, Frights(Buttons.Walk));
    }
    [Fact] public void ItNeedsItsOwnFood()
    { var (w, h, m) = Meadow(0); string why = ""; Press(w, h, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("food", why); Assert.False(m.Wild!.Offering); }

    [Fact] public void RunningOutOfFoodKeepsTheTrust()
    { var (w, h, m) = Meadow(1); string why = ""; Press(w, h); Run(w, h, 9, see: e => { if (e is OfferEnded o) why = o.Why; }); Assert.Equal("it wants more", why); Assert.Equal(1, m.Wild!.Trust); Pantry.Give(w.Context, h, m.Kind.Food, 1, default); Press(w, h); Run(w, h, 9); Assert.Equal(2, m.Wild.Trust); }

    [Fact] public void ATamedMountIsThereAfterLoading()
    {
        var (w, h, _) = Meadow(); Press(w, h); Run(w, h, 30); Assert.NotNull(h.Companion); var id = h.Companion.Record; h.Stable.Insert(0, new(Guid.NewGuid(), MountKind.Emberjack, 0, "Spare", 1, 0, 0, []));
        var save = Saddlewild.Sim.Save.HeroSave.Capture(h, Saddlewild.Sim.Save.CharacterSave.Fresh("Wren", HeroClass.Warden), Guid.Empty, 0); var other = new SimWorld(7); var k = other.AddHero(HeroClass.Warden, 1, other.OnGround(0, 4)); Saddlewild.Sim.Save.HeroSave.Apply(k, save, other, Guid.Empty);
        Assert.Equal(2, k.Stable.Count); Assert.Equal(id, k.Companion!.Record); Run(other, k, 0.1f, default, Buttons.Whistle); Run(other, k, 4); Assert.NotNull(k.Riding);
    }

    [Fact] public void AFullStableIsNotOverfilled()
    { var (w, h, m) = Meadow(); for (int i = 0; i < 4; i++) h.Stable.Add(new(Guid.NewGuid(), MountKind.Emberjack, 0, "", 1, 0, 0, [])); string why = ""; Press(w, h, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("full", why); Assert.False(m.Wild!.Offering); }

    [Fact] public void AWildMountCannotBeHurt()
    { var (w, h, m) = Meadow(gap: 1.5f); int dealt = 0; Run(w, h, 0.05f, default, Buttons.Attack, e => { if (e is DamageDealt) dealt++; }); Run(w, h, 1, see: e => { if (e is DamageDealt) dealt++; }); Assert.Equal(0, dealt); Assert.Equal(m.MaxHealth, m.Health); }

    [Fact] public void TheSnareOpensOnlyOnceItsGuardsAreBeaten()
    {
        var (w, h, m) = RescueField.Create(); h.Place(m.Feet + new Vector3(0, 0, 1.5f), 0); string why = ""; Press(w, h, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("guards", why); Assert.Equal(MountState.Trapped, m.State);
        w.Context.Actors.RemoveAll(a => a is Enemy); bool freed = false; Press(w, h, e => freed |= e is MountFreed); Assert.True(freed); Assert.Equal(MountState.Wild, m.State); Assert.Equal(1, m.Wild!.Trust);
    }

    /// <summary>The rescue from start to finish through the buttons alone: fight, free, pick peppers, tame, ride away.</summary>
    [Theory] [InlineData(7u)] [InlineData(11u)] [InlineData(29u)]
    public void ANewHeroCanWinTheirFirstMount(uint seed)
    {
        var (w, h, _) = RescueField.Create(seed); var bot = new RescueBot(w, h); float t = 0; for (; t < 240 && h.Riding is null; t += SimConst.Dt) { h.Input = bot.Next(); w.Step(); }
        Assert.True(h.Riding is not null, $"no mount after {t:0} s, at step {bot.Doing}"); Assert.Single(h.Stable);
    }

    [Fact] public void ASnaredMountComesBackOnlyForSomeoneWithout()
    {
        var (w, h, m) = RescueField.Create(); w.Context.Actors.RemoveAll(a => a is Enemy); w.Context.Actors.Remove(m); Run(w, h, 20); Assert.Contains(w.Context.Actors, a => a is Mount { State: MountState.Trapped });
        w.Context.Actors.RemoveAll(a => a is Mount); w.AddMount("mount.emberjack", h, h.Feet); Run(w, h, 20); Assert.DoesNotContain(w.Context.Actors, a => a is Mount { State: MountState.Trapped });
    }
}

public class MountStateTests
{
    static void Run(SimWorld w, Hero h, float seconds, Buttons held = 0, Action<ISimEvent>? see = null)
    { for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, default, 0, 0); w.Step(); if (see is not null) foreach (var e in w.Events) see(e); } }

    /// <summary>The camera stands behind the hero, so a companion must not.</summary>
    [Theory] [InlineData(0f)] [InlineData(1.6f)] [InlineData(-2.4f)]
    public void AFollowingMountKeepsOutOfThePicture(float turn)
    {
        var (w, h, m) = FirstField.Create(packs: false); int blocking = 0, ticks = 0; float far = 0; float yaw = 0;
        void Walk(float seconds, bool judge) { for (int i = 0; i < seconds * 60; i++) { var way = Angles.Forward(yaw); h.Input = new(0, 0, new(way.X, way.Z), yaw, 0); w.Step(); if (!judge) continue; ticks++; var d = m.Feet - h.Feet; float front = Vector3.Dot(d, way), across = MathF.Abs(d.X * way.Z - d.Z * way.X); if (front is < -0.5f and > -6 && across < 1.2f) blocking++; far = MathF.Max(far, d.Length()); } }
        Walk(3, false); yaw = turn; Walk(8, true); Assert.True(blocking < ticks * 0.1f, $"in the way for {blocking} of {ticks} ticks"); Assert.True(far < 9, $"{far} m away");
        m.Place(h.Feet - Angles.Forward(yaw) * 3, yaw); for (int i = 0; i < 120; i++) { h.Input = new(0, 0, default, yaw, 0); w.Step(); } var rest = m.Feet - h.Feet; Assert.True(MathF.Abs(rest.X * Angles.Forward(yaw).Z - rest.Z * Angles.Forward(yaw).X) > 1.5f, "still behind a hero who stands");
        var still = m.Feet; for (int i = 0; i < 120; i++) { h.Input = new(0, 0, default, yaw, 0); w.Step(); } Assert.True(Vector3.Distance(still, m.Feet) < 1, "it fidgets");
    }

    [Fact] public void ABeatenMountRunsClearRestsAndComesBackWell()
    {
        var (w, h, m) = FirstField.Create(packs: false); var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(0, -40)); var combat = new CombatResolver();
        for (int i = 0; i < 50; i++) combat.Resolve(w.Context, new(foe.Id, m.Id, w.Context.NewHit(), 0, 40, DamageSource.Enemy, Vector3.UnitZ));
        Assert.Equal(MountState.Retreated, m.State); Assert.True(m.Alive); w.Context.Actors.Remove(foe); string why = ""; Run(w, h, 4); Assert.True(Vector3.Distance(m.Feet, h.Feet) > 10);
        Run(w, h, 0.05f, Buttons.Whistle, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("resting", why); bool back = false; Run(w, h, 13, 0, e => back |= e is MountRecovered);
        Assert.True(back); Assert.Equal(m.MaxHealth, m.Health); Run(w, h, 4); Assert.True(Vector3.Distance(m.Feet, h.Feet) < 7);
    }

    [Fact] public void AMountThatCannotFollowWaitsAndThenComes()
    {   // a hero far out over deep water has nowhere to put an Emberjack
        var (w, h, m) = FirstField.Create(packs: false); var at = m.Feet; h.Feet = h.PrevFeet = h.Feet with { Y = h.Feet.Y + 40 };
        Assert.False(MountSystem.BringClose(w.Context, m, h, 10)); Assert.Equal(MountState.Waiting, m.State); Assert.Equal(at, m.Feet);
        h.Place(w.OnGround(0, 30), 0); Run(w, h, 3); Assert.Equal(MountState.Following, m.State);
    }
    [Fact] public void SnappersCanDriveOffALooseMountButNeverKillIt()
    {
        var (w, h, m) = FirstField.Create(packs: false); int hurt = 0; for (int i = 0; i < 4; i++) w.AddEnemy("enemy.snapper_bruiser", 14, w.OnGround(i - 2, -5), 1);
        Run(w, h, 40, 0, e => { h.Health = h.MaxHealth; if (e is DamageDealt d && d.Hit.Target == m.Id) hurt++; }); Assert.True(hurt > 0); Assert.InRange(m.Health, 1, m.MaxHealth);
    }
    [Fact] public void EveryMountHasFourTestsAndAFoodThatGrows()
    { var c = ContentDb.Load(); foreach (var k in c.All<MountDef>()) { var t = c.Get<TamingDef>(k.Id); Assert.Equal(4, t.Seconds.Count); Assert.Contains(c.All<ForageDef>(), f => f.Food == k.Food); } }
}
