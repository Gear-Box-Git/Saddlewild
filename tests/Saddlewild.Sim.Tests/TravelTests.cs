using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core; using Saddlewild.Sim.World;
using Xunit;

/// <summary>Climbing, gliding, swimming and foraging on foot, and what their ranks change.</summary>
public class TravelTests
{
    static readonly Vector2 North = new(0, -1);
    /// <summary>Flat stone at 30 m, a wall three metres north, and deep water to the east.</summary>
    sealed class Yard(float high, bool steps = false) : IWorldGenerator
    {
        const int Ground = 60; int Top(int x, int z) => x >= 100 ? 0 : steps && z <= -6 ? Ground + Math.Min(24, (-z - 6) / 2 * 4 + 4) : z is <= -6 and > -14 ? Ground + (int)(high * 2) : Ground;
        public void FillChunk(uint seed, ChunkPos p, Span<byte> cubes)
        { const int P = SimConst.ChunkCubes + 2; for (int y = 0; y < P; y++) for (int z = 0; z < P; z++) for (int x = 0; x < P; x++) cubes[x + z * P + y * P * P] = (byte)(p.Y * 32 + y - 1 <= Top(p.X * 32 + x - 1, p.Z * 32 + z - 1) ? Cube.Stone : Cube.Air); }
        public int SurfaceCube(uint seed, int x, int z) => Top(x, z);
    }
    static (SimWorld W, Hero H) Field(string? skill = null, float wall = 0, bool steps = false)
    {
        var w = new SimWorld(1, null, new Yard(wall, steps)); var h = w.AddHero(HeroClass.Warden, 20, w.OnGround(0, 0)); h.Skills!.Respec(); if (skill is not null) for (int i = 0; i < 5; i++) Assert.Null(h.Skills.Raise(new(skill), 20)); Go(w, h, 0.2f); return (w, h);
    }
    static List<ISimEvent> Go(SimWorld w, Hero h, float seconds, Vector2 move = default, Buttons held = 0, Func<bool>? until = null)
    { var seen = new List<ISimEvent>(); for (int i = 0; i < seconds * 60 && until?.Invoke() != true; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); seen.AddRange(w.Events); } return seen; }
    static void Jump(SimWorld w, Hero h) { Go(w, h, 0.7f, North); Go(w, h, 1, North, Buttons.Jump, () => h.Climbing); Go(w, h, 0.02f, North); }

    [Fact] public void ClimbsAWallAndStandsOnTop()
    {
        var (w, h) = Field(null, 6); float top = 36.5f; Jump(w, h); Go(w, h, 1, North, 0, () => h.Climbing); Assert.True(h.Climbing); Go(w, h, 5, North, 0, () => !h.Climbing); Go(w, h, 0.3f, North);
        Assert.InRange(h.Feet.Y, top - 0.05f, top + 0.6f); Assert.False(w.Terrain.Overlaps(h.Feet, h.HalfWidth, h.Height));
    }
    [Fact] public void ArmsGiveOutUnlessPractised()
    {
        (float, bool) Try(string? skill) { var (w, h) = Field(skill, 13); float top = 43.5f; Jump(w, h); Go(w, h, 1, North, 0, () => h.Climbing); var seen = Go(w, h, 12, North, 0, () => !h.Climbing); return (top - h.Feet.Y, seen.Any(e => e is Refused)); }
        var (left, tired) = Try(null); Assert.True(left > 1 && tired); var (left5, _) = Try("adventure.climbing"); Assert.True(left5 < 0.6f, $"{left5} m short with five ranks");
    }
    /// <summary>Hillsides here are rows of ledges a metre deep and two high.</summary>
    [Fact] public void OneJumpStartsAClimbUpAWholeRowOfLedges()
    { var (w, h) = Field("adventure.climbing", 0, true); Jump(w, h); Go(w, h, 14, North, 0, () => h.Feet.Y > 42); Assert.True(h.Feet.Y > 42, $"stopped at {h.Feet.Y - 30.5f} m of 12"); }
    [Fact] public void ArmsRestOnTheGroundAndNotInTheAir()
    { var (w, h) = Field(); h.Arms = 0.1f; h.Place(h.Feet + new Vector3(0, 12, 0), 0); h.Grounded = false; Go(w, h, 0.5f); Assert.Equal(0.1f, h.Arms, 3); Go(w, h, 3.5f); Assert.Equal(1, h.Arms); }
    [Fact] public void LettingGoAndJumpingAwayBothLeaveTheWall()
    {
        foreach (var b in new[] { Buttons.Dodge, Buttons.Jump })
        {
            var (w, h) = Field(null, 8); Jump(w, h); Go(w, h, 1, North, 0, () => h.Climbing); Go(w, h, 1, North); Assert.True(h.Climbing); float z = h.Feet.Z; Go(w, h, 0.05f, default, b); Assert.False(h.Climbing); Go(w, h, 0.4f); Assert.False(h.Climbing);
            if (b == Buttons.Jump) Assert.True(h.Feet.Z > z + 0.6f);
        }
    }
    [Fact] public void AStepIsNotClimbedAndABlowKnocksAClimberOff()
    {
        var (w, h) = Field(null, 1); Go(w, h, 1.5f, North, Buttons.Jump); Assert.Equal(1, h.Arms);
        (w, h) = Field(null, 8); Jump(w, h); Go(w, h, 1, North, 0, () => h.Climbing); Assert.True(h.Climbing); h.StaggerLeft = 0.3f; Go(w, h, 0.05f); Assert.False(h.Climbing);
    }

    static float Drift(string? skill, int level = 20)
    {
        var (w, h) = Field(skill); h.Level = level; h.Place(h.Feet + new Vector3(0, 20, 0), 0); h.Grounded = false; var from = h.Feet; Go(w, h, 0.3f, North); Go(w, h, 0.05f, North, Buttons.Jump); Go(w, h, 30, North, 0, () => h.Grounded || h.InWater); return Angles.Flat(h.Feet - from).Length();
    }
    [Fact] public void TheGliderCarriesFurtherWithRanksAndComesAtFive()
    { float none = Drift(null, 4), plain = Drift(null, 5), best = Drift("adventure.gliding"); Assert.True(plain > none * 2.5f, $"{none} without, {plain} with"); Assert.True(best > plain * 1.25f, $"{plain} then {best}"); }
    [Fact] public void TheGliderFoldsOnJumpAndStrikesAndNeverOpensInAHop()
    {
        foreach (var b in new[] { Buttons.Jump, Buttons.Attack })
        { var (w, h) = Field(); h.Place(h.Feet + new Vector3(0, 20, 0), 0); h.Grounded = false; Go(w, h, 0.3f); Go(w, h, 0.05f, North, Buttons.Jump); Assert.True(h.Gliding); Go(w, h, 0.1f, North); Go(w, h, 0.05f, North, b); Assert.False(h.Gliding); }
        var (w2, h2) = Field(); Go(w2, h2, 0.05f, default, Buttons.Jump); Go(w2, h2, 0.2f); Go(w2, h2, 0.05f, default, Buttons.Jump); Assert.False(h2.Gliding);
    }
    [Fact] public void SwimmingRanksMakeSwimmersFaster()
    {
        float Far(string? skill) { var (w, h) = Field(skill); h.Place(new(80, w.Terrain.WaterLevel - 1, 0), 0); Go(w, h, 1); Assert.True(h.InWater); float z0 = h.Feet.Z; Go(w, h, 2, North); return z0 - h.Feet.Z; }
        float slow = Far(null), fast = Far("adventure.swimming"); Assert.InRange(fast / slow, 1.45f, 1.75f);
    }
    [Fact] public void ForagingFindsMore()
    {
        int Found(string? skill) { var (w, h) = Field(skill); int n = 0; for (int i = 0; i < 40; i++) { w.AddForage("forage.ember_pepper", h.Feet.X, h.Feet.Z - 1); n += Go(w, h, 0.1f, default, Buttons.Interact).Concat(Go(w, h, 0.1f)).OfType<Saddlewild.Sim.Mounts.Foraged>().Sum(f => f.Count); } return n; }
        int plain = Found(null), keen = Found("adventure.foraging"); Assert.True(plain > 0); Assert.InRange(keen - plain, 20, 39);
    }
}
