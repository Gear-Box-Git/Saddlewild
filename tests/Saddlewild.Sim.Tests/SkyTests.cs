using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Save; using Saddlewild.Sim.World;
using Xunit;

public class SkyTests
{
    static readonly ContentDb Db = ContentDb.Load();
    static readonly Region[] Reach = [.. Enum.GetValues<Region>().Where(r => r != Region.FarReach)];

    [Fact] public void EveryRegionHasAClimateThatShowsAllItsWeather()
    {
        foreach (var r in Reach)
        {
            var climate = Db.All<ClimateDef>().Single(c => c.Region == r); var seen = new HashSet<WeatherKind>(); int clear = 0;
            for (uint seed = 1; seed <= 20; seed++) { var sky = new WorldSky(seed, Db); for (int s = 6; s < 66; s++) { var k = sky.KindAt((s + .5) / WorldSky.SpellsADay, r); seen.Add(k); if (k is WeatherKind.Clear or WeatherKind.Cloudy) clear++; } }
            Assert.Equal(climate.Chances.Keys.Order(), seen.Order()); Assert.InRange(clear / 1200.0, .3, .9);
        }
    }
    [Fact] public void ANewWorldBeginsFairInTheMeadow()
    {
        for (uint seed = 0; seed < 200; seed++) { var sky = new WorldSky(seed, Db); for (double minute = 0; minute < 11; minute += .5) Assert.Equal(WeatherKind.Clear, sky.KindAt(sky.Start + minute / 24, Region.MarrowFord)); }
    }
    [Fact] public void WeatherChangesGentlyAndIsTheSameForEveryone()
    {
        var a = new WorldSky(7, Db); var b = new WorldSky(7, Db);
        foreach (var r in Reach)
        {
            var was = a.WeatherAt(3, r);
            for (int s = 1; s < 4000; s++) { double t = 3 + s / (double)WorldSky.DaySeconds; var now = a.WeatherAt(t, r); Assert.Equal(now, b.WeatherAt(t, r)); Assert.True(MathF.Abs(now.Rain - was.Rain) + MathF.Abs(now.Mist - was.Mist) + MathF.Abs(now.Cloud - was.Cloud) < .15f, $"{r} jumps at {s}"); was = now; }
        }
    }
    [Fact] public void NightIsAboutAQuarterOfTheDay()
    {
        int night = 0; for (int i = 0; i < 1000; i++) if (WorldSky.IsNight(2 + i / 1000.0)) night++; Assert.InRange(night, 250, 300); Assert.True(WorldSky.IsNight(5)); Assert.False(WorldSky.IsNight(5.5));
    }
    [Fact] public void ASavedWorldKeepsItsTime()
    {
        var me = CharacterSave.Fresh("Wren", default); var world = WorldSave.Fresh("Home", 7) with { TimeOfDay = 4.8 }; var (w, h) = Story.Create(me, world); Assert.Equal(4.8, w.Context.Now, 4);
        string folder = Path.Combine(Path.GetTempPath(), "sky-" + Guid.NewGuid());
        try
        {
            using (var store = new SaveStore(folder)) { var auto = new Autosave(store, me, world); for (int i = 0; i < 1200; i++) { w.Step(); auto.Step(w, h); } auto.Now(h); Assert.True(store.Flush()); }
            using (var store = new SaveStore(folder)) Assert.Equal(4.8 + 20 / WorldSky.DaySeconds, store.Worlds.Read(world.Id).Save!.TimeOfDay, 4);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact] public async Task SavingWaitsForNobody()
    {
        string folder = Path.Combine(Path.GetTempPath(), "busy-" + Guid.NewGuid()); Directory.CreateDirectory(folder); using var open = new ManualResetEventSlim();
        // Everyone who helps out in the background has their hands full.
        Task[] busy = [];
        try { using var store = new SaveStore(folder); bool saved = false; var game = new Thread(() => { busy = [.. Enumerable.Range(0, 200).Select(_ => Task.Run(() => open.Wait(20000)))]; store.Put(WorldSave.Fresh("Home", 7)); saved = store.Flush(3000); }); game.Start(); game.Join(); Assert.True(saved); }
        finally { open.Set(); await Task.WhenAll(busy); Directory.Delete(folder, true); }
    }
}
