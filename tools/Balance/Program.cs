// Measures kill times for every class and mount, and the pace of levelling. Run: dotnet run -c Release --project tools/Balance [fights] [paths] [difficulty] [first] [bosses] [story] [region Fernreach]
using Saddlewild.Sim.Balance;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Mounts;

bool all = args.Length == 0;
if (all || args.Contains("fights")) Fights();
if (all || args.Contains("paths")) Paths();
if (all || args.Contains("difficulty")) Difficulties();
if (all || args.Contains("first")) FirstHour();
if (args.Contains("bosses")) Bosses();
if (args.Contains("story")) Story();

if (args is ["region", var which]) OneRegion(Enum.Parse<Saddlewild.Sim.Content.Region>(which));

// Every boss at the level its own pack has, by everyone who might meet it.
static void Bosses()
{
    var db = ContentDb.Load(); var dens = db.All<PackDef>().SelectMany(p => p.Members.Distinct().Where(m => db.Get<EnemyDef>(new(m)).Rank == EnemyRank.Boss).Select(m => (Boss: m, p.Level))).DistinctBy(x => x.Boss).OrderBy(x => x.Level).ToArray();
    Console.WriteLine($"\nBOSSES, usual gear, careful, at their own level: minutes (target 3-6), wins\n{"",-22}{string.Concat(dens.Select(d => $"{d.Boss.Replace("enemy.", "") + " " + d.Level,24}"))}");
    foreach (var c in Enum.GetValues<HeroClass>()) foreach (var m in new MountKind?[] { null, MountKind.Emberjack })
        Console.WriteLine($"{c + (m is null ? " on foot" : " " + m),-22}{string.Concat(dens.Select(d => { var s = Lab.Many(12, i => Lab.Boss(new(c, m, d.Level, Kitted.Usual, 0.8f), i, boss: d.Boss)); return $"{s.Seconds / 60,18:0.0} {s.Won,5:0%}"; }))}");
}

// The whole game from a new character, in three orders of the regions that hold a shard. A region that is not built yet is left out.
static void Story()
{
    var me = new Person(); var built = ContentDb.Load().All<Saddlewild.Sim.Quests.QuestDef>().Select(q => q.Region).ToHashSet(); const Region R = Region.Rustlands, B = Region.BelltideSea, W = Region.Whitehorn;
    var ways = new[] { new[] { R, B, W }, [W, R, B], [B, W, R] }.Select(w => (Region[])[.. new[] { Region.MarrowFord, Region.Fernreach }.Concat(w).Append(Region.CopperholdKeep).Where(built.Contains)]).ToArray();
    Console.WriteLine("\nTHE WHOLE STORY from a new character: levels in and out, and hours a person would take");
    foreach (var (c, book) in Enum.GetValues<HeroClass>().SelectMany(c => ways.Select((w, i) => (c, w, i))).AsParallel().AsOrdered().WithMergeOptions(ParallelMergeOptions.NotBuffered).Select(x => (x.c, Journey.Whole(x.c, (uint)x.i + 1, me, x.w).ToList())))
        Console.WriteLine($"{c,-10} {book.Sum(b => b.Diary.Minutes(me)) / 60,5:0.0} h, level {book[^1].To}: " + string.Join(" | ", book.Select(b => $"{b.Region}{(b.Finished ? "" : " NOT FINISHED")} {b.From}-{b.To} {b.Diary.Minutes(me) / 60:0.0} h, {b.Diary.Grinding / 60:0} min grinding, {b.Diary.Falls} falls")));
}

static void OneRegion(Saddlewild.Sim.Content.Region region)
{
    var me = new Person();
    foreach (var (c, (d, marks, done, level)) in Enum.GetValues<HeroClass>().AsParallel().AsOrdered().Select(c => (c, Journey.Play(c, 1, me, 2.5f, region))).ToArray())
        Console.WriteLine($"{region} {c,-10} {(done ? "all quests" : "NOT FINISHED")} at level {level}: {d.Script:0} / {d.Minutes(me):0} min, script / person, {d.Grinding / 60:0} of the script's waiting for a level. Fight {d.Fighting / 60:0} travel {d.Travelling / 60:0} rest {d.Resting / 60:0} min, {d.Words:0} words, {d.Kills} kills, {d.Falls} falls. Worth, in creatures: {string.Join(", ", Enum.GetValues<XpFrom>().Select(f => $"{f} {d.Units[(int)f]:0}"))}\n           " + string.Join("  ", marks.Select(m => $"{(m.At > 0 ? "L" + m.At : m.Quest.Replace("quest.", ""))} {m.ScriptMinutes:0}/{m.PersonMinutes:0}")));
}

static void FirstHour()
{
    var me = new Person(); var runs = Enum.GetValues<HeroClass>().SelectMany(c => new uint[] { 1, 2, 3 }.Select(s => (c, s))).AsParallel().AsOrdered().Select(x => (x.c, R: Journey.Play(x.c, x.s, me))).ToArray();
    Console.WriteLine("\nMARROW FORD from a new character: minutes, script / person");
    foreach (var (c, (d, marks, done, level)) in runs)
    {
        Console.WriteLine($"{c,-10} {(done ? "all quests" : "NOT FINISHED")} at level {level}: {d.Script:0} / {d.Minutes(me):0} min. Fight {d.Fighting / 60:0} travel {d.Travelling / 60:0} rest {d.Resting / 60:0} tame {d.Taming / 60:0} min, {d.Words:0} words in {d.Lines} lines, {d.Fights} fights, {d.Kills} kills, {d.Falls} falls, {d.Gear} gear, {d.Cubes} cubes. XP: " + string.Join(", ", Enum.GetValues<XpFrom>().Select(f => $"{f} {d.Xp[(int)f]}")));
        Console.WriteLine("           " + string.Join("  ", marks.Select(m => $"{(m.At > 0 ? "L" + m.At : m.Quest.Replace("quest.", ""))} {m.ScriptMinutes:0}/{m.PersonMinutes:0}")));
    }
    var whole = runs.Where(r => r.R.Finished && r.R.Diary.Script < 85).Select(r => r.R.Diary).ToArray();
    Console.WriteLine($"\nTHE WHOLE STORY, projected from {whole.Length} runs through Marrow Ford (target: level 5 in 1 hour, level 20 in 15-20)\nAverage units: " + string.Join(", ", Enum.GetValues<XpFrom>().Select(f => $"{f} {whole.Average(d => d.Units[(int)f]):0}")));
    foreach (float size in new[] { 1f, 2f, 3f }) foreach (float share in new[] { 0.6f, 0.85f })
        Console.WriteLine($"later regions {size:0.0} x Marrow Ford, player does {share:0%}: " + string.Join("  ", Campaign.Project(whole, me, size, share).Select(l => $"{l.Region} {l.Hours:0.0} h" + (l.Region == "level 20" ? "" : $" lv {l.Level}"))));
}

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

// Each class with its first and its second weapon, which bring the two paths from level 10. Before that the weapons alone are compared.
static void Paths()
{
    foreach (int l in new[] { 1, 6, 14, 20 })
    {
    Console.WriteLine($"\nPATHS, usual gear, level {l}: seconds for a normal creature, four of them, an elite and Mother Snapper. Both paths should do about as well.");
    foreach (var c in Enum.GetValues<HeroClass>()) foreach (var m in new MountKind?[] { null, MountKind.Emberjack }) foreach (int p in new[] { 0, 1 })
        Console.WriteLine($"{c + (m is null ? " on foot" : " " + m) + " path " + (p + 1),-30}" + string.Concat(new[] { Lab.Many(12, i => Lab.Fight(new(c, m, l, Path: p), i, [Lab.Snapper])), Lab.Many(12, i => Lab.Fight(new(c, m, l, Path: p), i, [Lab.Snapper, Lab.Snapper, Lab.Snapper, Lab.Snapper])), Lab.Many(12, i => Lab.Fight(new(c, m, l, Path: p), i, [Lab.Bruiser])), Lab.Many(12, i => Lab.Boss(new(c, m, l, Skill: 0.8f, Path: p), i)) }.Select(s => $"{s.Seconds,7:0.0}{(s.Won < 0.9f ? "!" : " ")}")));
    }
}

static void Difficulties()
{
    Console.WriteLine($"\nDIFFICULTY against the boss on foot, level 7, usual gear: wins, minutes, health bars lost\n{"",-22}{string.Concat(Enum.GetValues<Difficulty>().Select(d => $"{d,20}"))}");
    foreach (var (how, skill) in new[] { ("careless", 0.4f), ("careful", 0.8f) }) foreach (var c in Enum.GetValues<HeroClass>())
        Console.WriteLine($"{c + " " + how,-22}{string.Concat(Enum.GetValues<Difficulty>().Select(d => { var s = Lab.Many(24, i => Lab.Boss(new(c, null, 7, Kitted.Usual, skill, 0, d), i)); return $"{s.Won,8:0%} {s.Seconds / 60,5:0.0} {s.Lost,5:0.0}"; }))}");
}
partial class Program { static readonly int[] Levels = [1, 3, 6, 9, 14, 20, 30]; }
