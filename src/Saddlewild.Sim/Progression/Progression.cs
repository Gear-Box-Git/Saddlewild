namespace Saddlewild.Sim.Progression;

/// <summary>The only home for these curves. Straight from the brief, except where marked "tuned".</summary>
public static class Formulas
{
    public const int LevelCap = 30;
    public const float MaxCubeBonus = 0.40f;
    public const int MaxWeaponCubes = 32;

    /// <summary>Tuned: the brief starts from a power of 1.5. With that, measured play reached level 5 in half an hour and level 20 in ten, not in 1 and 15 to 20.</summary>
    public static int XpToNext(int level) => level >= LevelCap ? 0 : (int)Math.Round(100 * Math.Pow(level, 1.8));
    public static int EnemyXp(int level) => 8 + 4 * level;
    public static int PlayerHealth(int level) => (int)Math.Round(100 * Math.Pow(1.10, level - 1));
    public static double WeaponPower(int level) => 10 * Math.Pow(1.12, level - 1);
    public static double Mitigate(double damage, double armour) => damage * 100 / (100 + Math.Max(0, armour));
    public static int SkillPoints(int level) => 1 + 2 * (Math.Clamp(level, 1, LevelCap) - 1);

    /// <summary>Tuned: how much more than its level alone an everyday hero hits for, as cubes fill the weapon and better gear turns up.</summary>
    public static double GearGrowth(int level) => 1 + 0.30 * Math.Clamp((level - 1) / 9.0, 0, 1);

    /// <summary>What skill points and a path add by some level: about a tenth at 20 against a single foe, measured with tools/Balance.</summary>
    public static double SkillGrowth(int level) => 1 + 0.005 * (level - 1);
    /// <summary>Tuned with tools/Balance, so that time to kill holds at every level: 3 to 6 seconds for a normal creature, 20 to 30 for an elite and 3 to 6 minutes for a boss.
    /// The numbers are blows of plain weapon power.</summary>
    public static int EnemyHealth(int level, Content.EnemyRank rank) => (int)Math.Round(WeaponPower(level) * GearGrowth(level) * SkillGrowth(level) * rank switch
    { Content.EnemyRank.Normal => 5.6, Content.EnemyRank.Elite => 36, _ => 300 });

    /// <summary>Tuned: what a defeated creature is worth, in creatures of its level.</summary>
    public static int RankXp(Content.EnemyRank rank) => rank switch { Content.EnemyRank.Elite => 4, Content.EnemyRank.Boss => 15, _ => 1 };
    /// <summary>Tuned: finding a place, and what a quest should give, in creatures of its level.</summary>
    public const int PlaceXp = 2, SideQuestXp = 4, MainQuestXp = 6;
    public static int QuestXp(int level, bool main) => EnemyXp(level) * (main ? MainQuestXp : SideQuestXp);
}

public enum SkillColumn : byte { Class, Adventure, Riding, Path }
/// <param name="Column">A Path is a specialisation: it costs nothing and comes with one of the two kinds of weapon the class can use.</param>
/// <param name="For">The class that sees it, or null for everyone.</param>
/// <param name="Order">Place in its column, top first.</param>
/// <param name="Works">False until something in the rules reads its rank. The skills screen shows it but takes no points.</param>
public sealed record SkillNodeDef(Core.ContentId Id, SkillColumn Column, string NameKey, int MaxRank, int UnlockLevel,
    Core.ContentId? NeedsNode = null, int NeedsRank = 0, int Order = 0, bool Works = true, SkillGain? Gain = null, Combat.HeroClass? For = null) : Content.IContentDef;

/// <summary>What ranks add, as shares: 0.06 is 6%. The data holds one rank's worth.</summary>
/// <param name="Power">Damage, or healing for a skill that heals.</param>
/// <param name="Cooldown">How much faster it recovers.</param>
/// <param name="Time">How much longer its effect lasts.</param>
/// <param name="Reach">How much further it reaches.</param>
public sealed record SkillGain(float Power = 0, float Cooldown = 0, float Time = 0, float Reach = 0)
{
    public static readonly SkillGain None = new();
    public SkillGain Times(int ranks) => ranks <= 0 ? None : new(Power * ranks, Cooldown * ranks, Time * ranks, Reach * ranks);
}
