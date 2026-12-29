using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts;
using Xunit;

public class PartyStableTests
{
    /// <summary>A joined player changes mounts at a gallop over a poor line. They never leave the saddle or jump about, and the others see the new mount under them.</summary>
    [Fact] public void ChangingMountsAtAGallopAt150Ms()
    {
        using var p = new Party(2, 150, 20, 0.03f, packs: false) { Script = _ => default }; p.Run(2); var c = p.Clients[0]; var h = p.OnHost(c); h.Stable.Add(new(Guid.NewGuid(), MountKind.Emberjack, 0, "Second", 9, 0, 0, [])); p.Run(1); Assert.Equal(2, c.Me!.Stable.Count);
        Buttons held = Buttons.Whistle; p.Script = k => k == c ? new(0, held, new(0, -1), 0, 0) : default; p.Run(0.1f); held = 0; p.Run(4); Assert.NotNull(c.Me.Riding); var was = c.Me.Riding!.Record;
        float most = 0; int off = 0, two = 0; var last = c.Me.Feet; p.After = k => { if (k != c) return; most = MathF.Max(most, Vector3.Distance(last, k.Me!.Feet)); last = k.Me.Feet; if (k.Me.Riding is null) off++; if (k.World!.Context.Actors.Count(a => a is Mount { Owner: { } o } && o == k.Me) != 1) two++; };
        for (int i = 0; i < 4; i++) { held = Buttons.SwapNext; p.Run(0.1f); held = 0; p.Run(1.2f); Assert.Equal(h.Riding!.Record, c.Me.Riding?.Record); Assert.NotEqual(was, c.Me.Riding!.Record); was = c.Me.Riding.Record; }
        Assert.Equal(0, off); Assert.Equal(0, two); Assert.True(most < 0.8f, $"moved {most} m in one tick"); var there = p.Clients[1].World!.Context.Actors; Assert.Equal(h.Riding!.Id, there.OfType<Mount>().Single(m => m.Owner?.Id == h.Id).Id); Assert.Equal(h.Riding.Id, there.OfType<Hero>().Single(o => o.Id == h.Id).Riding?.Id);
    }
}
