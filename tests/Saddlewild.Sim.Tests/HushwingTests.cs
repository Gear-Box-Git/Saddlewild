using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts;
using Xunit;

public class HushwingTests
{
    static readonly Vector2 North = new(0, -1);
    static void Run(SimWorld w, Hero h, float seconds, Vector2 move = default, Buttons held = 0, Action<ISimEvent>? see = null)
    { for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); if (see is not null) foreach (var e in w.Events) see(e); } }
    static (SimWorld, Hero, Mount) Saddled(float x = -120, float z = 40, uint seed = 7)
    {
        var w = new SimWorld(seed); while (w.Terrain.Overlaps(w.OnGround(x, z), 0.55f, 2.3f)) x += 3; var h = w.AddHero(HeroClass.Warden, 9, w.OnGround(x, z)); var m = w.AddMount("mount.hushwing", h, w.OnGround(x, z), "tuning.ride.hushwing");
        MountSystem.Climb(w.Context, m, h); Run(w, h, 0.2f); return (w, h, m);
    }
    /// <summary>Beats its wings each time it stops rising, and returns the height gained.</summary>
    static float Climb(SimWorld w, Hero h, Mount m, int beats, Vector2 move = default)
    {
        float from = m.Feet.Y, top = from;
        for (int i = 0; i < beats; i++) { Run(w, h, 0.03f, move, Buttons.Jump); do { Run(w, h, 0.02f, move); top = MathF.Max(top, m.Feet.Y); } while (m.Velocity.Y > 0.5f); }
        return top - from;
    }

    [Fact] public void FiveBeatsGainHeightAndASixthDoesNothing()
    {
        var (w, h, m) = Saddled(); float up = Climb(w, h, m, 5); Assert.InRange(up, 18, 28); Assert.Equal(0, m.Wingbeats);
        string why = ""; float y = m.Feet.Y; Run(w, h, 0.1f, default, Buttons.Jump, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("wingbeats", why); Assert.True(m.Feet.Y <= y);
    }

    [Fact] public void TheRiderIsWarnedBeforeTheLastBeat()
    {
        var (w, h, m) = Saddled(); int warned = 0; for (int i = 0; i < 4; i++) { Run(w, h, 0.03f, default, Buttons.Jump, e => { if (e is MountMeterLow) warned++; }); Run(w, h, 0.5f); }
        Assert.Equal(1, warned); Assert.Equal(1, m.Wingbeats);
    }

    [Fact] public void ItGlidesFarAndNeverDrops()
    {
        var (w, h, m) = Saddled(); Climb(w, h, m, 5); var from = m.Feet; float fastest = 0, seconds = 0;
        while (!m.Grounded && !m.InWater && seconds < 60) { Run(w, h, 0.1f, North); fastest = MathF.Min(fastest, m.Velocity.Y); seconds += 0.1f; }
        float far = Angles.Flat(m.Feet - from).Length(); Assert.True(fastest >= -2.2f, $"fell at {fastest}"); Assert.InRange(far, 60, 320); Assert.NotNull(h.Riding);
    }

    [Fact] public void LandingGivesEveryBeatBack() { var (w, h, m) = Saddled(); Climb(w, h, m, 2); Assert.Equal(3, m.Wingbeats); Run(w, h, 14); Assert.True(m.Grounded); Assert.Equal(5, m.Wingbeats); }

    [Fact] public void WalkingOffAnEdgeBecomesAGlide()
    {
        var (w, h, m) = Saddled(); m.Place(m.Feet + new Vector3(0, 30, 0), 0); m.Grounded = false; float worst = 0; Run(w, h, 4, North, 0, _ => { }); for (int i = 0; i < 60; i++) { Run(w, h, 0.02f, North); worst = MathF.Min(worst, m.Velocity.Y); }
        Assert.InRange(worst, -2.2f, -1); Assert.Equal(5, m.Wingbeats);
    }

    [Fact] public void ALooseOwlNeverDropsAndComesToAHeroInTheAir()
    {
        var (w, h, m) = Saddled(); Climb(w, h, m, 5); Run(w, h, 0.05f, North, Buttons.Skill2); Assert.Null(h.Riding); float worst = 0; for (int i = 0; i < 200; i++) { Run(w, h, 0.02f); worst = MathF.Min(worst, m.Velocity.Y); } Assert.True(worst >= -9.1f, $"{worst}");
        Run(w, h, 0.05f, default, Buttons.Whistle); Run(w, h, 5); Assert.Same(m, h.Riding);
    }

    [Theory] [InlineData(0f)] [InlineData(20f)]
    public void TalonDropHitsWhoeverIsLookedAt(float height)
    {
        var (w, h, m) = Saddled(); if (height > 0) { m.Place(m.Feet + new Vector3(0, height, 0), 0); m.Grounded = false; Run(w, h, 0.1f); }
        var foe = w.AddEnemy("enemy.snapper_bruiser", 14, w.OnGround(m.Feet.X, m.Feet.Z - 9), 1); int damage = 0; Run(w, h, 0.05f, default, Buttons.Dodge); Run(w, h, 1.8f, default, 0, e => { if (e is DamageDealt { Source: DamageSource.SaddleSkill } d) damage += d.Hit.Damage; });
        Assert.True(damage > 0, "missed"); Assert.False(w.Terrain.Overlaps(m.Feet, 0.3f, 1.2f)); Assert.NotNull(h.Riding);
        Damage[height > 0 ? 1 : 0] = damage; if (Damage[0] > 0 && Damage[1] > 0) Assert.True(Damage[1] > Damage[0] * 1.3f, $"{Damage[0]} low, {Damage[1]} high");
    }
    static readonly int[] Damage = new int[2];

    [Fact] public void ADiveWithNobodyBelowStillEndsWell()
    { var (w, h, m) = Saddled(); m.Place(m.Feet + new Vector3(0, 100, 0), 0); m.Grounded = false; Run(w, h, 0.05f, default, Buttons.Dodge); Run(w, h, 3); Assert.False(m.Charging); Assert.True(m.Velocity.Y >= -2.2f); Run(w, h, 50); Assert.True(m.Grounded); }

    [Fact] public void RestingOnWaterGivesBeatsBackOneAtATime()
    {
        var (w, h) = AtSea(); var m = w.AddMount("mount.hushwing", h, h.Feet, "tuning.ride.hushwing");
        MountSystem.Climb(w.Context, m, h); m.Grounded = false; m.Wingbeats = 0; Run(w, h, 1); Assert.True(m.InWater); Assert.Equal(0, m.Wingbeats); Run(w, h, 1.4f); Assert.Equal(1, m.Wingbeats);
        Assert.InRange(Climb(w, h, m, 1), 3, 6);
    }

    // ---- changing mounts ----

    static MountRecord Kept(Hero h, MountKind kind) { var r = new MountRecord(Guid.NewGuid(), kind, 0, "", 9, 0, 0, []); h.Stable.Add(r); return r; }
    static string Press(SimWorld w, Hero h, Buttons b) { string why = ""; Run(w, h, 0.05f, default, b, e => { if (e is Refused r) why = r.Why; }); return why; }

    [Fact] public void AnOwlCatchesAFallingHeroAndGlides()
    {
        var (w, h, _) = FirstField.Create(packs: false); var owl = Kept(h, MountKind.Hushwing); h.Place(h.Feet + new Vector3(0, 60, 0), 0); h.Grounded = false; Run(w, h, 1.2f); Assert.True(h.Velocity.Y < -15);
        Assert.Equal("", Press(w, h, Buttons.SwapNext)); Assert.Equal(owl.Id, h.Riding?.Record); Assert.Equal(5, h.Riding!.Wingbeats); float y = h.Feet.Y; Run(w, h, 1); Assert.True(h.Riding.Velocity.Y > -2.2f, $"{h.Riding.Velocity.Y}"); Assert.True(y - h.Feet.Y < 9, $"fell {y - h.Feet.Y}"); Assert.Equal(MountDoing.Gliding, h.Riding.Doing);
    }

    [Fact] public void OnTheWingNoOtherMountWillCome()
    {
        var (w, h, m) = Saddled(); if (h.Companion?.Record is not { } mine || h.Stable.All(r => r.Id != mine)) { var r = Kept(h, MountKind.Hushwing); m.Record = r.Id; h.Companion = m; } Kept(h, MountKind.Emberjack); Climb(w, h, m, 3);
        Assert.Contains("owl", Press(w, h, Buttons.SwapNext)); Assert.Same(m, h.Riding); Assert.Contains("land first", Press(w, h, Buttons.Whistle)); Assert.Same(m, h.Riding);
        for (int i = 0; i < 60 && !m.Grounded; i++) Run(w, h, 0.5f); Run(w, h, 0.2f); Assert.Equal("", Press(w, h, Buttons.SwapNext)); Assert.Equal(MountKind.Emberjack, h.Riding!.Kind.Kind);
    }

    [Fact] public void ASecondOwlBringsNoFreshWingbeats()
    {
        var (w, h, m) = Saddled(); var r = Kept(h, MountKind.Hushwing); m.Record = r.Id; h.Companion = m; h.Stable.RemoveAll(o => o.Id != r.Id); Kept(h, MountKind.Hushwing); Climb(w, h, m, 4);
        Press(w, h, Buttons.SwapNext); Assert.NotSame(m, h.Riding); Assert.Equal(1, h.Riding!.Wingbeats);
    }

    [Fact] public void AnOwlLiftsASwimmerOutOfDeepWater()
    {
        var (w, h) = AtSea(); var pal = Kept(h, MountKind.Hushwing); Run(w, h, 1.5f); Assert.True(h.InWater); Assert.Equal("", Press(w, h, Buttons.SwapNext)); Assert.Equal(pal.Id, h.Riding?.Record); Run(w, h, 0.7f); Assert.InRange(Climb(w, h, h.Riding!, 2), 6, 14);
    }

    [Fact] public void AWhistleAtSeaBringsTheOwlOnTheWing()
    {
        var (w, h) = AtSea(); var m = w.AddMount("mount.hushwing", h, h.Feet + new Vector3(200, 20, 0), "tuning.ride.hushwing"); m.Grounded = false; Run(w, h, 1); Assert.Equal("", Press(w, h, Buttons.Whistle)); Run(w, h, 5); Assert.Same(m, h.Riding);
    }

    static (SimWorld, Hero) AtSea()
    {
        var w = new SimWorld(7); float x = 0, z = 0; for (int i = 0; i < 4000 && w.Terrain.GroundAt(x, z) > w.Terrain.WaterLevel - 5; i++) { x = (i % 64) * 45 - 1400; z = i / 64 * 45 - 1400; }
        Assert.True(w.Terrain.GroundAt(x, z) <= w.Terrain.WaterLevel - 5, "no deep water found"); return (w, w.AddHero(HeroClass.Warden, 9, new(x, w.Terrain.WaterLevel - 1, z)));
    }

    [Fact] public void TackMakesItGlideFasterAndDropHarder()
    {
        (float Speed, int Hit) Fly(string? saddle)
        {
            var (w, h, m) = Saddled(); if (saddle is not null) { var i = new Saddlewild.Sim.Items.ItemInstance(Guid.NewGuid(), new(saddle), h.Level, Saddlewild.Sim.Items.Rarity.Common, 1, []); h.Items!.Add(i); int at = h.Stable.FindIndex(r => r.Id == m.Record); h.Stable[at] = h.Stable[at] with { Tack = [i.Uid] }; Run(w, h, 0.5f); }
            Climb(w, h, m, 4, North); Run(w, h, 1.5f, North); float speed = m.Speed; m.Place(w.OnGround(-120, 40) + new Vector3(0, 12, 0), 0); m.Velocity = default; w.AddEnemy("enemy.snapper_bruiser", 14, w.OnGround(m.Feet.X, m.Feet.Z - 6), 1); int hit = 0;
            Run(w, h, 0.05f, default, Buttons.Dodge); Run(w, h, 1.5f, default, 0, e => { if (e is DamageDealt { Source: DamageSource.SaddleSkill } d) hit += d.Hit.Damage; }); return (speed, hit);
        }
        var plain = Fly(null); Assert.True(plain.Hit > 0, "missed"); Assert.InRange(Fly("tack.saddle.racing").Speed / plain.Speed, 1.05f, 1.09f); Assert.True(Fly("tack.saddle.war").Hit > plain.Hit * 1.04f, $"{Fly("tack.saddle.war").Hit} against {plain.Hit}");
    }

    [Fact] public void WildOwlsComeAtNightAndStayWhileSomeoneCourtsThem()
    {
        static int Owls(SimWorld w) => w.Context.Actors.Count(a => a is Mount { Wild: not null });
        var w = new SimWorld(7); w.Sky.Start = 0.5; w.AddWildFromData(); var h = w.AddHero(HeroClass.Warden, 9, w.OnGround(FlightField.RoostX, FlightField.RoostZ + 60)); Run(w, h, 2.1f); Assert.Equal(0, Owls(w)); Assert.Equal(5, w.Context.Actors.Count(a => a is Forage));
        w.Sky.Start = 0.9; Run(w, h, 2.1f); Assert.Equal(2, Owls(w)); var courted = w.Context.Actors.OfType<Mount>().First(); courted.Wild!.Suitor = h;
        w.Sky.Start = 1.5; Run(w, h, 2.1f); Assert.Same(courted, w.Context.Actors.OfType<Mount>().Single()); courted.Wild.Suitor = null; Run(w, h, 2.1f); Assert.Equal(0, Owls(w)); w.Sky.Start = 1.9; Run(w, h, 2.1f); Assert.Equal(2, Owls(w));
    }

    [Fact] public void ALooseOwlLandsBesideAFoeAndBites()
    {
        var (w, h, m) = Saddled(); h.Companion = m; w.AddEnemy("enemy.snapper_bruiser", 9, w.OnGround(h.Feet.X, h.Feet.Z - 8), 1); Climb(w, h, m, 2); int bites = 0; bool landed = false;
        Run(w, h, 0.05f, default, Buttons.Skill2); for (int i = 0; i < 80; i++) { Run(w, h, 0.1f, default, 0, e => { if (e is DamageDealt { Source: DamageSource.Mount }) bites++; }); landed |= m.Grounded; }
        Assert.True(landed, "it hovered"); Assert.True(bites >= 2, $"{bites} bites");
    }

    [Fact] public void TheScriptedPlayerBeatsAPackWithTalonDrop()
    {
        int won = 0, drops = 0;
        for (uint s = 1; s <= 6; s++)
        {
            var (w, h, m) = Saddled(); w.AddPack(h.Feet.X, h.Feet.Z - 40, 8, "enemy.snapper", "enemy.snapper", "enemy.snapper"); h.Companion = m; var bot = new FieldBot(w, h, 0.8f, s);
            for (int i = 0; i < 60 * 60 && w.Context.Actors.Any(a => a is Enemy { Alive: true }); i++) { h.Input = bot.Next(); w.Step(); drops += w.Events.Count(e => e is DropBegan); }
            if (h.Alive && !w.Context.Actors.Any(a => a is Enemy { Alive: true })) won++;
        }
        Assert.True(won >= 5, $"won {won} of 6"); Assert.True(drops >= 6, $"{drops} drops");
    }

    [Fact] public void RandomButtonsOverFernreachNeverBreakTheRules()
    {
        Parallel.For(0, 12, s =>
        {
            var (w, h, m) = Saddled(-900 + s * 25, 500 + s * 30, (uint)s); var r = new SimRandom((ulong)s + 5); for (int i = 0; i < 4; i++) w.AddEnemy("enemy.snapper", 9, w.OnGround(h.Feet.X + i * 6 - 9, h.Feet.Z - 12), 1);
            for (int i = 0; i < 60 * 45; i++)
            {
                if (i % 12 == 0) h.Input = new(0, (Buttons)(r.NextULong() & 0x3FFF & r.NextULong()), new(r.NextFloat() * 2 - 1, r.NextFloat() * 2 - 1), r.NextFloat() * 6, 0); w.Step();
                Assert.InRange(m.Wingbeats, 0, 5); Assert.InRange(m.Meter, -0.001f, 1); Assert.Equal(h.Riding is not null, m.Rider is not null); if (m.Rider is not null && !m.Charging) Assert.True(m.Velocity.Y > -33);
                Assert.True(float.IsFinite(h.Feet.Length()) && !w.Terrain.Overlaps(h.Riding is null ? h.Feet : m.Feet, 0.3f, 1.2f), $"seed {s} tick {i}: stuck at {h.Feet}");
            }
        });
    }
}
