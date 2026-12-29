using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Mounts;

/// <summary>A Cragram has set its hooves on a cliff.</summary>
public sealed record ClimbBegan(uint Tick, EntityId Mount) : ISimEvent;
/// <param name="Why">"top", "ground", "leap", or "off" when the wall simply ends.</param>
public sealed record ClimbEnded(uint Tick, EntityId Mount, string Why) : ISimEvent;
/// <summary>Out of grip: it slides down, hooves dug in, and never falls.</summary>
public sealed record GripLost(uint Tick, EntityId Mount) : ISimEvent;

/// <summary>Walking up walls. The meter is grip: full it lasts MeterSeconds of climbing, twice that of holding still, and only level ground gives it back.</summary>
public static class Cliffs
{
    public const float Up = 5, Down = 6, Along = 4, SlideSpeed = 5, LowGrip = 0.25f, Enough = 0.3f;
    const float Dt = SimConst.Dt, Press = 3, Feel = 1.7f, Cs = SimConst.CubeSize, LeapOut = 8, LeapUp = 8.5f;

    public static bool Climbs(Mount m) => m.Doing == MountDoing.Climbing;
    /// <summary>Earth and rock. Not trees, not what people have built, and not ice: hooves find nothing to hold there.</summary>
    public static bool Holds(Cube c) => c is Cube.Meadow or Cube.Soil or Cube.Sand or Cube.Stone or Cube.Autumn or Cube.Rust or Cube.Snow or Cube.Path or Cube.Moss;

    /// <summary>Starts to climb if the rider pushes into a wall too high to step up. On the ground a tired ram gets its breath back first; in the air it always catches hold.</summary>
    public static bool TryStart(SimContext ctx, Mount m, Hero r)
    {
        var wish = new Vector3(r.Input.Move.X, 0, r.Input.Move.Y); if (wish.LengthSquared() < 0.25f || m.Grounded && m.Meter < Enough || !m.Grounded && m.Velocity.Y > 5) return false;
        var way = Vector3.Normalize(wish); if (!Blocked(ctx.World, m, way) || Outward(ctx.World, m) is not { } n || Vector3.Dot(way, -n) < 0.6f) return false;
        m.Doing = MountDoing.Climbing; m.Skidding = false; m.Speed = 0; m.YawRate = 0; ctx.Events.Add(new ClimbBegan(ctx.Tick, m.Id)); return true;
    }

    /// <summary>One tick on the wall. Pushing towards it goes up, away from it goes down, and jumping springs clear.</summary>
    public static void Step(SimContext ctx, Mount m, Hero r, float ease)
    {
        var world = ctx.World;
        if (Outward(world, m) is not { } n)
        {   // the wall has ended: above it, over the edge; below it, a drop
            if (m.Velocity.Y > 0.5f) Crest(ctx, m, m.Forward); else { Finish(ctx, m, "off"); m.Velocity = m.Forward * 2; }
            HeroSystem.MoveBody(ctx, m, Angles.Flat(m.Velocity), m.Velocity.Y, m.Tuning.Gravity, 1.15f, true, 1.05f); return;
        }
        if ((r.Buffered & Buttons.Jump) != 0) { r.Buffered = 0; r.BufferLeft = 0; Spring(ctx, m, n); ctx.Events.Add(new Jumped(ctx.Tick, m.Id)); return; }
        var wish = new Vector3(r.Input.Move.X, 0, r.Input.Move.Y); if (wish.LengthSquared() > 1) wish = Vector3.Normalize(wish);
        var side = new Vector3(-n.Z, 0, n.X); float up = -Vector3.Dot(wish, n), along = Vector3.Dot(wish, side); bool still = wish.LengthSquared() < 0.02f;
        if (up > 0) { along = MathF.Sign(along) * MathF.Max(0, MathF.Abs(along) - up * 0.6f); up = MathF.Min(1, up * 1.3f); }          // meant upwards, even when met at a slant
        if ((r.Input.Held & Buttons.Walk) != 0) { up *= 0.4f; along *= 0.4f; }
        bool had = m.Meter > 0; m.Meter = MathF.Max(0, m.Meter - Dt / m.Kind.MeterSeconds * (still ? 0.5f : 1) / ease);
        if (m.Meter <= LowGrip && !m.WarnedLow) { m.WarnedLow = true; ctx.Events.Add(new MountMeterLow(ctx.Tick, m.Id, m.Meter * m.Kind.MeterSeconds * ease)); }
        if (had && m.Meter <= 0) ctx.Events.Add(new GripLost(ctx.Tick, m.Id));
        bool slides = m.Meter <= 0;
        // Climbing eases in and out, but answers within a tenth of a second.
        var want = slides ? side * (along * 1.5f) + new Vector3(0, -SlideSpeed, 0) : side * (along * Along) + new Vector3(0, up * (up > 0 ? Up : Down), 0);
        var now = side * Vector3.Dot(m.Velocity, side) + new Vector3(0, m.Velocity.Y, 0); var go = Angles.Approach(now, want, 45 * Dt);

        var push = -n * Press; bool rise = go.Y > 0, roof = rise && Over(world, m, m.Feet, go.Y * Dt + 0.02f);
        if (roof) { push = Free(world, m, m.Feet + n * 0.6f + new Vector3(0, 0.1f, 0)) ? n * 4 : Vector3.Zero; go.Y = 0; }      // round the lip of an overhang
        else if (rise && Over(world, m, world.Move(m.Feet, m.HalfWidth, m.Height, push * Dt, 0).Feet, go.Y * Dt + 0.02f)) push = Vector3.Zero;
        var move = world.Move(m.Feet, m.HalfWidth, m.Height, (go + push) * Dt, 0); m.Feet = move.Feet; m.Velocity = go; m.InWater = false;
        m.Yaw = Angles.Towards(m.Yaw, Angles.Of(-n), 9 * Dt); m.Speed = 0; m.YawRate = 0;
        if (move.Grounded && (go.Y < 0 || !roof)) { m.Grounded = true; m.Velocity = Vector3.Zero; Finish(ctx, m, go.Y < 0 ? "ground" : "top"); return; }
        m.Grounded = false;
        if (go.Y > 0.5f && !Footing(world, m, -n)) Crest(ctx, m, -n);
    }

    /// <summary>Over the edge with a hop, keeping the pace.</summary>
    static void Crest(SimContext ctx, Mount m, Vector3 way) { m.Yaw = Angles.Of(way); m.Velocity = way * 6 + new Vector3(0, 3.6f, 0); m.Speed = 6; Finish(ctx, m, "top"); }

    /// <summary>Lets go of the wall, away from it. </summary>
    public static void Spring(SimContext ctx, Mount m, Vector3 outward)
    {
        m.Yaw = Angles.Of(outward); m.Velocity = outward * LeapOut + new Vector3(0, LeapUp, 0); m.Speed = LeapOut; m.Grounded = false; Finish(ctx, m, "leap");
        HeroSystem.MoveBody(ctx, m, Angles.Flat(m.Velocity), m.Velocity.Y, m.Tuning.Gravity, 1.15f, true, 0);
    }
    public static void Finish(SimContext ctx, Mount m, string why) { if (!Climbs(m)) return; m.Doing = MountDoing.None; ctx.Events.Add(new ClimbEnded(ctx.Tick, m.Id, why)); }

    // ---- feeling for the wall ----

    static int Cell(float v) => (int)MathF.Floor(v / Cs);
    static bool Solid(IVoxelWorld w, float x, float y, float z) => Holds(w.At(Cell(x), Cell(y), Cell(z)));

    /// <summary>Something too high to step up stands right in front of the chest or a shoulder. A wall that runs slantwise meets a shoulder first.</summary>
    static bool Blocked(IVoxelWorld w, Mount m, Vector3 way)
    {
        float reach = m.HalfWidth + 0.3f, k = reach / MathF.Max(MathF.Abs(way.X), MathF.Abs(way.Z)), feet = m.Feet.Y; var side = new Vector3(-way.Z, 0, way.X) * (m.HalfWidth - 0.05f);
        for (int s = -1; s <= 1; s++) { var at = m.Feet + way * k + side * s; if (Solid(w, at.X, feet + 0.8f, at.Z) && Solid(w, at.X, feet + 1.3f, at.Z)) return true; }
        return false;
    }

    /// <summary>Which way the cliff faces, from the cubes within reach, so that a wall running slantwise through the cubes still feels like one wall. Null when there is nothing to hold.</summary>
    public static Vector3? Outward(IVoxelWorld w, Mount m)
    {
        var sum = Vector3.Zero; float cx = m.Feet.X, cz = m.Feet.Z; int x0 = Cell(cx - Feel), x1 = Cell(cx + Feel), z0 = Cell(cz - Feel), z1 = Cell(cz + Feel), y0 = Cell(m.Feet.Y + 0.02f);
        for (int y = y0; y <= y0 + 3; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
        {
            float dx = cx - (x + 0.5f) * Cs, dz = cz - (z + 0.5f) * Cs, d2 = dx * dx + dz * dz; if (d2 > Feel * Feel || d2 < 0.01f || !Holds(w.At(x, y, z))) continue;
            sum += new Vector3(dx, 0, dz) / (d2 * d2);
        }
        // In a cleft the sides cancel out; then keep facing the way it was going.
        float l = sum.Length(); if (l < 1e-4f) return null; var n = sum / l; var back = -m.Forward; return Climbs(m) && l < 0.8f && Vector3.Dot(n, back) < 0.3f ? back : n;
    }

    /// <summary>There is still wall in front of the hooves.</summary>
    static bool Footing(IVoxelWorld w, Mount m, Vector3 way)
    {
        var side = new Vector3(-way.Z, 0, way.X); float feet = m.Feet.Y;
        for (int s = -1; s <= 1; s++) for (float d = m.HalfWidth + 0.2f; d <= Feel; d += 0.3f) { var at = m.Feet + side * (s * 0.4f) + way * d; if (Solid(w, at.X, feet + 0.02f, at.Z) || Solid(w, at.X, feet + 0.5f, at.Z)) return true; }
        return false;
    }
    static bool Free(IVoxelWorld w, Mount m, Vector3 at) { var r = w.Move(at, m.HalfWidth, m.Height, new(0, 0.001f, 0), 0); return !r.HitCeiling; }
    static bool Over(IVoxelWorld w, Mount m, Vector3 at, float up) => w.Move(at, m.HalfWidth, m.Height, new(0, up, 0), 0).HitCeiling;
}
