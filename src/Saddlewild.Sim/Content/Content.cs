using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Content;

/// <summary>Read-only definitions loaded from data/**/*.json at start-up and validated by a test. Balance lives in data, not code.</summary>
public interface IContentDb
{
    T Get<T>(ContentId id) where T : class, IContentDef;
    IReadOnlyList<T> All<T>() where T : class, IContentDef;
    bool Has<T>(ContentId id) where T : class, IContentDef;
    /// <summary>The wording for a key, or the key itself when nobody has written it.</summary>
    string Text(string key);
}
public interface IContentDef { ContentId Id { get; } }

/// <summary>English wording for a name key.</summary>
public sealed record TextDef(ContentId Id, string Text) : IContentDef;

public enum Region : byte { MarrowFord, Fernreach, Rustlands, BelltideSea, Whitehorn, CopperholdKeep, FarReach }
public enum EnemyRank : byte { Normal, Elite, Boss }

/// <param name="HealthScale">Multiplies Formulas.EnemyHealth for the rank.</param>
public sealed record EnemyDef(ContentId Id, string NameKey, Region Region, EnemyRank Rank, float HealthScale, float DamageScale,
    float MoveSpeed, bool Calmable, IReadOnlyList<AttackDef> Attacks, ContentId LootTable) : IContentDef;

/// <summary>Every enemy attack must carry a readable pose and a sound. Windup below 0.35 s fails validation.</summary>
public sealed record AttackDef(string Name, float Windup, float Active, float Recovery, float Range, float ArcDegrees, float Power,
    string PoseKey, string SoundKey, bool Blockable,
    float Lunge = 0, float Cooldown = 1.5f, float MinRange = 0, bool Projectile = false, float Knock = 5, float Launch = 0);

/// <summary>One hero or mount action. Times in seconds, Power as a multiple of the attacker's weapon power.</summary>
/// <param name="Move">Share of normal running speed kept while the action plays.</param>
/// <param name="Hits">How many times the active part strikes, evenly spaced.</param>
public sealed record ActionDef(ContentId Id, float Windup, float Active, float Recovery, float Range, float ArcDegrees, float Power,
    float Knock, float Launch, float Stagger, float Move = 0.35f, float Lunge = 0, int Hits = 1, float Cooldown = 0, int UnlockLevel = 1) : IContentDef;

/// <summary>How the hero moves on foot. AimReach and AimCone say how far away, and how far off the stick's direction in radians, a swing still finds its target.</summary>
public sealed record HeroTuning(ContentId Id, float Acceleration, float AirAcceleration, float Gravity, float JumpSpeed, float FallScale, float TurnRate,
    float DodgeSpeed, float DodgeSeconds, float DodgeSafeSeconds, float DodgeCooldown, float CoyoteSeconds, float BufferSeconds, float SwimSpeed,
    float AimReach = 4.6f, float AimCone = 1.15f) : IContentDef;

/// <summary>How a mount handles under a rider. Turn rates are radians a second, at rest and at full speed.</summary>
public sealed record RideTuning(ContentId Id, float Acceleration, float Coast, float Brake, float TurnSlow, float TurnFast, float TurnSnap, float Grip,
    float Gravity, float JumpSpeed, float ChargeSpeed, float ChargeSeconds, float ChargeWindup, float ChargeTurn, float ChargeCost, float MeterRefill,
    float CallSpeed) : IContentDef;
