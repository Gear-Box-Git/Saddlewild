// Measures kill times for every class and mount, and the pace of levelling. Run: dotnet run -c Release --project tools/Balance [fights] [pace]
using Saddlewild.Sim.Balance;
using Saddlewild.Sim.Combat;

bool all = args.Length == 0;
if (all || args.Contains("fights")) Fights();

static void Fights()
{
    var classes = Enum.GetValues<HeroClass>();
    foreach (var (what, foe, target, times) in new[] { ("NORMAL", Lab.Snapper, "3-6 s", 24), ("ELITE", Lab.Bruiser, "20-30 s", 12) })
        foreach (var gear in Enum.GetValues<Kitted>())
        {
            Console.WriteLine($"\n{what}, one on one, {gear} gear, seconds to kill (target {target})\n{"",-22}{string.Concat(Levels.Select(l => $"{"lv " + l,8}"))}");
            foreach (var c in classes) foreach (var m in Lab.Mounts)
                Console.WriteLine($"{c + (m is null ? " on foot" : " " + m),-22}{string.Concat(Levels.Select(l => { var s = Lab.Many(times, i => Lab.Fight(new(c, m, l, gear), i, [foe])); return $"{s.Seconds,7:0.0}{(s.Won < 0.9f ? "!" : " ")}"; }))}");
        }
    Console.WriteLine($"\nBOSS, usual gear, minutes to beat (target 3-6), wins, health bars lost\n{"",-22}{string.Concat(new[] { 7, 14, 20 }.Select(l => $"{"lv " + l,20}"))}");
    foreach (var c in classes) foreach (var m in Lab.Mounts)
        Console.WriteLine($"{c + (m is null ? " on foot" : " " + m),-22}{string.Concat(new[] { 7, 14, 20 }.Select(l => { var s = Lab.Many(12, i => Lab.Boss(new(c, m, l, Kitted.Usual, 0.8f), i)); return $"{s.Seconds / 60,8:0.0} {s.Won,5:0%} {s.Lost,5:0.0}"; }))}");
}
partial class Program { static readonly int[] Levels = [1, 3, 6, 9, 14, 20, 30]; }
