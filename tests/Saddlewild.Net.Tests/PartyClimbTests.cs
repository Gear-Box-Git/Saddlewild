using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.World;
using Xunit;

public class PartyClimbTests
{
    /// <summary>A joined player rides a Cragram up a sheer 14 m wall over a poor line. They see themselves climb without being pulled about, reach the top when the host says so, and a friend sees the ram on the wall.</summary>
    [Fact] public void ClimbingAt150Ms()
    {
        var land = new Cliff(); using var p = new Party(2, 150, 20, 0.03f, build: s => new SimWorld(s, generator: land), world: new SimWorld(7, generator: land)) { Script = _ => default }; p.Run(2);
        var c = p.Clients[0]; var h = p.OnHost(c); var old = h.Companion; h.Stable.Clear(); if (old is not null) { p.World.Context.Actors.Remove(old); h.Companion = null; }
        h.Place(p.World.OnGround(0, 12), 0); var m = p.World.AddMount("mount.cragram", h, h.Feet); MountSystem.TakeUp(p.World.Context, m, h); p.Run(1.5f); Assert.Equal(MountKind.Cragram, c.Me!.Riding?.Kind.Kind);
        float most = 0; int began = 0, tops = 0, seen = 0; var last = c.Me.Feet; float grip = 1;
        p.After = k =>
        {
            if (k != c) { if (k.World!.Context.Actors.OfType<Mount>().Any(x => x.Owner?.Id == h.Id && x.Doing == MountDoing.Climbing)) seen++; return; }
            most = MathF.Max(most, Vector3.Distance(last, k.Me!.Feet)); last = k.Me.Feet; if (k.Me.Riding is { } r) grip = MathF.Min(grip, r.Meter); foreach (var e in k.World!.Events) { if (e is ClimbBegan) began++; if (e is ClimbEnded { Why: "top" }) tops++; }
        };
        p.Script = k => k == c ? new(0, 0, new(0, -1), 0, 0) : default; p.Run(8);
        Assert.True(c.Me.Feet.Y > Cliff.Floor + Cliff.High - 0.1f, $"at {c.Me.Feet}, host {h.Feet}"); Assert.Equal(1, began); Assert.Equal(1, tops); Assert.True(seen > 60, $"a friend saw {seen} ticks of it");
        Assert.True(most < 0.6f, $"moved {most} m in one tick"); Assert.InRange(grip, 0.5f, 0.9f); Assert.Equal(h.Riding!.Id, c.Me.Riding!.Id);
    }

    sealed class Cliff : IWorldGenerator
    {
        public const float Floor = 20, High = 14; const int P = SimConst.ChunkCubes + 2;
        public int SurfaceCube(uint seed, int x, int z) => (int)((z < 0 ? Floor + High : Floor) * 2) - 1;
        public void FillChunk(uint seed, ChunkPos pos, Span<byte> cubes)
        {
            for (int y = 0; y < P; y++) for (int z = 0; z < P; z++) for (int x = 0; x < P; x++) cubes[(y * P + z) * P + x] = (byte)(pos.Y * 32 + y - 1 <= SurfaceCube(seed, 0, pos.Z * 32 + z - 1) ? Cube.Stone : Cube.Air);
        }
    }
}
