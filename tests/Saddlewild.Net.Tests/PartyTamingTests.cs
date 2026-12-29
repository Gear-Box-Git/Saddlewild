using Saddlewild.Sim.Actors; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Net;
using Xunit;

public class PartyTamingTests
{
    /// <summary>A player who joined wins a mount at 150 ms, over a line that drops messages, and rides it; the others see it happen.</summary>
    [Theory] [InlineData(150, 0, 0)] [InlineData(150, 30, 0.05f)]
    public void AJoinedPlayerTamesAndRides(float ping, float jitter, float loss)
    {
        using var p = new Party(2, ping, jitter, loss, packs: false) { Script = _ => default }; p.Run(2); var c = p.Clients[0]; var h = p.OnHost(c); var other = p.Clients[1];
        p.World.Context.Actors.Remove(h.Companion!); h.Companion = null; h.Stable.Clear(); var wild = p.World.AddWild("mount.emberjack", h.Feet.X, h.Feet.Z - 5, 5, breed: 3); p.World.AddForage("forage.ember_pepper", h.Feet.X + 1.5f, h.Feet.Z); Pantry.Give(p.World.Context, h, wild.Kind.Food, 2, default);
        p.Run(1); Assert.Contains(c.World!.Context.Actors, a => a is Forage); int t = 0, parts = 0, tamed = 0; float seen = 0; bool press = false;
        p.Script = k => k == c ? new(0, press ? Buttons.Interact : 0, default, 0, 0) : default;
        p.After = k => { foreach (var e in k.World!.Events) { if (k == c && e is TrustGained) parts++; if (k == c && e is MountTamed) tamed++; } if (k == other) foreach (var a in k.World.Context.Actors) if (a is Mount { Wild: { } w }) seen = MathF.Max(seen, w.Trust); };
        press = true; p.Run(0.1f); press = false; p.Run(0.5f); Assert.DoesNotContain(c.World.Context.Actors, a => a is Forage); Assert.Equal(4, Pantry.Count(h, wild.Kind.Food));
        press = true; p.Run(0.1f); press = false; for (; t < 40 && h.Companion is null; t++) p.Run(1); p.Run(1);
        Assert.Equal(4, parts); Assert.Equal(1, tamed); Assert.Equal(3, c.Me!.Companion!.Breed); Assert.Equal(3, c.Me.Stable[0].Breed); Assert.Contains(other.World!.Context.Actors, a => a is Mount { Breed: 3 }); Assert.True(seen > 2.5f, $"the other player saw trust {seen}"); Assert.Equal(h.Companion!.Id, c.Me!.Companion!.Id); Assert.Single(c.Me.Stable);
        Assert.Equal(SessionState.Playing, c.State); Assert.DoesNotContain(c.World.Context.Actors, a => a is Mount { Wild: not null });
        p.Script = k => k == c ? new(0, c.Me.Riding is null ? Buttons.Whistle : 0, new(0, -1), 0, 0) : default; p.Run(5); Assert.NotNull(h.Riding); Assert.Same(c.Me.Companion, c.Me.Riding);
        Assert.True(System.Numerics.Vector3.Distance(c.Me.Feet, h.Feet) < 6, $"{c.Me.Feet} and {h.Feet}"); Assert.Equal(h.Companion.Id, other.World!.Context.Actors.OfType<Mount>().Single(m => m.Owner?.Id == h.Id).Id);
        p.After = null; c.Dispose(); p.Run(2); Assert.DoesNotContain(p.World.Context.Actors, a => a is Mount m && m.Owner == h);
    }
}
