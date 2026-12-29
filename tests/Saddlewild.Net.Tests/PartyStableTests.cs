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

    /// <summary>A joined player dresses, names and feeds their own mount. The faster saddle must not make the ride jerk, and the others see it.</summary>
    [Fact] public void TackPutOnByAJoinedPlayerRidesSmoothlyAt150Ms()
    {
        using var p = new Party(2, 150, 20, 0.03f, packs: false) { Script = _ => default }; p.Run(2); var c = p.Clients[0]; var h = p.OnHost(c); var fast = new Saddlewild.Sim.Items.ItemInstance(Guid.NewGuid(), new("tack.saddle.racing"), h.Level, Saddlewild.Sim.Items.Rarity.Storied, 1, []); h.Items!.Add(fast); p.Run(1);
        var id = c.Me!.Stable[0].Id; Assert.Null(MountCare.WhyNot(c.Me, new PutOnTack(id, fast.Uid))); c.Do(new PutOnTack(id, fast.Uid)); c.Do(new NameMount(id, "Biscuit")); p.Run(1); Assert.Equal("Biscuit", c.Me.Stable[0].Name); Assert.Equal([fast.Uid], c.Me.Stable[0].Tack); Assert.True(c.Me.Items!.IsWorn(fast.Uid));
        Buttons held = Buttons.Whistle; p.Script = k => k == c ? new(0, held, new(0, -1), 0, 0) : default; p.Run(0.1f); held = 0; p.Run(4); Assert.Equal(h.Riding!.Gear, c.Me.Riding!.Gear); Assert.True(c.Me.Riding.RunSpeed > c.Me.Riding.Kind.RunSpeed * 1.07f); Assert.Equal(h.Riding.RunSpeed, c.Me.Velocity.Length(), 0.3f);
        float worst = 0; var last = c.Me.Feet; p.After = k => { if (k != c) return; float step = Vector3.Distance(last, k.Me!.Feet); last = k.Me.Feet; worst = MathF.Max(worst, MathF.Abs(step - k.Me.Riding!.RunSpeed / 60)); }; p.Run(3); Assert.True(worst < 0.45f, $"a step was off by {worst} m");          // a plain saddle is off by 0.33 m at worst on this line
        Assert.Equal("tack.saddle.racing", p.Clients[1].World!.Context.Actors.OfType<Mount>().Single(m => m.Owner?.Id == h.Id).Look.Saddle);
    }
}
