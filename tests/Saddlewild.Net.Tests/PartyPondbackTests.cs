using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Net;
using Xunit;

public class PartyPondbackTests
{
    /// <summary>Two joined players at the beach, the first with a Pondback.</summary>
    static (Party P, NetClient Driver, NetClient Friend, Hero H, Hero F) Shore(float ping = 150)
    {
        var p = new Party(2, ping, 20, 0.03f, packs: false) { Script = _ => default }; p.Run(2); var (c, d) = (p.Clients[0], p.Clients[1]); var (h, f) = (p.OnHost(c), p.OnHost(d)); var w = p.World;
        var turtle = new MountRecord(Guid.NewGuid(), MountKind.Pondback, 0, "", 9, 0, 0, []); h.Stable.Add(turtle); h.Place(w.OnGround(560, 500), MathF.PI); f.Place(w.OnGround(562, 499), MathF.PI); Assert.Null(w.Stable.ChangeTo(w.Context, h, turtle)); h.Companion!.Place(h.Feet, MathF.PI); MountSystem.Climb(w.Context, h.Companion, h); p.Run(2);
        Assert.Equal(turtle.Id, c.Me!.Riding?.Record); return (p, c, d, h, f);
    }

    /// <summary>Swimming, diving and coming up are guessed at once on the rider's own screen, and the host agrees to within a hair.</summary>
    [Fact] public void DivingAnswersAtOnceAt150Ms()
    {
        var (p, c, _, h, _) = Shore(); using var _p = p; Buttons held = 0; float pitch = -0.19f; p.Script = k => k == c ? new(0, held, new(0, 1), MathF.PI, pitch) : default; p.Run(8); Assert.True(c.Me!.Riding!.InWater); int jumps = c.Stats.Jumps; c.Stats.CorrectionSizes.Clear();
        held = Buttons.Jump; bool at = false; p.After = k => at |= k == c && k.Me!.Riding!.Doing == MountDoing.Diving; p.Run(0.05f); Assert.True(at); held = 0; pitch = -0.4f; p.Run(1.5f); pitch = -0.19f; Assert.Equal(MountDoing.Diving, h.Riding!.Doing); p.Run(1); held = Buttons.Dodge; p.Run(1); Assert.Equal(MountDoing.Shelled, h.Riding.Doing); held = 0; p.Run(1); held = Buttons.Jump; p.Run(3);
        Assert.Equal(MountDoing.None, h.Riding.Doing); Assert.Equal(MountDoing.None, c.Me.Riding.Doing); var off = c.Stats.CorrectionSizes.Where(s => s > 0.05f).ToList(); Assert.True(off.Count <= 6, $"{off.Count} corrections, up to {off.DefaultIfEmpty().Max()} m"); Assert.Equal(jumps, c.Stats.Jumps);
    }

    /// <summary>A friend climbs on, is carried without a single correction, sees themselves in the second seat as everyone does, fights, and hops off where they saw themselves.</summary>
    [Fact] public void AFriendRidesBehindAt150Ms()
    {
        var (p, c, d, h, f) = Shore(); using var _p = p; Buttons press = Buttons.Interact; Vector2 go = default; p.Script = k => k == d ? new(0, press, new(1, 0), 0, 0) : new(0, 0, go, MathF.PI, -0.19f); p.Run(0.1f); press = 0; p.Run(1);
        Assert.Equal(1, f.Seat); Assert.Same(h.Riding, f.Riding); Assert.Equal(1, d.Me!.Seat); Assert.Equal(h.Riding!.Id, d.Me.Riding?.Id); Assert.Same(d.Me, d.Me.Riding!.Passenger); Assert.Same(d.Me.Riding.Rider, d.World!.Context.Find(h.Id));
        Assert.Equal(1, c.World!.Context.Actors.OfType<Hero>().Single(o => o != c.Me).Seat); Assert.Same(c.Me, c.Me!.Riding!.Rider); Assert.NotNull(c.Me.Riding.Passenger);
        int wrong = d.Stats.Corrections, off = 0; float most = 0; var last = d.Me.Feet; go = new(0, 1); p.After = k => { if (k != d) return; most = MathF.Max(most, Vector3.Distance(last, k.Me!.Feet)); last = k.Me.Feet; if (k.Me.Riding is null) off++; }; p.Run(6);
        Assert.Equal(0, off); Assert.Equal(wrong, d.Stats.Corrections); Assert.True(most < 0.6f, $"moved {most} m in one tick"); Assert.True(h.Riding.InWater); Assert.True(Vector3.Distance(d.Me.Feet, h.Feet) is > 0.5f and < 6);
        press = Buttons.Skill2; p.After = null; d.Stats.CorrectionSizes.Clear(); p.Run(0.1f); press = 0; Assert.Null(d.Me.Riding); p.Run(0.6f); Assert.Null(f.Riding); Assert.Equal(0, f.Seat); Assert.Null(h.Riding.Passenger); Assert.Same(h, h.Riding.Rider);
        Assert.True(d.Stats.CorrectionSizes.DefaultIfEmpty().Max() < 1.2f, $"corrected by {d.Stats.CorrectionSizes.Max()} m"); p.Run(2); Assert.True(Vector3.Distance(d.Me.Feet, f.Feet) < 0.5f);
    }

    /// <summary>Whoever drops out, the other is left standing or swimming, never sitting on nothing.</summary>
    [Theory] [InlineData(true)] [InlineData(false)] public void EitherMayDropOut(bool driver)
    {
        var (p, c, d, h, f) = Shore(80); using var _p = p; var m = h.Riding!; SecondSeat.Board(p.World.Context, m, f); p.Run(1); Assert.Equal(1, d.Me!.Seat); (driver ? c : d).Leave(); p.Run(1.5f);
        if (driver) { Assert.Null(f.Riding); Assert.Equal(0, f.Seat); Assert.Null(d.Me.Riding); Assert.DoesNotContain(m, p.World.Context.Actors); Assert.True(f.Alive); p.Run(1); Assert.True(Vector3.Distance(d.Me.Feet, f.Feet) < 0.5f); }
        else { Assert.Null(m.Passenger); Assert.Same(h, m.Rider); Assert.Null(c.Me!.Riding!.Passenger); }
    }
}
