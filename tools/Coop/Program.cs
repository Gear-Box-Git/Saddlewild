// Four scripted players, a host and three guests, play one region of the story together over a poor line until each has finished every quest in it.
// Run: dotnet run -c Release --project tools/Coop -- Rustlands [seed] [most minutes of play]     Without a region it plays them all, which takes about 15 minutes.
// The line has a ping of 150 ms, jitter of 30 ms and 3% loss, and every four minutes one guest is cut off without a goodbye and comes back with what they had at home.
using System.Diagnostics;
using Saddlewild.Sim.Balance;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Net;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.Save;
using Hero = Saddlewild.Sim.Actors.Hero;

ulong seed = args.Length > 1 ? ulong.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 1; float most = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 200;
Region[] regions = args.Length > 0 ? [Enum.Parse<Region>(args[0])] : Enum.GetValues<Region>(); int failed = 0;
Parallel.ForEach(regions, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, r => { if (!Play(r)) Interlocked.Increment(ref failed); });
return failed;

bool Play(Region region)
{
    var clock = Stopwatch.StartNew(); var (w, h) = Journey.Arrive(HeroClass.Warden, region); w.Context.Random = new(seed * 7919 + 3); w.Context.Loot = new(seed * 104729 + 5); h.Name = "Host"; var db = w.Context.Content;
    var net = new BadNetwork(seed) { PingMs = 150, JitterMs = 30, Loss = .03f, Duplicate = .01f }; using var host = new NetHost(w, h, net.Host) { WorldId = Guid.NewGuid() }; var hosting = new StoryBot(w, h) { Region = region };
    var quests = db.All<QuestDef>().Where(q => q.Region == region).ToArray(); var all = new List<Guest>(); foreach (var (name, kind) in new[] { ("Ada", HeroClass.Fletcher), ("Bo", HeroClass.Stormhand), ("Cy", HeroClass.Slipknife) }) Join(Arriving(name, kind));
    int cuts = 0; bool told = false; void Say(string s) { lock (Console.Out) Console.WriteLine($"{region,-14} {s}"); }
    int Finished(Hero x) => quests.Count(q => QuestLog.StateOf(q, x.Facts) == QuestState.Done);
    List<Hero> Four() => [.. w.Context.Actors.OfType<Hero>()];
    for (int t = 0; t < most * 3600; t++)
    {
        net.Advance(1000 / 60.0); host.Step(hosting.Next());
        foreach (var g in all.ToArray())
        {
            for (g.Due += g.Client.Rate; g.Due >= 1; g.Due--)
            {
                InputFrame input = default;
                if (g.Client is { World: { } seen, Me: { } me }) { g.Bot ??= new(seen, me) { Region = region }; input = g.Bot.Next(); foreach (var (_, order) in seen.Context.Commands) g.Client.Do(order); seen.Context.Commands.Clear(); }
                g.Client.Step(input);
            }
            if (g.Client.State == SessionState.Ended) { Say($"{g.Client.Character!.Name} was sent home: {g.Client.Ended}"); all.Remove(g); Join(g.Client.Character!); }
        }
        if (t % 14400 == 10800 && all[t / 14400 % all.Count] is { Client: { State: SessionState.Playing, Me: { } cut } } lost)
        {   // the line dies; whatever was finished must be at home already
            var had = quests.Where(q => QuestLog.StateOf(q, ((Hero)w.Context.Find(cut.Id)!).Facts) == QuestState.Done).ToList(); lost.Client.Dispose(); var home = lost.Client.Character!; cuts++;
            foreach (var q in had) if (!home.Facts.ContainsKey(Facts.Done(q.Id))) Say($"LOST {q.Id} when the line of {home.Name} died"); all.Remove(lost); Join(home);
        }
        if (t % 600 != 0 || Four() is not { Count: 4 } four) continue;
        if (!told && quests.Any(q => q.Main) && four.All(x => quests.Where(q => q.Main).All(q => QuestLog.StateOf(q, x.Facts) == QuestState.Done))) { told = true; Say($"all four finished the main story after {t / 3600} minutes of play"); }
        if (four.All(x => Finished(x) == quests.Length)) { Say($"ALL FOUR FINISHED ALL {quests.Length} QUESTS after {t / 3600} minutes of play and {cuts} lost lines ({clock.Elapsed.TotalSeconds:0} s)"); return true; }
    }
    foreach (var x in Four()) Say($"NOT FINISHED {x.Name}, level {x.Level}, {Finished(x)} of {quests.Length} at {x.Feet:0}: " + string.Join("; ", QuestLog.All(db, x.Facts).Where(v => v.Def.Region == region && v.State == QuestState.Active).Select(v => $"{v.Def.Id} wants {string.Join(" and ", v.Goals.Where(g => !g.Met).Select(g => $"{g.Goal.Fact} {g.Have}/{g.Goal.Count}"))}")));
    return false;

    void Join(CharacterSave c) => all.Add(new() { Client = new(net.Connect(), new(c.Name, c.Class, c)) });
    CharacterSave Arriving(string name, HeroClass kind) { var (_, them) = Journey.Arrive(kind, region); return HeroSave.Capture(them, CharacterSave.Fresh(name, kind), Guid.Empty, 0) with { Name = name }; }
}

/// <summary>One guest: their game, and the script that plays it by what that game alone knows.</summary>
sealed class Guest { public required NetClient Client; public StoryBot? Bot; public float Due; }
