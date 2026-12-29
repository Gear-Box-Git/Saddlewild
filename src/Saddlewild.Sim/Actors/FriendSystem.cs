using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

/// <summary>A friend helped someone back on their feet.</summary>
public sealed record HelpedUp(uint Tick, EntityId Hero, EntityId By) : ISimEvent;

/// <summary>What changes when more than one hero is about: the fallen can be helped up, and creatures last longer. Runs on the host only, and does nothing alone.</summary>
public sealed class FriendSystem : ISimSystem
{
    /// <summary>How long the fallen wait, how long helping takes, from how near, and how near a friend must be for there to be any hope.</summary>
    public const float WaitSeconds = 20, HelpSeconds = 2.5f, Reach = 2.4f, Near = 60;
    /// <summary>Holding the button while down gives up the wait, this many times faster.</summary>
    const float GiveUp = 14;
    /// <summary>Extra creature health for each hero after the first. Less than a whole share, so company is always a help.</summary>
    public const float Tougher = 0.6f;

    public void Step(SimContext ctx)
    {
        for (int i = 0, n = ctx.Events.Count; i < n; i++)
            if (ctx.Events[i] is Combat.ActorDefeated d && ctx.Find(d.Actor) is Hero h && Hope(ctx, h)) { h.DownLeft = WaitSeconds; h.Help = 0; }
        foreach (var a in ctx.Actors) if (a is Hero { DownLeft: > 0 } h) Down(ctx, h);
        if (ctx.Tick % 15 != 0) return;
        foreach (var a in ctx.Actors) if (a is Enemy { Alive: true } e) Toughen(ctx, e); else if (a is Hero h) Match(ctx, h);
    }

    /// <summary>Lets friends of different levels fight side by side.</summary>
    static void Match(SimContext ctx, Hero h)
    {
        int low = h.Level, high = h.Level; foreach (var a in ctx.Actors) if (a is Hero o && Vector3.Distance(o.Feet, h.Feet) < Near) { low = Math.Min(low, o.Level); high = Math.Max(high, o.Level); }
        (h.PartyLow, h.PartyHigh) = low == high ? (0, 0) : (low, high);
    }

    static bool Hope(SimContext ctx, Hero h) { foreach (var a in ctx.Actors) if (a is Hero { Alive: true } o && o != h && Vector3.Distance(o.Feet, h.Feet) < Near) return true; return false; }

    /// <summary>Whether this hero could help that one up from here.</summary>
    public static bool CanHelp(Hero by, Hero fallen) => by != fallen && by is { Alive: true, Riding: null } && fallen is { Alive: false, DownLeft: > 0 } && Vector3.Distance(by.Feet, fallen.Feet) < Reach;

    static void Down(SimContext ctx, Hero h)
    {
        if (h.Alive || !Hope(ctx, h)) { h.DownLeft = h.Help = 0; return; }
        Hero? by = null; foreach (var a in ctx.Actors) if (a is Hero { StaggerLeft: <= 0 } o && (o.Input.Held & Buttons.Interact) != 0 && CanHelp(o, h)) { by = o; o.Interact = false; }
        if (by is null)
        {
            h.Help = MathF.Max(0, h.Help - SimConst.Dt / HelpSeconds);
            h.DownLeft = MathF.Max(0, h.DownLeft - SimConst.Dt * ((h.Input.Held & Buttons.Interact) != 0 ? GiveUp : 1)); return;
        }
        if ((h.Help += SimConst.Dt / HelpSeconds) < 1) return;          // nobody runs out of time in a friend's hands
        h.Health = Math.Max(1, h.MaxHealth * 2 / 5); h.DownLeft = h.Help = h.DefeatedLeft = 0; h.SafeLeft = 2; h.SinceHurt = 0; ctx.Events.Add(new HelpedUp(ctx.Tick, h.Id, by.Id));
    }

    /// <summary>Grows with the company while a fight lasts, keeping the share of health that is left, and goes back once it is over.</summary>
    static void Toughen(SimContext ctx, Enemy e)
    {
        int heroes = 0; if (e.Mood is EnemyMood.Alert or EnemyMood.Fight) { foreach (var a in ctx.Actors) if (a is Hero h && Vector3.Distance(h.Feet, e.Feet) < Near) heroes++; if (heroes <= e.Crowd) return; }
        else if (e.Crowd == 1 || e.Mood != EnemyMood.Idle || e.Health < e.MaxHealth) return;
        if (e.Crowd == 1) e.HealthAlone = e.MaxHealth;
        e.Crowd = Math.Max(1, heroes); int most = (int)(e.HealthAlone * (1 + Tougher * (e.Crowd - 1)));
        e.Health = Math.Clamp((int)MathF.Ceiling((float)e.Health / e.MaxHealth * most), 1, most); e.MaxHealth = most;
    }
}
