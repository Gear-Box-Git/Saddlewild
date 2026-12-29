using System.Numerics; using Saddlewild.Sim.Actors; using Saddlewild.Sim.After; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Net; using Saddlewild.Sim.World;
using Xunit;

public class PartyAfterTests
{
    static void Move(Party p, NetClient c, Vector2 to) { var h = p.OnHost(c); h.Riding = null; h.Place(p.World.OnGround(to.X, to.Y), 0); h.Campfire = h.LastSafe = h.Feet; h.Companion?.Place(p.World.OnGround(to.X + 2, to.Y + 1), 0); p.Run(2); }

    /// <summary>A player who joined rides a whole race over a poor line. Their own screen counts every gate and stops the clock at the time the host wrote down; a friend beside them is taken along.</summary>
    [Fact] public void AJoinedPlayerRacesAt150Ms()
    {
        using var p = new Party(2, 150, 20, 0.03f, packs: false) { Script = _ => default }; p.Run(2); var (c, friend) = (p.Clients[0], p.Clients[1]); var db = p.World.Context.Content; var race = db.Get<RaceDef>(new("race.haywain_downs")); var at = db.Get<LocationDef>(race.Start).Centre;
        Move(p, friend, at + new Vector2(3, 0)); Move(p, c, at); p.Script = k => new(0, k.Me!.Riding is null ? Buttons.Whistle : 0, default, 0, 0); p.Run(4);
        var view = new AfterView(); var bot = new RaceBot(c.World!, c.Me!, race); int gates = 0, taken = 0; RaceFinished? end = null; Assert.NotNull(RaceSystem.Near(db, c.Me!));
        p.After = k => { foreach (var e in k.World!.Events) { if (k == friend) { if (e is RaceCalled) taken++; continue; } bot.Hear(e); view.Hear(e, c.Me!.Id); if (e is RaceGate) gates++; if (e is RaceFinished f && f.Hero == c.Me.Id) end = f; } };
        p.Script = k => k == c ? bot.Next() : default; for (int t = 0; t < 150 && end is null; t++) p.Run(1);
        Assert.True(end is not null, bot.Doing); Assert.Equal(RaceCourse.Of(c.World!.Terrain, db, race).Gates.Count - 1, gates); Assert.Equal(1, taken); Assert.NotEqual(Medal.None, end!.Medal); Assert.Null(view.Race); p.Run(1);
        Assert.Equal((int)end.Medal, c.Me!.Facts.Get(race.MedalFact)); Assert.Equal(end.Hundredths, AfterStory.BestOf(c.Me.Facts, race.BestFact));
    }

    /// <summary>A player who joined rings an old bell. Both see the waves, both are paid, and both are shown where the answer came from.</summary>
    [Fact] public void ABellIsAnsweredForEveryoneThere()
    {
        using var p = new Party(2, 150, 20, 0.03f, packs: false) { Script = _ => default }; p.Run(2); var c = p.Clients[0]; var land = ((ReachGenerator)p.World.Terrain.Generator).Layout(p.World.Terrain.Seed).Far!; var site = land.SiteOf(0, 0); Assert.Equal(FarSiteKind.Bell, site.Kind);
        foreach (var k in p.Clients) { p.OnHost(k).Level = 20; Move(p, k, site.Centre + new Vector2(k == c ? 1 : -2, 2)); } Assert.Equal(site, FarReach.Near(c.World!.Terrain, c.Me!, FarReach.BellReach));
        var views = p.Clients.ToDictionary(k => k, _ => new AfterView()); int most = 0; bool press = true; p.After = k => { foreach (var e in k.World!.Events) views[k].Hear(e, k.Me!.Id); if (views[k].At(0, 0) is { } s) most = Math.Max(most, s.Wave); };
        p.AfterHost = () => { foreach (var a in p.World.Context.Actors) if (a is Hero h) h.Health = h.MaxHealth; else if (a is Enemy e && p.World.Context.Tick % 120 == 0) e.Health = 0; };
        p.Script = k => new(0, k == c && press ? Buttons.Interact : 0, default, 0, 0); p.Run(0.1f); press = false; for (int t = 0; t < 60 && views[c].Answer is null; t++) p.Run(1); p.Run(1);
        Assert.Equal(FarReach.Waves, most); Assert.All(p.Clients, k => { Assert.NotNull(views[k].Answer); Assert.Equal(FarPhase.Done, views[k].At(0, 0)!.Phase); Assert.Equal(1, k.Me!.Facts.Get("far.bells")); Assert.NotEqual(site, views[k].Seek(k.World!.Terrain, k.Me)); });
    }
}
