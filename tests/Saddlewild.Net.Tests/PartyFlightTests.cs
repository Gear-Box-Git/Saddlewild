using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts;
using Xunit;

public class PartyFlightTests
{
    /// <summary>A joined player takes off, glides and dives over a poor line. Their own picture never jumps, and a friend sees the owl in the air.</summary>
    [Fact] public void FlyingAt150Ms()
    {
        using var p = new Party(2, 150, 20, 0.03f, packs: false) { Script = _ => default }; p.Run(2); var c = p.Clients[0]; var h = p.OnHost(c); h.Stable.Add(new(Guid.NewGuid(), MountKind.Hushwing, 0, "", 9, 0, 0, [])); p.Run(1);
        Buttons held = Buttons.SwapNext; var move = Vector2.Zero; p.Script = k => k == c ? new(0, held, move, 0, 0) : default; void Press(Buttons b, float wait) { held = b; p.Run(0.05f); held = 0; p.Run(wait); }
        Press(Buttons.SwapNext, 1); Press(Buttons.Whistle, 4); Assert.Equal(MountKind.Hushwing, c.Me!.Riding?.Kind.Kind); move = new(0, -1);
        float most = 0, top = 0, ground = c.Me.Feet.Y; bool glided = false, dropped = false; var last = c.Me.Feet; p.After = k =>
        {
            if (k != c) { if (k.World?.Context.Actors.OfType<Mount>().FirstOrDefault(m => m.Owner?.Id == h.Id) is { } seen) { glided |= seen.Doing == MountDoing.Gliding && seen.Feet.Y > ground + 6; dropped |= seen.Doing == MountDoing.Dropping; } return; }
            most = MathF.Max(most, Vector3.Distance(last, k.Me!.Feet)); last = k.Me.Feet; top = MathF.Max(top, last.Y - ground);
        };
        for (int i = 0; i < 5; i++) Press(Buttons.Jump, 0.6f); Assert.Equal(0, h.Riding!.Wingbeats); Assert.Equal(0, c.Me.Riding!.Wingbeats); p.Run(1); Press(Buttons.Dodge, 3);
        Assert.True(top > 14, $"rose {top}"); Assert.True(glided, "the friend never saw it glide"); Assert.True(dropped, "the friend never saw it dive"); Assert.True(most < 1.1f, $"moved {most} m in one tick"); p.Run(1); Assert.True(Vector3.Distance(h.Feet, c.Me.Feet) < 8);
    }
}
