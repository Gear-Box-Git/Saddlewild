namespace Saddlewild.Sim.Progression;

/// <summary>The only home for these curves. Straight from the brief, except where marked "tuned".</summary>
public static class Formulas
{
    public const int LevelCap = 30;
    public const float MaxCubeBonus = 0.40f;
    public const int MaxWeaponCubes = 32;

    public static int XpToNext(int level) => level >= LevelCap ? 0 : (int)Math.Round(100 * Math.Pow(level, 1.5));
    public static int EnemyXp(int level) => 8 + 4 * level;
    public static int PlayerHealth(int level) => (int)Math.Round(100 * Math.Pow(1.10, level - 1));
    public static double WeaponPower(int level) => 10 * Math.Pow(1.12, level - 1);
    public static double Mitigate(double damage, double armour) => damage * 100 / (100 + Math.Max(0, armour));
    public static int SkillPoints(int level) => 1 + 2 * (Math.Clamp(level, 1, LevelCap) - 1);

    /// <summary>Tuned: follows weapon power so time to kill holds at every level. Seconds = 4.5 normal, 25 elite, 270 boss,
    /// against a player dealing weapon power once a second before skills.</summary>
    public static int EnemyHealth(int level, Content.EnemyRank rank) => (int)Math.Round(WeaponPower(level) * rank switch
    { Content.EnemyRank.Normal => 4.5, Content.EnemyRank.Elite => 25, _ => 270 });
}

public enum SkillColumn : byte { Class, Adventure, Riding, Path }
/// <param name="Column">A Path is a specialisation: free, and a hero has one of the two their class offers.</param>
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
