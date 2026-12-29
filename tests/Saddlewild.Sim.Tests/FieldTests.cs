using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit;

public class TerrainTests
{
    [Fact] public void NeighbouringChunksAgreeOnTheirSharedBorder()
    {
        var g = new FieldGenerator(); const int P = FieldGenerator.Border; var a = new byte[P * P * P]; var b = new byte[P * P * P];
        for (int cx = -9; cx < 9; cx++) for (int cz = -6; cz < 6; cz++) for (int cy = 0; cy < 2; cy++)
        {
            g.FillChunk(7, new(cx, cy, cz), a); g.FillChunk(7, new(cx + 1, cy, cz), b);
            for (int y = 0; y < P; y++) for (int z = 0; z < P; z++) { Assert.Equal(a[P - 1 + z * P + y * P * P], b[1 + z * P + y * P * P]); Assert.Equal(a[P - 2 + z * P + y * P * P], b[z * P + y * P * P]); }
        }
    }

    [Fact] public void MeshCoversEveryVisibleFaceOnce()
    {
        var g = new FieldGenerator(); const int P = FieldGenerator.Border; var c = new byte[P * P * P]; g.FillChunk(7, new(-3, 0, -2), c);
        int faces = 0; int[] step = [1, P, P * P];
        for (int y = 1; y <= 32; y++) for (int z = 1; z <= 32; z++) for (int x = 1; x <= 32; x++)
        {
            int i = x + z * P + y * P * P; if (c[i] == 0) continue;
            foreach (int s in step) foreach (int n in new[] { i - s, i + s }) if (!Cubes.IsSolid(c[n]) && c[n] != c[i]) faces++;
        }
        var m = new ChunkMesher(); m.Build(c); float area = 0;
        for (int q = 0; q < m.VertexCount; q += 4)
        {
            Vector3 V(int k) => new(m.Positions[(q + k) * 3], m.Positions[(q + k) * 3 + 1], m.Positions[(q + k) * 3 + 2]);
            area += Vector3.Cross(V(1) - V(0), V(3) - V(0)).Length();
            // clockwise from outside: the right-handed normal points inwards
            int t = q / 4 * 6; Vector3 A = At(m, m.Indices[t]), B = At(m, m.Indices[t + 1]), C = At(m, m.Indices[t + 2]);
            var n = Vector3.Cross(B - A, C - A); int f = m.Faces[q]; float axis = f / 2 == 0 ? n.X : f / 2 == 1 ? n.Y : n.Z;
            Assert.True(f % 2 == 1 ? axis < 0 : axis > 0);
        }
        Assert.Equal(faces, area / 0.25f, 1);
        static Vector3 At(ChunkMesher m, int i) => new(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]);
    }

    [Fact] public void NothingEverEndsInsideTheGround()
    {
        var w = new VoxelWorld(new FieldGenerator(), 7, 10); var r = new SimRandom(5);
        for (int run = 0; run < 60; run++)
        {
            var p = new Vector3(r.NextFloat() * 300 - 150, 0, r.NextFloat() * 300 - 150); p.Y = w.GroundAt(p.X, p.Z); if (w.Overlaps(p, 0.55f, 2.3f)) continue;
            for (int i = 0; i < 200; i++)
            {
                var d = new Vector3(r.NextFloat() - 0.5f, r.NextFloat() - 0.7f, r.NextFloat() - 0.5f) * 1.6f; p = w.Move(p, 0.55f, 2.3f, d, 1.05f).Feet;
                Assert.False(w.Overlaps(p, 0.55f, 2.3f), $"inside the ground at {p} after {d}");
            }
        }
    }
    [Fact] public void RaysStopAtTheSurface()
    {
        var w = new VoxelWorld(new FieldGenerator(), 7, 10); float g = w.GroundAt(0, 0);
        Assert.True(w.Raycast(new(0.1f, g + 10, 0.1f), -Vector3.UnitY, 50, out var hit)); Assert.Equal(10, hit.Distance, 3); Assert.Equal(Vector3.UnitY, hit.Normal);
    }
}

public class ContentTests
{
    [Fact] public void EveryEnemyAttackCanBeReadInTime()
    { foreach (var e in ContentDb.Load().All<EnemyDef>()) Assert.All(e.Attacks, a => { Assert.True(a.Windup >= 0.35f, $"{e.Id} {a.Name}"); Assert.NotEmpty(a.PoseKey); Assert.NotEmpty(a.SoundKey); }); }
    [Fact] public void WardenSkillsAreDefined() { var c = ContentDb.Load(); foreach (var s in ClassSkills.Slots[HeroClass.Warden]) c.Get<ActionDef>(new(s)); }
}

public class RidingAndFightingTests
{
    static readonly Vector2 North = new(0, -1);
    static (SimWorld, Hero, Mount) Field() => FirstField.Create(packs: false);
    static void Run(SimWorld w, Hero h, float seconds, Vector2 move, Buttons held = 0, Action<ISimEvent>? see = null)
    { for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); if (see is not null) foreach (var e in w.Events) see(e); } }
    static void Tap(SimWorld w, Hero h, Buttons b, Vector2 move = default) { Run(w, h, 0.05f, move, b); Run(w, h, 0.02f, move); }
    static void Ride(SimWorld w, Hero h) { Tap(w, h, Buttons.Whistle); for (int i = 0; i < 300 && h.Riding is null; i++) Run(w, h, 0.02f, default); Assert.NotNull(h.Riding); }
    static float Pace(Actor a) => Angles.Flat(a.Velocity).Length();

    [Fact] public void OnFootReachesSixMetresASecond() { var (w, h, _) = Field(); Run(w, h, 1, North); Assert.Equal(6, Pace(h), 1); }
    [Fact] public void AttackingNeverMakesTheHeroFaster()
    { var (w, h, _) = Field(); float top = 0; for (int i = 0; i < 400; i++) { h.Input = new(0, i % 9 < 4 ? Buttons.Attack : 0, North, 0, 0); w.Step(); top = MathF.Max(top, Pace(h)); } Assert.InRange(top, 5, 17); }
    [Fact] public void EmberjackReachesThirteenMetresASecond() { var (w, h, m) = Field(); Ride(w, h); Run(w, h, 2.2f, North); Assert.Equal(13, Pace(m), 1); }

    [Theory] [InlineData(0f)] [InlineData(0.4f)] [InlineData(-0.7f)]
    public void ATreeTrunkIsBrushedPast(float off)
    {
        var w = new SimWorld(FirstField.Seed, generator: new FieldGenerator()); var h = w.AddHero(HeroClass.Warden, 9, w.OnGround(0, 4)); var m = w.AddMount("mount.emberjack", h, w.OnGround(2.6f, 3));
        MountSystem.Climb(w.Context, m, h); // a known trunk in this land stands at x -12, z 67
        m.Place(w.OnGround(-11.95f + off, 78), 0); Run(w, h, 2.2f, North); Assert.True(m.Feet.Z < 64, $"stopped at {m.Feet}");
    }

    [Fact] public void ChargeScattersAPackAndLeavesFire()
    {
        var (w, h, m) = Field(); Ride(w, h); Run(w, h, 0.8f, North); int hits = 0, fire = 0, launched = 0; var at = h.Feet;
        for (int i = -1; i <= 1; i++) w.AddEnemy("enemy.snapper", 9, w.OnGround(at.X + i * 1.1f, at.Z - 14), 1);
        Run(w, h, 0.4f, North); Run(w, h, 0.05f, North, Buttons.Dodge);
        Run(w, h, 1.2f, North, 0, e => { if (e is DamageDealt { Source: DamageSource.SaddleSkill } d) { hits++; if (w.Context.Find(d.Hit.Target) is { Velocity.Y: > 3 }) launched++; } if (e is FireLaid) fire++; });
        Assert.True(hits == 3 && launched == 3, $"{hits} hit, {launched} launched"); Assert.True(fire > 8);
    }

    [Fact] public void LeapOffHitsAndWhistleBringsTheMountBackAtARun()
    {
        var (w, h, m) = Field(); Ride(w, h); Run(w, h, 1.5f, North); var foe = w.AddEnemy("enemy.snapper", 9, w.OnGround(h.Feet.X, h.Feet.Z - 8), 1); int leap = 0; bool run = false;
        Tap(w, h, Buttons.Skill2, North); Assert.Null(h.Riding);
        Run(w, h, 1.1f, North, 0, e => { if (e is DamageDealt { Source: DamageSource.LeapOff } d) leap = d.Hit.Damage; }); Assert.True(leap > 0, "the leap missed");
        Tap(w, h, Buttons.Whistle, North); float wait = 0; while (h.Riding is null && wait < 5) { Run(w, h, 0.02f, North, 0, e => { if (e is MountedUp u) run = u.AtARun; }); wait += 0.02f; }
        Assert.InRange(wait, 0, 3f); Assert.True(run); Assert.True(Pace(m) > 5);
    }

    [Fact] public void BraceStopsAFrontalBite()
    {
        var (w, h, _) = Field(); h.Companion = null; w.Context.Actors.RemoveAll(a => a is Mount); w.AddEnemy("enemy.snapper", 9, w.OnGround(h.Feet.X, h.Feet.Z - 5), 1); int blocked = 0, hurt = 0;
        for (int i = 0; i < 60 * 12; i++) { h.Input = new(0, i % 150 < 145 ? Buttons.Skill1 : 0, default, 0, 0); w.Step(); foreach (var e in w.Events) if (e is DamageDealt d && d.Hit.Target == h.Id) { if (d.Hit.Blocked) blocked++; else hurt++; } }
        Assert.True(blocked > 0 && hurt <= blocked, $"{blocked} blocked, {hurt} hurt");
    }

    [Fact] public void DefeatReturnsToTheCampfireWithNothingLost()
    {
        var (w, h, _) = Field(); long xp = h.Xp = 123; Run(w, h, 3, North); h.Health = 0; Run(w, h, 3.2f, default);
        Assert.True(h.Alive); Assert.Equal(h.MaxHealth, h.Health); Assert.Equal(xp, h.Xp); Assert.True(Vector3.Distance(h.Feet, h.Campfire) < 1);
    }
    [Fact] public void FallingOutOfTheWorldIsRescued() { var (w, h, _) = Field(); Run(w, h, 1, default); h.Feet = new(5, -50, 5); Run(w, h, 0.2f, default); Assert.True(h.Feet.Y > 5); }
    [Fact] public void SameInputsGiveTheSameWorld()
    {
        static Vector3 Play() { var (w, h, _) = FirstField.Create(); var r = new SimRandom(3); for (int i = 0; i < 1500; i++) { if (i % 20 == 0) h.Input = new(0, (Buttons)(r.NextULong() & 511), new(r.NextFloat() * 2 - 1, r.NextFloat() * 2 - 1), 0, 0); w.Step(); } return h.Feet; }
        Assert.Equal(Play(), Play());
    }
    /// <summary>Out past the edge there is only water, for ever. The sea brings you back, on foot, swimming or on the wing.</summary>
    [Theory] [InlineData(0, -1500, 0, -1, false)] [InlineData(-1500, 200, -1, 0, false)] [InlineData(100, 1500, 0, 1, true)] [InlineData(1500, 1500, 1, 0, true)]
    public void TheSeaBringsBackWhoeverLeavesTheWorld(float x, float z, float dx, float dz, bool wing)
    {
        var (w, h, _) = FirstField.Create(packs: false); var shore = h.Feet; h.Place(new(x, w.Terrain.WaterLevel - 1, z), 0); if (wing) { w.Context.Actors.Remove(h.Companion!); h.Companion = null; var owl = w.AddMount("mount.hushwing", h, h.Feet); owl.Place(h.Feet + new Vector3(0, 30, 0), 0); MountSystem.Climb(w.Context, owl, h); }
        bool back = false; for (int i = 0; i < 60 * 90 && !back; i++) { h.Input = new(0, wing && i % 40 < 3 ? Buttons.Jump : 0, new(dx, dz), 0, 0); w.Step(); foreach (var e in w.Events) back |= e is HeroReturned; Assert.True((MathF.Abs(h.Feet.X) < 1600 || dx > 0) && MathF.Abs(h.Feet.Z) < 1600 + (dx > 0 ? 900 : 0), $"at {h.Feet}"); }
        if (dx > 0) { Assert.False(back); return; }          // that way lies the Far Reach
        Assert.True(back); Assert.True(Vector3.Distance(h.Feet, shore) < 3 && h.Riding is null, $"{h.Feet}");
    }

    [Fact] public void RandomButtonsNeverBreakTheRules()
    {
        Parallel.For(0, 24, s =>
        {
            var (w, h, m) = FirstField.Create((uint)s); var r = new SimRandom((ulong)s + 99);
            for (int i = 0; i < 60 * 60; i++)
            {
                if (i % 12 == 0) h.Input = new(0, (Buttons)(r.NextULong() & 0x3FFF & r.NextULong()), new(r.NextFloat() * 2 - 1, r.NextFloat() * 2 - 1), r.NextFloat() * 6, 0); w.Step();
                Assert.InRange(h.Health, 0, h.MaxHealth); Assert.InRange(m.Meter, -0.001f, 1); Assert.Equal(h.Riding is not null, m.Rider is not null);
                Assert.True(float.IsFinite(h.Feet.Length()) && !w.Terrain.Overlaps(h.Riding is null ? h.Feet : m.Feet, 0.3f, 1.2f), $"seed {s} tick {i}: stuck at {h.Feet}");
            }
        });
    }
}
