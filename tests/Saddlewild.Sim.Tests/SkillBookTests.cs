using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Progression; using Saddlewild.Sim.Save;
using Xunit;
public class SkillBookTests
{
    static readonly ContentDb Db = ContentDb.Load();
    static readonly ContentId Strike = new("riding.saddle_strike"), Leap = new("riding.leap_off");

    [Theory] [InlineData(HeroClass.Warden)] [InlineData(HeroClass.Fletcher)] [InlineData(HeroClass.Stormhand)] [InlineData(HeroClass.Slipknife)]
    public void EveryClassSeesItsFourSkillsThenAdventureAndRiding(HeroClass kind)
    {
        var b = new SkillBook(Db, kind); Assert.Equal(ClassSkills.Slots[kind], b.Nodes.Take(4).Select(n => n.Id.Value)); Assert.Equal([1, 3, 6, 9], b.Nodes.Take(4).Select(n => n.UnlockLevel));
        Assert.Equal(4, b.Nodes.Count(n => n.Column == SkillColumn.Adventure)); Assert.Equal(5, b.Nodes.Count(n => n.Column == SkillColumn.Riding));
        foreach (var n in b.Nodes) { Assert.NotEqual(n.NameKey, Db.Text(n.NameKey)); Assert.NotEqual(n.NameKey + ".about", Db.Text(n.NameKey + ".about")); if (n.NeedsNode is { } other) Assert.Contains(b.Nodes, o => o.Id == other && o.MaxRank >= n.NeedsRank); }
    }
    [Fact] public void PointsRunOutAndRespecReturnsThem()
    {
        var b = new SkillBook(Db, HeroClass.Warden); Assert.Equal(3, b.Left(2));
        for (int i = 0; i < 1; i++) Assert.Null(b.Raise(Strike, 1));
        Assert.Equal("No skill points left", b.Raise(Strike, 1)); Assert.Null(b.Raise(Strike, 2)); Assert.Null(b.Raise(Strike, 2)); Assert.Equal(3, b.Rank(Strike)); Assert.Equal(0, b.Left(2));
        b.Respec(); Assert.Equal(3, b.Left(2)); Assert.Empty(b.Ranks);
    }
    [Fact] public void LockedNodesSayWhatTheyNeed()
    {
        var b = new SkillBook(Db, HeroClass.Warden); var leap = Db.Get<SkillNodeDef>(Leap) with { Works = true }; var glide = Db.Get<SkillNodeDef>(new("adventure.gliding")) with { Works = true };
        Assert.Equal("Needs Saddle Strike 3", b.Needs(leap, 9)); Assert.Equal("Level 5", b.Needs(glide, 4)); Assert.Null(b.Needs(glide, 5));
    }
    [Fact] public void NoPointsGoIntoSomethingThatDoesNothingYet()
    {
        var b = new SkillBook(Db, HeroClass.Warden); foreach (var n in b.Nodes.Where(n => !n.Works)) { Assert.NotNull(b.Raise(n.Id, 30)); Assert.Equal(0, b.Rank(n.Id)); }
    }
    [Fact] public void ASaveWithUnknownOrTooManyRanksStillOpens()
    {
        var b = new SkillBook(Db, HeroClass.Fletcher, new Dictionary<string, int> { ["skill.whirl"] = 2, ["gone.node"] = 4, ["riding.saddle_strike"] = 99, ["skill.arc"] = -1 });
        Assert.Equal(3, b.Spent); Assert.Equal(3, b.Rank(Strike));
    }
}
public class SkillOrderTests
{
    [Fact] public void OrdersAreCheckedByTheWorld()
    {
        var (w, h, _) = FirstField.Create(packs: false); int had = h.Skills!.Spent; void Send(IHeroCommand c) { w.Context.Commands.Add((h, c)); w.Step(); }
        Send(new RaiseSkill(new("riding.saddle_strike"))); Assert.Equal(had + 1, h.Skills.Spent); Assert.Equal(2, h.SaddleStrike);
        Send(new RaiseSkill(new("no.such.node"))); Send(new RaiseSkill(new("skill.arc"))); Assert.Equal(had + 1, h.Skills.Spent);
        var home = h.Feet; h.Feet += new System.Numerics.Vector3(40, 0, 0); Send(new Respec()); Assert.Equal(had + 1, h.Skills.Spent);
        h.Feet = home; Send(new Respec()); Assert.Equal(0, h.Skills.Spent); Assert.Equal(0, h.SaddleStrike);
    }

    [Fact]
    public void EachClassCarriesOnWithItsOwnCharacter()
    {
        string folder = Path.Combine(Path.GetTempPath(), "saddlewild-class-" + Guid.NewGuid().ToString("N"));
        try
        {
            using (var store = new SaveStore(folder))
            {
                store.Characters.Write(CharacterSave.Fresh("a", HeroClass.Warden) with { Level = 4, SavedAt = new(2026, 1, 1) }); store.Characters.Write(CharacterSave.Fresh("b", HeroClass.Fletcher) with { Level = 2, SavedAt = new(2026, 1, 2) });
                Assert.Equal(4, Story.Continue(store, out _, HeroClass.Warden).Item1.Level); Assert.Equal("b", Story.Continue(store, out _).Item1.Name);
                var fresh = Story.Continue(store, out var note, HeroClass.Stormhand).Item1; Assert.Equal((1, HeroClass.Stormhand), (fresh.Level, fresh.Class)); Assert.Null(note);      // nothing is wrong with the others
            }
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
}
