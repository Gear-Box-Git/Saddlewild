using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>Riding behind a friend. The passenger fights as from any saddle but does not steer. Either may leave at any time; if the driver goes, the mount follows its owner with the passenger still aboard.
/// Host only: a joined player is told where they sit.</summary>
public sealed class SecondSeat : ISimSystem
{
    public const float Reach = 2.8f;

    public void Step(SimContext ctx)
    {
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Hero h) continue;
            if (h.Seat == 1 && (h.Riding is not { } on || on.Passenger != h || !ctx.Actors.Contains(on))) SetDown(ctx, h);       // whatever became of it, nobody is left sitting on nothing
            if (h.Interact && Near(ctx, h) is { } m) { h.Interact = false; Board(ctx, m, h); }
        }
    }

    /// <summary>A friend's mount with room behind the saddle, close enough to climb on.</summary>
    public static Mount? Near(SimContext ctx, Hero h)
    {
        if (h is not { Alive: true, Riding: null, Leaping: false, StaggerLeft: <= 0 }) return null;
        Mount? best = null; float near = Reach;
        foreach (var a in ctx.Actors)
            if (a is Mount { Kind.Seats: > 1, Passenger: null, Wild: null, State: not MountState.Retreated } m && m.Owner is { } o && o != h && MathF.Abs(m.Feet.Y - h.Feet.Y) < 2.4f && Angles.Flat(m.Feet - h.Feet).Length() is var gap && gap < near) { near = gap; best = m; }
        return best;
    }

    public static void Board(SimContext ctx, Mount m, Hero h)
    {
        m.Passenger = h; h.Riding = m; h.Seat = 1; h.Action = default; h.Buffered = 0; h.WantsMount = h.RushLeft = h.DodgeLeft = 0; h.JumpHeld = false; h.Feet = m.Feet; h.Velocity = m.Velocity;
        ctx.Events.Add(new MountedUp(ctx.Tick, h.Id, m.Id, false));
    }

    /// <summary>Out of either saddle, wherever the hero is. The caller puts them somewhere.</summary>
    public static void GetOff(Hero h)
    {
        if (h.Riding is { } m) { if (m.Passenger == h) m.Passenger = null; if (m.Rider == h) { m.Rider = null; m.State = MountState.Following; m.ChargeLeft = m.ChargeWindup = m.ShellFor = 0; m.DropMark = Core.EntityId.None; m.Doing = MountDoing.None; } }
        h.Riding = null; h.Seat = 0;
    }

    /// <summary>Off, and onto the ground or into the water beside the mount.</summary>
    public static void SetDown(SimContext ctx, Hero h)
    {
        var m = h.Riding; bool right = h.Seat == 0; GetOff(h); if (m is null) return;
        var side = Angles.Forward(m.Yaw + (right ? MathF.PI / 2 : -MathF.PI / 2)); h.Feet = ctx.World.Move(m.Feet, h.HalfWidth, h.Height, side * (m.HalfWidth + 0.65f), 1.05f).Feet; h.Velocity = Vector3.Zero; h.Action = default;
    }
}
