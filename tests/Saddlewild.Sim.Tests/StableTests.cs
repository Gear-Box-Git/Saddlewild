using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Xunit;
namespace Saddlewild.Sim.Tests;

public class StableTests
{
    static (SimWorld, Hero, MountRecord First, MountRecord Second) Two()
    {
        var (w, h, m) = FirstField.Create(packs: false); var second = new MountRecord(Guid.NewGuid(), MountKind.Emberjack, 0, "", 9, 0, 0, []); h.Stable.Add(second); return (w, h, h.Stable[0], second);
    }
    static void Run(SimWorld w, Hero h, float seconds, Buttons held = 0, Vector2 move = default, Action<ISimEvent>? see = null)
    { for (int i = 0; i < seconds * 60; i++) { h.Input = new(w.Context.Tick, held, move, 0, 0); w.Step(); if (see is not null) foreach (var e in w.Events) see(e); } }

    [Fact] public void ChangingInTheSaddleKeepsTheRiderGoing()
    {
        var (w, h, _, second) = Two(); MountSystem.Climb(w.Context, h.Companion!, h); Run(w, h, 2, 0, new(0, -1)); var was = h.Riding!; float speed = h.Velocity.Length(); var at = h.Feet; MountSwapped? told = null;
        Run(w, h, 1f / 60, Buttons.SwapNext, new(0, -1), e => told = e as MountSwapped ?? told);
        Assert.Equal(second.Id, h.Riding!.Record); Assert.Same(h.Riding, h.Companion); Assert.Same(h, h.Riding.Rider); Assert.DoesNotContain(was, w.Context.Actors); Assert.True(told!.Ridden);
        Run(w, h, 0.1f, 0, new(0, -1)); Assert.InRange(h.Velocity.Length(), speed - 1, speed + 1); Assert.True(Vector3.Distance(at, h.Feet) < 3); Assert.Single(w.Context.Actors.OfType<Mount>());
    }

    [Fact] public void ChangingOnFootSwapsWhoFollows()
    {
        var (w, h, first, second) = Two(); Run(w, h, 1); Run(w, h, 0.05f, Buttons.SwapPrev); Assert.Equal(second.Id, h.Companion!.Record); Assert.Null(h.Riding); Assert.True(Vector3.Distance(h.Feet, h.Companion.Feet) < 8);
        Run(w, h, 1); Run(w, h, 0.05f, Buttons.SwapNext); Assert.Equal(first.Id, h.Companion!.Record); Run(w, h, 0.05f, Buttons.Whistle); Run(w, h, 3); Assert.NotNull(h.Riding);
    }

    [Fact] public void ATiredOrBeatenMountStaysThatWayInTheStable()
    {
        var (w, h, first, _) = Two(); MountSystem.Climb(w.Context, h.Companion!, h); h.Companion!.Meter = 0; Run(w, h, 0.05f, Buttons.SwapNext); Run(w, h, 1); Run(w, h, 0.05f, Buttons.SwapNext); Assert.Equal(first.Id, h.Companion!.Record); Assert.InRange(h.Companion.Meter, 0.05f, 0.3f);
        w = null!; (w, h, first, _) = Two(); var m = h.Companion!; m.State = MountState.Retreated; m.RetreatLeft = 10; m.Health = 1; Run(w, h, 0.05f, Buttons.SwapNext); Run(w, h, 1); string why = "";
        Run(w, h, 0.05f, Buttons.SwapNext, default, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("resting", why); Assert.NotEqual(first.Id, h.Companion!.Record); Run(w, h, 10); Run(w, h, 0.05f, Buttons.SwapNext); Assert.Equal(first.Id, h.Companion!.Record); Assert.Equal(h.Companion.MaxHealth, h.Companion.Health);
    }

    [Fact] public void NothingButAnOwlComesInTheAir()
    {
        var (w, h, _, _) = Two(); MountSystem.Climb(w.Context, h.Companion!, h); var was = h.Riding!; was.Feet += new Vector3(0, 12, 0); was.Grounded = false; string why = "";
        Run(w, h, 0.05f, Buttons.SwapNext, default, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("owl", why); Assert.Same(was, h.Riding);
    }

    [Fact] public void OneMountCannotBeSwapped()
    { var (w, h, m) = FirstField.Create(packs: false); string why = ""; Run(w, h, 0.05f, Buttons.SwapNext, default, e => { if (e is Refused r) why = r.Why; }); Assert.Contains("no other mount", why); Assert.Same(m, h.Companion); }
}
