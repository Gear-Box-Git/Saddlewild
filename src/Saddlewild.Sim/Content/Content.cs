using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Content;

/// <summary>Read-only definitions loaded from data/**/*.json at start-up and validated by a test. Balance lives in data, not code.</summary>
public interface IContentDb
{
    T Get<T>(ContentId id) where T : class, IContentDef;
    IReadOnlyList<T> All<T>() where T : class, IContentDef;
}
public interface IContentDef { ContentId Id { get; } }

public enum Region : byte { MarrowFord, Fernreach, Rustlands, BelltideSea, Whitehorn, CopperholdKeep, FarReach }
public enum EnemyRank : byte { Normal, Elite, Boss }

/// <param name="HealthScale">Multiplies Formulas.EnemyHealth for the rank.</param>
public sealed record EnemyDef(ContentId Id, string NameKey, Region Region, EnemyRank Rank, float HealthScale, float DamageScale,
    float MoveSpeed, bool Calmable, IReadOnlyList<AttackDef> Attacks, ContentId LootTable) : IContentDef;

/// <summary>Every enemy attack must carry a readable pose and a sound. Windup below 0.35 s fails validation.</summary>
public sealed record AttackDef(string Name, float Windup, float Active, float Recovery, float Range, float ArcDegrees, float Power,
    string PoseKey, string SoundKey, bool Blockable);
