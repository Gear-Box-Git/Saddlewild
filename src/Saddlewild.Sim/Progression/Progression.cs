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

public enum SkillColumn : byte { Class, Adventure, Riding }
/// <param name="Order">Place in its column, top first.</param>
/// <param name="Works">False until something in the rules reads its rank. The skills screen shows it but takes no points.</param>
public sealed record SkillNodeDef(Core.ContentId Id, SkillColumn Column, string NameKey, int MaxRank, int UnlockLevel,
    Core.ContentId? NeedsNode = null, int NeedsRank = 0, int Order = 0, bool Works = true) : Content.IContentDef;
