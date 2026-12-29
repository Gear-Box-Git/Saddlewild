using Saddlewild.Sim.Balance; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Progression; using Saddlewild.Sim.Quests;
using Xunit; using Xunit.Abstractions;

/// <summary>Holds the tuning in place, with some room each way: scripted players in everyday gear. tools/Balance prints the whole picture.</summary>
public class BalanceTests(ITestOutputHelper say)
{
    static readonly HeroClass[] Classes = Enum.GetValues<HeroClass>();

    void Check(string what, Func<HeroClass, MountKind?, int, Summary> fight, int[] levels, Func<MountKind?, (float Least, float Most)> band, float wins)
    {
        var bad = new List<string>();
        foreach (var c in Classes) foreach (var m in Lab.Mounts) foreach (int l in levels)
        {
            var s = fight(c, m, l); var (least, most) = band(m); string line = $"{what}: {c} {(m is null ? "on foot" : m)} level {l}: {s.Seconds:0.0} s, won {s.Won:0%}"; say.WriteLine(line);
            if (!(s.Seconds >= least && s.Seconds <= most) || s.Won < wins) bad.Add(line + $", wanted {least}-{most} s");
        }
        Assert.True(bad.Count == 0, string.Join('\n', bad));
    }

    /// <summary>The brief asks for 3 to 6 seconds. A mount opens with its own skill, so a lone creature falls a little sooner to a rider.</summary>
    [Fact] public void AnOrdinaryCreatureLastsAFewSeconds() =>
        Check("normal", (c, m, l) => Lab.Many(12, i => Lab.Fight(new(c, m, l), i, [Lab.Snapper])), [1, 6, 20], m => m is null ? (3, 6.3f) : (2, 6.3f), 0.9f);

    [Fact] public void AnEliteLastsTwentyToThirtySeconds() =>
        Check("elite", (c, m, l) => Lab.Many(8, i => Lab.Fight(new(c, m, l, Path: l == 20 ? 1 : 0), i, [Lab.Bruiser])), [6, 14, 20], m => m is null ? (19, 31) : (18, 31), 0.85f);

    [Fact] public void ABossLastsThreeToSixMinutesAndCanBeBeatenByEveryone() =>
        Check("boss", (c, m, l) => Lab.Many(12, i => Lab.Boss(new(c, m, l, Skill: 0.8f, Path: l == 14 ? 1 : 0), i)), [6, 14], _ => (160, 380), 0.65f);

    /// <summary>Bramble Bully is met at 12. The band leaves room for his charges: a fight with more topples is a shorter one.</summary>
    [Fact] public void BrambleBullyLastsThreeToSixMinutesAndCanBeBeatenByEveryone() =>
        Check("bully", (c, m, l) => Lab.Many(12, i => Lab.Boss(new(c, m, l, Skill: 0.8f, Path: 1), i, l, "enemy.bramble_bully")), [12], _ => (160, 380), 0.55f);

    /// <summary>Every class finishes Fernreach from its gate, at about the level where the next region begins.</summary>
    [Fact] public void EveryClassCanFinishFernreach()
    {
        var all = Classes.AsParallel().AsOrdered().Select(c => (Class: c, Run: Journey.Play(c, 1, new Person(), 2.5f, Region.Fernreach))).ToArray();
        foreach (var (c, r) in all) say.WriteLine($"{c}: finished {r.Finished} level {r.Level}, {r.Diary.Minutes(new Person()):0} min for a person");
        Assert.All(all, r => { Assert.True(r.Run.Finished, $"{r.Class} did not finish"); Assert.InRange(r.Run.Level, 10, 13); });
    }

    /// <summary>Level 5 in about an hour, level 20 in 15 to 20. The first is played; the second carries the measured pace over to regions that are not built yet.</summary>
    [Fact] public void LevelsComeAtTheIntendedPace()
    {
        var me = new Person(); var all = Classes.SelectMany(c => new uint[] { 1, 2 }.Select(s => (c, s))).AsParallel().AsOrdered().Select(r => Journey.Play(r.c, r.s, me)).ToArray();        // one run each swings by half an hour on nothing but luck
        foreach (var r in all) say.WriteLine($"finished {r.Finished} level {r.Level}, level 5 after {r.Marks.FirstOrDefault(m => m.At == 5)?.PersonMinutes:0} min, all after {r.Diary.Minutes(me):0} min");
        var runs = all.Where(r => r.Finished).ToArray(); Assert.True(runs.Length >= 7, $"only {runs.Length} of 8 finished");        // that every class can finish is QuestTests' business
        Assert.InRange(runs.Average(r => r.Level), 7.5, 8.5);        // where Fernreach begins
        Assert.InRange(runs.Average(r => r.Marks.First(m => m.At == 5).PersonMinutes), 45, 75);
        float twenty = Campaign.Project([.. runs.Select(r => r.Diary)], me, 1.5f, 0.85f)[^1].Hours; say.WriteLine($"level 20 after {twenty:0.0} h"); Assert.InRange(twenty, 15, 20);
    }

    /// <summary>Quests give what Formulas says, give or take half, so that no region hurries or holds up the levels.</summary>
    [Fact] public void QuestsGiveWhatTheirLevelAllows()
    {
        var bad = ContentDb.Load().All<QuestDef>().Where(q => { float fair = Formulas.QuestXp(q.Level, q.Main); return q.RewardXp < fair * 0.5f || q.RewardXp > fair * 1.5f; }).Select(q => $"{q.Id} gives {q.RewardXp}, fair is {Formulas.QuestXp(q.Level, q.Main)}").ToList();
        Assert.True(bad.Count == 0, string.Join('\n', bad));
    }
}
