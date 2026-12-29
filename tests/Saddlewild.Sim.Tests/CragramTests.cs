using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.World;
using Xunit; using Xunit.Abstractions;

public class CragramTests(ITestOutputHelper log)
{
    /// <summary>Land from a height function in metres, with cubes of its own where Extra says so.</summary>
    sealed class Shape(Func<float, float, float> height, Func<float, float, float, Cube?>? extra = null, Cube of = Cube.Stone) : IWorldGenerator
    {
        const int P = SimConst.ChunkCubes + 2;
        public int SurfaceCube(uint seed, int x, int z) => (int)MathF.Floor(height((x + .5f) / 2, (z + .5f) / 2) * 2) - 1;
        public void FillChunk(uint seed, ChunkPos pos, Span<byte> cubes)
        {
            for (int y = 0; y < P; y++) for (int z = 0; z < P; z++) for (int x = 0; x < P; x++)
            {
                int wx = pos.X * 32 + x - 1, wy = pos.Y * 32 + y - 1, wz = pos.Z * 32 + z - 1;
                cubes[x + z * P + y * P * P] = (byte)(extra?.Invoke((wx + .5f) / 2, (wy + .5f) / 2, (wz + .5f) / 2) ?? (wy <= SurfaceCube(seed, wx, wz) ? of : Cube.Air));
            }
        }
    }
    static readonly Vector2 North = new(0, -1), South = new(0, 1), East = new(1, 0), Still = default;
    const float Floor = 20;

    static (SimWorld, Hero, Mount) On(IWorldGenerator? land, float x = 0, float z = 4, uint seed = 7)
    {
        var w = new SimWorld(seed, generator: land); var h = w.AddHero(HeroClass.Warden, 14, w.OnGround(x, z)); var m = w.AddMount("mount.cragram", h, w.OnGround(x, z)); MountSystem.TakeUp(w.Context, m, h); return (w, h, m);
    }
    /// <summary>A sheer wall across the north, this high.</summary>
    static IWorldGenerator Wall(float high, Cube of = Cube.Stone) => new Shape((_, z) => z < 0 ? Floor + high : Floor, null, of);
    static void Run(SimWorld w, Hero h, float seconds, Vector2 move, Buttons held = 0, Action<ISimEvent>? see = null)
    { for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); if (see is not null) foreach (var e in w.Events) see(e); } }
    static bool Climbs(Mount m) => m.Doing == MountDoing.Climbing;

    [Fact] public void ItRunsUpACliffAndOntoTheTop()
    {
        var (w, h, m) = On(Wall(30)); string why = ""; float t = 0; while (m.Feet.Y < Floor + 29.9f && t < 15) { Run(w, h, .1f, North, 0, e => { if (e is ClimbEnded c) why = c.Why; }); t += .1f; }
        Run(w, h, .5f, North, 0, e => { if (e is ClimbEnded c) why = c.Why; });
        Assert.Equal("top", why); Assert.True(m.Grounded); Assert.True(m.Feet.Z < -1); Assert.InRange(t, 5, 8); Assert.Same(m, h.Riding);
    }

    [Fact] public void AFullGripLastsTwelveSecondsThenItSlidesDownUnhurt()
    {
        var (w, h, m) = On(Wall(200)); float t = 0, warned = 0, lost = 0; int began = 0; Run(w, h, .3f, North); int health = h.Health;
        while (lost == 0 && t < 30) { Run(w, h, 1 / 60f, North, 0, e => { if (e is ClimbBegan) began++; if (e is MountMeterLow) warned = t; if (e is GripLost) lost = t; }); t += 1 / 60f; }
        Assert.InRange(lost, 11, 12.5f); Assert.InRange(lost - warned, 2.5f, 3.5f); float high = m.Feet.Y; Assert.InRange(high, Floor + 50, Floor + 64);
        Run(w, h, 1, North); Assert.True(Climbs(m)); Assert.InRange(high - m.Feet.Y, 3.5f, 5.5f); Run(w, h, 20, Still); Assert.True(m.Grounded); Assert.Equal(health, h.Health); Assert.Equal(1, m.Meter);
    }

    [Fact] public void AnyLedgeGivesGripBack()
    {   // four cliffs of 40 m, each with a shelf 3 m deep: more than two grips in all
        var (w, h, m) = On(new Shape((_, z) => Floor + (z < -9 ? 160 : z < -6 ? 120 : z < -3 ? 80 : z < 0 ? 40 : 0))); int lost = 0;
        for (int i = 0; i < 900 && m.Feet.Y < Floor + 159; i++) { Run(w, h, .05f, North, 0, e => { if (e is GripLost) lost++; }); if (m.Grounded && m.Meter < .9f) Run(w, h, 3, Still); }
        Assert.Equal(0, lost); Assert.InRange(m.Feet.Y, Floor + 159, Floor + 161);
    }

    [Fact] public void LettingGoOfTheStickHoldsStill()
    { var (w, h, m) = On(Wall(60)); Run(w, h, 3, North); Run(w, h, .3f, Still); float y = m.Feet.Y, g = m.Meter; Run(w, h, 2, Still); Assert.Equal(y, m.Feet.Y, 2); Assert.InRange(g - m.Meter, .07f, .1f); }

    [Fact] public void ItGoesDownAndSideways()
    {
        var (w, h, m) = On(Wall(60)); Run(w, h, 4, North); float y = m.Feet.Y, x = m.Feet.X; Run(w, h, 1, East); Assert.True(Climbs(m)); Assert.InRange(m.Feet.X - x, 3, 4.5f); Assert.InRange(m.Feet.Y - y, -.5f, .8f);
        Run(w, h, 1, South); Assert.True(m.Feet.Y < y - 4); Run(w, h, 4, South); Assert.True(m.Grounded); Assert.False(Climbs(m));
    }

    [Fact] public void JumpSpringsClearAndTheOtherWallCanBeCaught()
    {   // a chimney 7 m wide
        var (w, h, m) = On(new Shape((_, z) => z is > 0 and < 7 ? Floor : Floor + 60)); Run(w, h, 3, North); float y = m.Feet.Y; Run(w, h, .05f, Still, Buttons.Jump); Assert.False(Climbs(m)); Run(w, h, 1, South); Assert.True(Climbs(m)); Assert.True(m.Feet.Z > 5); Assert.True(m.Feet.Y > y - 3);
    }

    [Fact] public void LeapingOffACliffThrowsTheRiderClear()
    { var (w, h, m) = On(Wall(40)); Run(w, h, 3, North); Run(w, h, .05f, Still, Buttons.Skill2); Assert.Null(h.Riding); Assert.True(h.Velocity.Z > 3); Run(w, h, 6, Still); Assert.False(Climbs(m)); Assert.True(m.Grounded && h.Grounded); Assert.True(h.Feet.Z > 1); }

    [Fact] public void SteppingOffWaitsForALedge()
    { var (w, h, m) = On(Wall(40)); Run(w, h, 3, North); string no = ""; Run(w, h, .05f, Still, Buttons.Whistle, e => { if (e is Refused r) no = r.Why; }); Assert.Same(m, h.Riding); Assert.Contains("ledge", no); }

    [Theory] [InlineData(Cube.Ice)] [InlineData(Cube.Wood)] [InlineData(Cube.Plank)] [InlineData(Cube.Masonry)] [InlineData(Cube.Pine)]
    public void HoovesFindNoHoldOnThese(Cube c) { var (w, h, m) = On(Wall(20, c)); Run(w, h, 3, North); Assert.False(Climbs(m)); Assert.InRange(m.Feet.Y, Floor - .1f, Floor + .1f); }

    [Fact] public void RunningAlongAWallDoesNotCatchOnIt()
    { var (w, h, m) = On(Wall(20), z: .8f); int n = 0; Run(w, h, 3, Vector2.Normalize(new(1, -.5f)), 0, e => { if (e is ClimbBegan) n++; }); Assert.Equal(0, n); Assert.True(m.Feet.X > 15); }

    [Fact] public void ALipOfRockIsClimbedRound()
    {
        var (w, h, m) = On(new Shape((_, z) => z < 0 ? Floor + 30 : Floor, (_, y, z) => z is > 0 and < .5f && y is > Floor + 14 and < Floor + 16 ? Cube.Stone : null)); Run(w, h, 9, North); Assert.True(m.Grounded, $"stuck at {m.Feet}"); Assert.InRange(m.Feet.Y, Floor + 29, Floor + 31);
    }

    [Theory] [InlineData(.3f)] [InlineData(1f)] [InlineData(3f)]
    public void ASlantingCliffIsOneWall(float slope)
    { var (w, h, m) = On(new Shape((x, z) => z < x * slope - 4 ? Floor + 30 : Floor)); var into = Vector2.Normalize(new(slope, -1)); int began = 0; Run(w, h, 10, into, 0, e => { if (e is ClimbBegan) began++; }); Assert.InRange(m.Feet.Y, Floor + 29, Floor + 31); Assert.InRange(began, 1, 2); }

    [Fact] public void HeadbuttHitsOneSpotHardAndStops()
    {
        var (w, h, m) = On(new Shape((_, _) => Floor)); var near = w.AddEnemy("enemy.snapper", 14, w.OnGround(0, -3), 1); var far = w.AddEnemy("enemy.snapper", 14, w.OnGround(0, -9), 1); int hits = 0; float speed = 0; int dealt = 0;
        Run(w, h, .05f, North, Buttons.Dodge); Run(w, h, .8f, North, 0, e => { if (e is DamageDealt { Source: DamageSource.SaddleSkill } d) { hits++; dealt = d.Hit.Damage; Assert.Equal(near.Id, d.Hit.Target); speed = near.Velocity.Length(); } if (e is ChargeEnded) Assert.InRange(m.Feet.Z, -3, 3); });
        Assert.Equal(1, hits); Assert.True(speed > 15); Assert.InRange(m.Meter, .49f, .8f); Assert.True(dealt > 0);
    }

    [Fact] public void AWildOneIsWonWithFrostMoss()
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Fletcher, 9, w.OnGround(0, 4)); w.AddWild("mount.cragram", 0, -1, 14); Pantry.Give(w.Context, h, new("food.frost_moss"), 4, default); Run(w, h, .05f, Still, Buttons.Interact); Run(w, h, 32, Still);
        Assert.Equal(MountKind.Cragram, h.Companion?.Kind.Kind); Assert.Equal(MountKind.Cragram, h.Stable[0].Kind);
    }

    /// <summary>The real cliffs, not ones made for the test: from many spots of Whitehorn, ride straight at the mountain and rest on level ground.</summary>
    [Fact] public void TheCliffsOfWhitehornCanBeClimbed()
    {
        var reach = new ReachGenerator(); var random = new SimRandom(3); int tried = 0, up = 0, stuck = 0, climbs = 0, lost = 0; float gained = 0;
        for (uint seed = 1; seed <= 3; seed++) for (int i = 0; i < 6000 && tried < 12 * seed; i++)
        {
            float x = 300 + random.NextFloat() * 800, z = -1200 + random.NextFloat() * 700; float at(float a, float b) => (reach.SurfaceCube(seed, (int)MathF.Floor(a * 2), (int)MathF.Floor(b * 2)) + 1) * .5f;
            // a drop of 9 m or more within 3 m, seen from level ground at its foot
            float a0 = random.NextFloat() * MathF.Tau; var d = new Vector2(MathF.Cos(a0), MathF.Sin(a0)); float low = at(x, z), high = at(x + d.X * 9, z + d.Y * 9); if (low < 12 || high - low < 9 || at(x + d.X * 6, z + d.Y * 6) - low > 2) continue;
            var (w, h, m) = On(reach, x, z, seed); if (!Clear(w, m, d)) continue; tried++; float best = m.Feet.Y;
            for (int s = 0; s < 40 && m.Feet.Y < high - 1; s++) { Run(w, h, .5f, d, 0, e => { if (e is ClimbBegan) climbs++; if (e is GripLost) lost++; }); best = MathF.Max(best, m.Feet.Y); }
            if (m.Feet.Y >= high - 1) { up++; gained += high - low; } else { stuck++; log.WriteLine($"seed {seed} from ({x:0},{z:0}) towards ({d.X:0.00},{d.Y:0.00}): {low:0} to {best:0} of {high:0}, now {m.Feet} {m.Doing}"); }
        }
        log.WriteLine($"{tried} cliffs, {up} climbed, {gained / Math.Max(1, up):0} m each, {climbs} climbs begun, grip lost {lost} times"); Assert.True(tried >= 30); Assert.True(up >= tried * .9f, $"{stuck} of {tried} beat it");
    }
    /// <summary>The real rams of Whitehorn are only there while someone is near, stand on open ground, and eat what grows beside them.</summary>
    [Fact] public void WildRamsLiveWhereTheMossGrows()
    {
        var w = new SimWorld(FirstField.Seed); var h = w.AddHero(HeroClass.Warden, 14, w.OnGround(0, 4)); w.AddWildFromData(); Run(w, h, 1.1f, Still); Assert.DoesNotContain(w.Context.Actors, a => a is Mount or Forage);
        foreach (var (x, z, rams) in new[] { (880f, -735f, 2), (340f, -1045f, 1) })
        {
            h.Place(w.OnGround(x, z), 0); Run(w, h, 1.1f, Still); var wild = w.Context.Actors.OfType<Mount>().ToList(); Assert.Equal(rams, wild.Count); Assert.Contains(w.Context.Actors, a => a is Forage { Kind.Food.Value: "food.frost_moss" });
            Assert.All(wild, m => { Assert.Equal(MountKind.Cragram, m.Kind.Kind); Assert.Equal(MountState.Wild, m.State); Assert.InRange(MathF.Abs(m.Feet.Y - ((VoxelWorld)w.Terrain).GroundAt(m.Feet.X, m.Feet.Z)), 0, .6f); });
            var moss = w.Context.Actors.OfType<Forage>().ToList(); Assert.All(moss, f => Assert.InRange(MathF.Abs(f.Feet.Y - w.Terrain.GroundAt(f.Feet.X, f.Feet.Z)), 0, .1f));
            log.WriteLine(string.Join("; ", w.Context.Actors.Select(a => $"{a.Def.Value} {a.Feet}")));
        }
        h.Place(w.OnGround(0, 4), 0); Run(w, h, 1.1f, Still); Assert.DoesNotContain(w.Context.Actors, a => a is Mount or Forage);
    }
    [Fact] public void NoChangingMountsOnACliff()
    {
        var (w, h, m) = On(Wall(20), 0, 3); h.Stable.Add(new(Guid.NewGuid(), MountKind.Emberjack, 0, "", 14, 0, 0, [])); Run(w, h, 2, North); Assert.True(Climbs(m)); string why = "";
        Run(w, h, .1f, Still, Buttons.SwapNext, e => { if (e is Refused r) why = r.Why; }); Assert.NotEqual("", why); Assert.Same(m, h.Riding); Assert.True(Climbs(m));
    }
    /// <summary>The balance runs play with it, so the scripted player must land Headbutts.</summary>
    [Fact] public void TheScriptedPlayerHeadbutts()
    {
        var w = new SimWorld(7, generator: new Shape((_, _) => Floor)); var h = w.AddHero(HeroClass.Warden, 14, w.OnGround(0, 4)); var m = w.AddMount("mount.cragram", h, w.OnGround(0, 4)); MountSystem.TakeUp(w.Context, m, h); w.AddPack(0, -20, 14, "enemy.snapper", "enemy.snapper", "enemy.snapper_bruiser");
        var bot = new FieldBot(w, h); int began = 0, hits = 0; for (int i = 0; i < 60 * 40; i++) { h.Input = bot.Next(); w.Step(); foreach (var e in w.Events) { if (e is ChargeBegan { Launched: true }) began++; if (e is DamageDealt { Source: DamageSource.SaddleSkill }) hits++; } }
        log.WriteLine($"{began} headbutts, {hits} hits"); Assert.True(began > 0); Assert.True(hits >= began * .5f, $"{hits} hits from {began}");
    }
    /// <summary>Not among trees: they are not cliffs, and a ram has to go round them.</summary>
    static bool Clear(SimWorld w, Mount m, Vector2 d)
    {
        for (float a = -1; a <= 9; a += .5f) for (float s = -1; s <= 1; s += .5f) for (float y = 0; y <= 2.5f; y += .5f)
            { var c = w.Terrain.At((int)MathF.Floor((m.Feet.X + d.X * a - d.Y * s) * 2), (int)MathF.Floor((m.Feet.Y + y + .1f) * 2), (int)MathF.Floor((m.Feet.Z + d.Y * a + d.X * s) * 2)); if (c != Cube.Air && !Cliffs.Holds(c)) return false; }
        return true;
    }
}
