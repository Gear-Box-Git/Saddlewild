using System.Numerics;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Actors;

/// <summary>Getting about on foot: climbing walls until the arms tire, and the glider that comes at level 5.
/// Jump at a wall and keep the button down to take hold, so nobody catches a wall by accident in a fight. Jump again high in the air to open the glider.</summary>
public sealed partial class HeroSystem
{
    public const int GliderLevel = 5;
    const float ClimbSeconds = 4, ClimbSpeed = 2.2f, ClimbSide = 1.7f, ArmsBack = 1.5f, ArmsNeeded = 0.15f, JumpCost = 0.15f, ArmsLow = 0.25f, OnSeconds = 0.8f;
    const float GlideSpeed = 8.5f, GlideSlow = 4.5f, GlideFall = 2.4f, GlideTurn = 2.4f, GlideRoom = 2.5f;

    /// <returns>True if climbing or gliding moved the hero this tick, so walking must not.</returns>
    bool Travel(SimContext ctx, Hero h, Vector3 wish)
    {
        Tick(ref h.ClimbOn); if ((h.Grounded || h.InWater) && h.ClimbOn <= 0) h.Arms = MathF.Min(1, h.Arms + Dt / ArmsBack);
        if (h.StaggerLeft > 0 || h.RushLeft > 0 || h.DodgeLeft > 0 || h.Leaping) { h.Climbing = h.Gliding = false; return false; }
        if (h.Climbing) { Climb(ctx, h, wish); return true; }
        if (!h.Action.Running && TakeHold(ctx, h, wish)) { h.Gliding = false; return true; }
        if (h.Gliding)
        {
            const Buttons strikes = Buttons.Attack | Buttons.Skill1 | Buttons.Skill2 | Buttons.Skill3 | Buttons.Skill4;
            if (h.Grounded || h.InWater || (h.Buffered & strikes) != 0 || Take(h, Buttons.Jump) || Take(h, Buttons.Dodge)) { h.Gliding = false; return false; }
        }
        else if (h.Level < GliderLevel || h.Grounded || h.InWater || h.Coyote > 0 || h.Action.Running || h.Velocity.Y > 4 || (h.Buffered & Buttons.Jump) == 0
            || ctx.World.Raycast(h.Feet + new Vector3(0, 0.1f, 0), -Vector3.UnitY, GlideRoom, out _) || h.Feet.Y - ctx.World.WaterLevel < GlideRoom) return false;
        else { Take(h, Buttons.Jump); h.Gliding = true; h.JumpHeld = false; ctx.Events.Add(new GliderOpened(ctx.Tick, h.Id)); }
        Glide(ctx, h, wish); return true;
    }

    /// <summary>Walls are made of cubes, so they face one of four ways.</summary>
    static Vector3 Square(in Vector3 v) => MathF.Abs(v.X) > MathF.Abs(v.Z) ? new(MathF.Sign(v.X), 0, 0) : new(0, 0, v.Z < 0 ? -1 : 1);

    static bool TakeHold(SimContext ctx, Hero h, in Vector3 wish)
    {
        bool on = h.Grounded && h.ClimbOn > 0;          // still climbing: up from a ledge to the next one, however low, without another jump
        if (h.Arms < ArmsNeeded || wish.LengthSquared() < 0.25f || !h.InWater && !on && (h.Grounded || h.Velocity.Y > 2)) return false;
        var into = Square(wish); if (Vector3.Dot(Vector3.Normalize(wish), into) < 0.75f) return false;
        if (!on && !h.Gliding && (h.Input.Held & Buttons.Jump) == 0) return false;
        // It has to stand in the way at the chest as well as the feet, or a step would do.
        if (!ctx.World.Move(h.Feet, h.HalfWidth, h.Height, into * 0.2f, StepUp).HitWall || !on && !ctx.World.Move(h.Feet + new Vector3(0, 0.9f, 0), h.HalfWidth, 0.5f, into * 0.2f, 0).HitWall) return false;
        h.Feet = ctx.World.Move(h.Feet, h.HalfWidth, h.Height, into * 0.2f, 0).Feet; h.Climbing = true; h.JumpHeld = false; h.Buffered = 0; h.Yaw = Angles.Of(into); h.Velocity = Vector3.Zero; h.Grounded = h.InWater = false;
        ctx.Events.Add(new TookHold(ctx.Tick, h.Id)); return true;
    }

    void Climb(SimContext ctx, Hero h, in Vector3 wish)
    {
        var into = Square(h.Forward); h.Coyote = 0; h.ClimbOn = OnSeconds;
        if (Take(h, Buttons.Jump))
        {
            h.Climbing = false; h.Arms = MathF.Max(0, h.Arms - JumpCost); h.Yaw = Angles.Of(-into); h.Velocity = -into * 5.5f + new Vector3(0, 7.5f, 0); ctx.Events.Add(new Jumped(ctx.Tick, h.Id)); return;
        }
        if (Take(h, Buttons.Dodge)) { h.Climbing = false; h.ClimbOn = 0; h.Arms = MathF.Min(h.Arms, ArmsNeeded * 0.9f); return; }          // dropping off should not grab the same wall again
        float up = Vector3.Dot(wish, into), was = h.Arms; var side = (wish - into * up) * ClimbSide; float still = wish.LengthSquared() < 0.02f ? 0.5f : 1;
        h.Arms -= Dt * still / (ClimbSeconds * (1 + Path(h, "adventure.climbing").Time));
        if (h.Arms <= 0) { h.Arms = h.ClimbOn = 0; h.Climbing = false; h.Velocity = Vector3.Zero; ctx.Events.Add(new Refused(ctx.Tick, h.Id, "your arms gave out")); return; }
        if (was >= ArmsLow && h.Arms < ArmsLow) ctx.Events.Add(new ArmsTiring(ctx.Tick, h.Id));
        h.Velocity = side + new Vector3(0, up * ClimbSpeed, 0); var step = ctx.World.Move(h.Feet, h.HalfWidth, h.Height, h.Velocity * Dt, 0); h.Feet = step.Feet;
        if (up < 0 && (step.Grounded || h.Feet.Y < ctx.World.WaterLevel - h.Height * 0.62f)) { h.Climbing = false; h.ClimbOn = 0; h.Grounded = step.Grounded; return; }
        if (up > 0.2f && ctx.World.Move(h.Feet, h.HalfWidth, h.Height, into * 0.3f, StepUp) is { HitWall: false } over)
        {
            h.Feet = over.Feet; h.Climbing = false; h.Grounded = over.Grounded; h.Velocity = into * 3; return;          // over the top
        }
        if (!ctx.World.Move(h.Feet, h.HalfWidth, h.Height, into * 0.15f, 0).HitWall) h.Climbing = false;               // round a corner
    }

    void Glide(SimContext ctx, Hero h, in Vector3 wish)
    {
        bool steer = wish.LengthSquared() > 0.01f; bool brake = steer && Vector3.Dot(wish, h.Forward) < -0.5f;
        if (steer && !brake) h.Yaw = Angles.Towards(h.Yaw, Angles.Of(wish), GlideTurn * Dt);
        float speed = Angles.Flat(h.Velocity).Length(); speed += Math.Clamp((brake ? GlideSlow : GlideSpeed) - speed, -9 * Dt, 9 * Dt);
        float fall = -GlideFall / (1 + Path(h, "adventure.gliding").Time), vy = h.Velocity.Y; vy = vy < fall ? MathF.Min(fall, vy + 45 * Dt) : MathF.Max(fall, vy - 14 * Dt);
        MoveBody(ctx, h, h.Forward * speed, vy, 0, 1, false, 0.3f); PushOut(ctx, h); if (h.Grounded || h.InWater) h.Gliding = false;
    }
}
