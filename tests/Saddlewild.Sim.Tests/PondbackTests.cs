using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Xunit;
namespace Saddlewild.Sim.Tests;

public class PondbackTests
{
    const float Level = -0.19f;
    /// <summary>In the saddle, afloat over deep water.</summary>
    static (SimWorld W, Hero H, Mount M) AtSea()
    {
        var (w, h, m) = ShoreField.Create(packs: false); MountSystem.Climb(w.Context, m, h); m.Feet = new(560, w.Terrain.WaterLevel - 0.55f, 575); m.Grounded = false; m.Velocity = default; Run(w, h, 0.5f); Assert.True(m.InWater); return (w, h, m);
    }
    static List<ISimEvent> Run(SimWorld w, Hero h, float seconds, Buttons held = 0, Vector2 move = default, float yaw = 0, float pitch = Level, Action? each = null)
    { var seen = new List<ISimEvent>(); for (int i = 0; i < MathF.Round(seconds * 60); i++) { h.Input = new(w.Context.Tick, held, move, yaw, pitch); w.Step(); seen.AddRange(w.Events); each?.Invoke(); } return seen; }
    static Hero Friend(SimWorld w, Vector3 at) { var f = w.AddHero(HeroClass.Fletcher, 9, at); f.Name = "Mara"; return f; }

    [Fact] public void ItIsSlowOnLandAndQuickInTheWater()
    {
        var (w, h, m) = ShoreField.Create(packs: false); MountSystem.Climb(w.Context, m, h); m.Place(w.OnGround(560, 480), 0); Run(w, h, 2, 0, new(0, -1)); Assert.InRange(Angles.Flat(m.Velocity).Length(), 6, 7.1f);
        (w, h, m) = AtSea(); Run(w, h, 3, 0, new(0, 1), MathF.PI); Assert.InRange(Angles.Flat(m.Velocity).Length(), 10, 11.1f); Assert.InRange(m.Feet.Y, w.Terrain.WaterLevel - 0.75f, w.Terrain.WaterLevel - 0.4f);
    }

    [Fact] public void ItDivesSteersByLookingAndComesUpWhenAsked()
    {
        var (w, h, m) = AtSea(); float top = m.Feet.Y; var seen = Run(w, h, 0.05f, Buttons.Jump); seen.AddRange(Run(w, h, 1)); Assert.Contains(seen, e => e is Dived); Assert.Equal(MountDoing.Diving, m.Doing); Assert.InRange(top - m.Feet.Y, 1.8f, 3.2f);
        float at = m.Feet.Y; Run(w, h, 1); Assert.InRange(m.Feet.Y, at - 0.2f, at + 0.2f);                       // it hangs where it is
        Run(w, h, 0.6f, 0, new(0, 1), MathF.PI, -0.9f); Assert.True(m.Feet.Y < at - 0.8f); at = m.Feet.Y; Run(w, h, 1, 0, new(0, 1), MathF.PI); Assert.InRange(m.Feet.Y, at - 1.1f, at + 0.6f);
        seen = Run(w, h, 2.5f, Buttons.Jump); Assert.Contains(seen, e => e is Surfaced); Run(w, h, 0.5f); Assert.Equal(MountDoing.None, m.Doing); Assert.InRange(m.Feet.Y, top - 0.1f, top + 0.1f);
    }

    [Fact] public void HoldingTheDiveButtonDoesNotUndoTheDive()
    { var (w, h, m) = AtSea(); float top = m.Feet.Y; Run(w, h, 1.2f, Buttons.Jump); Assert.True(m.Feet.Y < top - 1.8f); }

    [Fact] public void SwimmingUpFastLeapsOutOfTheWater()
    {
        var (w, h, m) = AtSea(); Run(w, h, 0.05f, Buttons.Jump); Run(w, h, 0.8f, 0, new(0, 1), MathF.PI, -0.5f); float most = 0; var seen = Run(w, h, 2, 0, new(0, 1), MathF.PI, 0.6f, () => most = MathF.Max(most, m.Feet.Y));
        Assert.Contains(seen, e => e is Surfaced { Leapt: true }); Assert.True(most > w.Terrain.WaterLevel + 0.3f, $"rose to {most - w.Terrain.WaterLevel} m");
    }

    [Fact] public void ItWarnsBeforeItsBreathRunsOutAndThenFloatsUp()
    {
        var (w, h, m) = AtSea(); Run(w, h, 0.05f, Buttons.Jump); float low = -1, empty = -1, t = 0; int health = h.Health;
        Run(w, h, 26, each: () => { t += 1 / 60f; if (low < 0 && w.Events.Any(e => e is MountMeterLow)) low = t; if (empty < 0 && m.Meter <= 0) empty = t; });
        Assert.InRange(low, 14, 16); Assert.InRange(empty, 19, 21); Assert.Equal(MountDoing.None, m.Doing); Assert.InRange(m.Feet.Y, w.Terrain.WaterLevel - 0.7f, w.Terrain.WaterLevel - 0.4f); Assert.Equal(health, h.Health); Assert.True(m.Meter > 0.4f);
    }

    [Fact] public void LettingGoUnderWaterFloatsTheRiderUp()
    {
        var (w, h, m) = AtSea(); Run(w, h, 0.05f, Buttons.Jump); Run(w, h, 1.2f); Run(w, h, 0.05f, Buttons.Skill2); Assert.Null(h.Riding); Run(w, h, 3); Assert.True(h.InWater); Assert.False(h.Leaping); Assert.InRange(h.Feet.Y, w.Terrain.WaterLevel - 1.2f, w.Terrain.WaterLevel - 0.7f);
        Assert.InRange(m.Feet.Y, w.Terrain.WaterLevel - 0.7f, w.Terrain.WaterLevel - 0.4f); Run(w, h, 0.05f, Buttons.Whistle); Run(w, h, 4); Assert.Same(m, h.Riding);
    }

    [Fact] public void ALeapOverWaterEndsAtTheSurface()
    { var (w, h, _) = AtSea(); Run(w, h, 1, 0, new(0, 1), MathF.PI); Run(w, h, 0.05f, Buttons.Skill2); float least = 99; Run(w, h, 3, each: () => least = MathF.Min(least, h.Feet.Y)); Assert.False(h.Leaping); Assert.True(least > w.Terrain.WaterLevel - 1.6f, $"sank to {least - w.Terrain.WaterLevel}"); }

    [Fact] public void ItDoesNotDiveInTheShallows()
    {
        var (w, h, m) = ShoreField.Create(packs: false); MountSystem.Climb(w.Context, m, h); float z = ShoreField.Shore; while (w.Terrain.GroundAt(560, z) > w.Terrain.WaterLevel - 0.9f) z += 0.25f;
        m.Feet = new(560, w.Terrain.WaterLevel - 0.55f, z); m.Grounded = false; Run(w, h, 0.4f); Assert.DoesNotContain(Run(w, h, 0.05f, Buttons.Jump), e => e is Dived); Assert.NotEqual(MountDoing.Diving, m.Doing);
    }

    // ---- the wall ----

    static HitResult Strike(SimWorld w, CombatResolver c, Actor at, Vector3 way, Enemy by, float knock = 6) { at.SafeLeft = 0; return c.Resolve(w.Context, new(by.Id, at.Id, w.Context.NewHit(), w.Context.Tick, 500, DamageSource.Enemy, way, knock, 0, 0.3f)); }

    [Fact] public void TheWallStopsEverythingFromTheFrontForBothRiders()
    {
        var (w, h, m) = ShoreField.Create(packs: false); MountSystem.Climb(w.Context, m, h); m.Place(w.OnGround(560, 480), 0); var friend = Friend(w, m.Feet); SecondSeat.Board(w.Context, m, friend); var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(560, 470)); foe.MaxHealth = foe.Health = h.Health = h.MaxHealth = 99999; var c = new CombatResolver();
        Assert.Contains(Run(w, h, 0.5f, Buttons.Dodge), e => e is ShellRaised); Assert.Equal(MountDoing.Shelled, m.Doing); var from = -m.Forward; int a = h.Health, b = friend.Health;
        foreach (Actor who in new Actor[] { h, friend, m }) Assert.True(Strike(w, c, who, from, foe).Blocked); Assert.Equal(a, h.Health); Assert.Equal(b, friend.Health);
        Assert.False(Strike(w, c, h, m.Forward, foe).Blocked); Assert.True(h.Health < a);          // it covers the front, not the back
        var behind = Friend(w, m.Feet - m.Forward * 2); Assert.True(Strike(w, c, behind, from, foe).Blocked); behind.Feet = m.Feet + m.Forward * 3; Assert.False(Strike(w, c, behind, from, foe).Blocked);
        Assert.Contains(Run(w, h, 0.1f), e => e is ShellDropped); Assert.False(Strike(w, c, friend, from, foe).Blocked);
    }

    [Fact] public void RaisingTheWallShovesAndHoldingItUsesUpBreath()
    {
        var (w, h, m) = ShoreField.Create(packs: false); MountSystem.Climb(w.Context, m, h); m.Place(w.OnGround(560, 480), 0); var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(560, 477.2f)); foe.MaxHealth = foe.Health = 99999; float near = Vector3.Distance(foe.Feet, m.Feet);
        Run(w, h, 0.3f, Buttons.Dodge); Assert.True(foe.Health < 99999); Assert.True(Vector3.Distance(foe.Feet, m.Feet) > near + 0.8f); Assert.True(foe.StaggerLeft > 0);
        float t = 0, down = -1; bool warned = false; var seen = Run(w, h, 7, Buttons.Dodge, each: () => { t += 1 / 60f; warned |= down < 0 && w.Events.Any(e => e is MountMeterLow); if (down < 0 && m.Doing != MountDoing.Shelled) down = t; });
        Assert.InRange(down, 3.5f, 5.5f); Assert.True(warned); Assert.Contains(seen, e => e is Refused { Why: "out of breath" });
    }

    [Fact] public void AWallRaisedJustInTimeStaggersTheAttacker()
    {
        var (w, h, m) = ShoreField.Create(packs: false); MountSystem.Climb(w.Context, m, h); m.Place(w.OnGround(560, 480), 0); var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(560, 476.4f)); foe.MaxHealth = foe.Health = 99999;
        Run(w, h, 2f / 60, Buttons.Dodge); foe.StaggerLeft = 0; Strike(w, new(), h, -m.Forward, foe); Assert.True(foe.StaggerLeft > 1);
    }

    // ---- two in the saddle ----

    [Fact] public void AFriendClimbsOnFightsAndHopsOff()
    {
        var (w, h, m) = ShoreField.Create(packs: false); var f = Friend(w, w.OnGround(ShoreField.X + 3, ShoreField.Shore - 1)); MountSystem.Climb(w.Context, m, h); f.Input = new(0, Buttons.Interact, default, 0, 0); var seen = Run(w, h, 1f / 60);
        Assert.Same(m, f.Riding); Assert.Same(f, m.Passenger); Assert.Equal(1, f.Seat); Assert.Same(h, m.Rider); Assert.Contains(seen, e => e is MountedUp u && u.Hero == f.Id);
        f.Input = new(0, 0, new(1, 0), 0, 0); var at = m.Feet; Run(w, h, 1); Assert.InRange(Vector3.Distance(at, m.Feet), 0, 0.3f);                       // their stick does nothing
        Run(w, h, 1.6f, 0, new(0, -1)); Assert.True(Vector3.Distance(at, m.Feet) > 3); Assert.Equal(m.Feet, f.Feet);
        var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(m.Feet.X + m.Forward.X * 6, m.Feet.Z + m.Forward.Z * 6)); foe.MaxHealth = foe.Health = 99999; f.Input = new(0, Buttons.Attack, default, 0, 0); var did = Run(w, h, 1.5f); Assert.Contains(did, e => e is DamageDealt { Hit.Damage: > 0 } d && d.Hit.Attacker == f.Id);
        foe.Health = 0; f.Input = default; Run(w, h, 0.1f); f.Input = new(0, Buttons.Skill2, default, 0, 0); Run(w, h, 0.05f); Assert.Null(f.Riding); Assert.Null(m.Passenger); Assert.Equal(0, f.Seat); Assert.Same(h, m.Rider); Assert.True(f.Leaping);
    }

    [Fact] public void ThePassengerStaysWhenTheDriverLeavesAndIsSetDownWhenTheMountGoes()
    {
        var (w, h, m) = ShoreField.Create(packs: false); var f = Friend(w, w.OnGround(ShoreField.X + 2, ShoreField.Shore - 2)); MountSystem.Climb(w.Context, m, h); SecondSeat.Board(w.Context, m, f); Run(w, h, 0.05f, Buttons.Whistle); Assert.Null(h.Riding); Assert.Same(f, m.Passenger);
        Run(w, h, 3, 0, new(0, -1)); Assert.InRange(Vector3.Distance(m.Feet, h.Feet), 0, 9); Assert.Equal(m.Feet, f.Feet); var foe = w.AddEnemy("enemy.snapper", 9, m.Feet + m.Forward * 9); Strike(w, new(), m, m.Forward, foe); Assert.Equal(m.MaxHealth, m.Health); Assert.True(f.Health < f.MaxHealth); foe.Health = 0;
        Run(w, h, 0.05f, Buttons.SwapNext); Assert.Equal(MountKind.Emberjack, h.Companion!.Kind.Kind); Assert.Null(f.Riding); Assert.Equal(0, f.Seat); Run(w, h, 0.5f); Assert.True(f.Grounded); Assert.InRange(Vector3.Distance(f.Feet, h.Feet), 0, 14);
    }

    [Fact] public void AFallenPassengerLiesWhereTheyFell()
    {
        var (w, h, m) = ShoreField.Create(packs: false); var f = Friend(w, w.OnGround(ShoreField.X + 2, ShoreField.Shore - 2)); MountSystem.Climb(w.Context, m, h); SecondSeat.Board(w.Context, m, f); var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(560, 470)); f.Health = 1; f.SafeLeft = 0; Strike(w, new(), f, m.Forward, foe);
        Run(w, h, 0.05f); Assert.False(f.Alive); Assert.Null(f.Riding); Assert.Null(m.Passenger); Assert.Same(h, m.Rider);
    }

    [Fact] public void NobodyClimbsBehindOnAnEmberjack()
    { var (w, h, m) = FirstField.Create(packs: false); var f = Friend(w, w.OnGround(2, 4)); MountSystem.Climb(w.Context, m, h); f.Input = new(0, Buttons.Interact, default, 0, 0); Run(w, h, 0.1f); Assert.Null(f.Riding); }

    // ---- company in the water ----

    [Fact] public void ALooseTurtleSwimsAfterItsHeroWhileAnEmberjackCanBeSwappedForItAtSea()
    {
        var (w, h, m) = ShoreField.Create(packs: false); Run(w, h, 9, 0, new(0, 1), MathF.PI); Assert.True(h.InWater); Assert.InRange(Vector3.Distance(m.Feet, h.Feet), 0, 9); Assert.Equal(MountState.Following, m.State);
        var ember = h.Stable.First(r => r.Kind == MountKind.Emberjack); Assert.Equal("too deep for that mount", w.Stable.WhyNot(w.Context, h, ember));
        (w, h, m) = ShoreField.Create(packs: false); var turtle = h.Stable.First(r => r.Kind == MountKind.Pondback); w.Stable.ChangeTo(w.Context, h, h.Stable.First(r => r.Kind == MountKind.Emberjack)); Run(w, h, 9, 0, new(0, 1), MathF.PI); Assert.True(h.InWater);
        Run(w, h, 0.05f, Buttons.SwapNext); Assert.Equal(turtle.Id, h.Riding?.Record); Run(w, h, 1); Assert.True(h.Riding!.InWater); Assert.InRange(h.Riding.Feet.Y, w.Terrain.WaterLevel - 0.7f, w.Terrain.WaterLevel - 0.4f);
    }

    [Theory] [InlineData(7u)] [InlineData(1u)] [InlineData(99u)] public void WildOnesLiveOnTheShoreAndCanBeTamed(uint seed)
    {
        var w = new SimWorld(seed); ShoreField.Wild(w); var all = w.Context.Actors.OfType<Mount>().ToList(); Assert.Equal([0, 1, 2, 3], all.Select(m => (int)m.Breed).Order()); foreach (var one in all) { float up = w.Terrain.GroundAt(one.Feet.X, one.Feet.Z) - w.Terrain.WaterLevel; Assert.InRange(up, 0, 1.5f); Assert.True(w.Context.Actors.OfType<Forage>().Count(f => Vector3.Distance(f.Feet, one.Feet) < 25) >= 2); }
        var m = all[0]; var h = w.AddHero(HeroClass.Warden, 11, w.OnGround(m.Feet.X, m.Feet.Z - 5)); Pantry.Give(w.Context, h, m.Kind.Food, 4, default); Run(w, h, 0.5f); bool pressed = false;
        for (int i = 0; i < 60 * 60 && h.Stable.Count == 0; i++) { pressed = !pressed && !m.Wild!.Offering && m.Wild.Startled <= 0; h.Input = new(0, pressed ? Buttons.Interact : 0, default, 0, 0); w.Step(); }
        Assert.Equal(MountKind.Pondback, Assert.Single(h.Stable).Kind);
    }

    /// <summary>The whole trip with a friend aboard: out to sea, under, up with a leap, and home to a fight behind the wall.</summary>
    [Theory] [InlineData(HeroClass.Warden)] [InlineData(HeroClass.Stormhand)] public void TheScriptedRiderEnjoysTheBeach(HeroClass kind)
    {
        var (w, h, m) = ShoreField.Create(kind: kind); var bot = new ShoreBot(w, h); var seen = new HashSet<string>(); var stages = new List<string>(); int blocked = 0, tick = 0; bool rode = false;
        for (; tick < 60 * 150 && !bot.Done; tick++)
        {
            h.Input = bot.Next(); if (stages.Count == 0 || stages[^1] != bot.Doing) stages.Add(bot.Doing); w.Step(); rode |= m.Passenger is not null; foreach (var e in w.Events) { seen.Add(e is Surfaced { Leapt: true } ? "Leapt" : e.GetType().Name); if (e is ShellStruck) blocked++; }
            foreach (var a in w.Context.Actors) Assert.True(float.IsFinite(a.Feet.Length()));
        }
        Assert.True(rode, "nobody climbed on behind"); Assert.True(bot.Done, string.Join(" ", stages)); foreach (string what in new[] { "MountedUp", "Dived", "Leapt", "ShellRaised", "ShellDropped", "ShotLoosed" }) Assert.Contains(what, seen); Assert.True(blocked > 0, "nothing hit the wall");
    }

    /// <summary>The scripted fighter used to judge balance knows what the wall is for.</summary>
    [Fact] public void TheScriptedFighterRaisesTheWall()
    {
        int raised = 0;
        for (uint seed = 1; seed < 5; seed++)
        {
            var (w, h, m) = ShoreField.Create(kind: HeroClass.Warden, packs: false); MountSystem.Climb(w.Context, m, h); var bot = new FieldBot(w, h, 1, seed); int under = 0;
            w.AddPack(h.Feet.X, h.Feet.Z - 20, h.Level, "enemy.snapper", "enemy.snapper", "enemy.snapper_bruiser");
            for (int i = 0; i < 60 * 40; i++) { h.Input = bot.Next(); w.Step(); foreach (var e in w.Events) if (e is ShellRaised) raised++; if (m.Doing == MountDoing.Shelled) under++; }
            Assert.True(under < 60 * 20, "hid all day");
        }
        Assert.True(raised > 1, $"raised {raised}");
    }
}
