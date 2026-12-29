using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Content;

/// <summary>Read-only definitions loaded from data/**/*.json at start-up and validated by a test. Balance lives in data, not code.</summary>
public interface IContentDb
{
    T Get<T>(ContentId id) where T : class, IContentDef;
    IReadOnlyList<T> All<T>() where T : class, IContentDef;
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
    float Knock, float Launch, float Stagger, float Move = 0.35f, float Lunge = 0, int Hits = 1, float Cooldown = 0, int UnlockLevel = 1,
    ShotDef? Shot = null, bool Aimed = false) : IContentDef
{
    /// <summary>Picks its target from where the player looks, not from who is within arm's reach.</summary>
    public bool Far => Aimed || Shot is not null;
}

/// <summary>What an action sends through the air. The action's Range is how far it flies, and its Power is for each one.</summary>
/// <param name="Seek">How sharply it bends towards its target; 0 flies straight.</param>
/// <param name="Burst">Radius in metres that takes a share of the hit where it ends.</param>
/// <param name="Pin">Seconds a struck creature is held to the spot.</param>
/// <param name="Through">How many creatures it passes through first.</param>
public sealed record ShotDef(string Kind, float Speed, float Radius = 0.25f, int Count = 1, float SpreadDegrees = 0, float Fall = 0, float Seek = 0, float Burst = 0, float Pin = 0, int Through = 0);

/// <summary>How the hero moves on foot. AimReach and AimCone say how far away, and how far off the stick's direction in radians, a swing still finds its target.</summary>
public sealed record HeroTuning(ContentId Id, float Acceleration, float AirAcceleration, float Gravity, float JumpSpeed, float FallScale, float TurnRate,
    float DodgeSpeed, float DodgeSeconds, float DodgeSafeSeconds, float DodgeCooldown, float CoyoteSeconds, float BufferSeconds, float SwimSpeed,
    float AimReach = 4.6f, float AimCone = 1.15f) : IContentDef;

/// <summary>How a mount handles under a rider. Turn rates are radians a second, at rest and at full speed.</summary>
public sealed record RideTuning(ContentId Id, float Acceleration, float Coast, float Brake, float TurnSlow, float TurnFast, float TurnSnap, float Grip,
    float Gravity, float JumpSpeed, float ChargeSpeed, float ChargeSeconds, float ChargeWindup, float ChargeTurn, float ChargeCost, float MeterRefill,
    float CallSpeed) : IContentDef;
