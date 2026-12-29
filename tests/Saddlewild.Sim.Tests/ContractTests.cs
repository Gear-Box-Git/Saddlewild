using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Progression;
using Xunit;
public class ContractTests
{
    [Theory] [InlineData(1, 100, 12, 100, 1)] [InlineData(12, 8760, 56, 285, 23)] [InlineData(20, 21971, 88, 612, 39)]
    public void CurvesMatchTheBrief(int level, int xp, int enemyXp, int health, int points)
    {
        Assert.Equal(xp, Formulas.XpToNext(level)); Assert.Equal(enemyXp, Formulas.EnemyXp(level));
        Assert.Equal(health, Formulas.PlayerHealth(level)); Assert.Equal(points, Formulas.SkillPoints(level));
    }
    [Fact] public void NoXpPastTheCap() => Assert.Equal(0, Formulas.XpToNext(Formulas.LevelCap));
    [Fact] public void ArmourOf100HalvesDamage() => Assert.Equal(50, Formulas.Mitigate(100, 100));

    [Fact] public void AFullWeaponGivesExactlyTheCapWhateverTheMix()
    {
        var cubes = Enumerable.Range(0, 32).Select(i => new WeaponCube((sbyte)i, 0, 0, (CubeMaterial)(i % 4))).ToList();
        Assert.Equal(Formulas.MaxCubeBonus, CubeBonus.From(cubes).Total, 5);
        cubes.Add(new(33, 0, 0, CubeMaterial.Oak));
        Assert.Throws<ArgumentException>(() => CubeBonus.From(cubes));
    }

    [Fact] public void SwapRulesFollowTheMedium()
    {
        MountKind[] Allowed(Medium m) => Enum.GetValues<MountKind>().Where(k => MountRules.CanSwapTo(k, m)).ToArray();
        Assert.Equal([MountKind.Hushwing], Allowed(Medium.Air));
        Assert.Equal([MountKind.Pondback, MountKind.Hushwing], Allowed(Medium.DeepWater));
        Assert.Equal(4, Allowed(Medium.Ground).Length);
    }
    [Theory] [InlineData(0, 1)] [InlineData(3, 4)] [InlineData(5, 4)]
    public void SaddleStrikeAddsOneSkillPerRank(int rank, int skills) => Assert.Equal(skills, MountRules.MountedClassSkills(rank));

    [Fact] public void EveryClassHasFourDistinctSkills()
    { Assert.Equal(16, ClassSkills.Slots.Values.SelectMany(s => s).Distinct().Count()); Assert.All(ClassSkills.Slots.Values, s => Assert.Equal(4, s.Length)); }

    [Fact] public void SeededRandomRepeatsAndStaysInRange()
    {
        var a = new SimRandom(42); var b = new SimRandom(42);
        for (int i = 0; i < 1000; i++) { float f = a.NextFloat(); Assert.Equal(f, b.NextFloat()); Assert.InRange(f, 0f, 0.9999999f); }
    }
}
