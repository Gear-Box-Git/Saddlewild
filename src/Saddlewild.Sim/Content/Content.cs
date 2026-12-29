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
/// <param name="Voice">Sound ids start with this: "snapper" gives snapper.alert, .hurt, .idle and .defeat.</param>
/// <param name="HalfWidth">0 takes the usual size for the rank, as does Height.</param>
/// <param name="HalfLength">How far a long body goes on past its half width, ahead and behind. Only stops people walking into it: blows are measured from the middle.</param>
/// <param name="Sight">How far off it notices a hero on foot; half as far again for one who rides.</param>
/// <param name="Leash">How far from home it will fight.</param>
/// <param name="Poise">Seconds of stagger a boss takes before it topples.</param>
/// <param name="Phases">Shares of health, falling, at which the next phase of a boss begins.</param>
/// <param name="Standoff">Metres it keeps away while it waits its turn. Creatures that only shoot keep their own distance.</param>
/// <param name="Circling">Share of its speed at which it goes round you while it waits.</param>
/// <param name="Swims">Never leaves deep water.</param>
/// <param name="Stages">What each phase of a boss changes, in order.</param>
/// <param name="Parting">The attack that goes off where it falls, by name. Give that attack a weight of 0.</param>
/// <param name="CalmSeconds">How long a fraught beast must be hummed to.</param>
public sealed record EnemyDef(ContentId Id, string NameKey, Region Region, EnemyRank Rank, float HealthScale, float DamageScale,
    float MoveSpeed, bool Calmable, IReadOnlyList<AttackDef> Attacks, ContentId LootTable, string Voice = "snapper", float HalfWidth = 0, float Height = 0, float HalfLength = 0,
    float Sight = 13, float Leash = 42, float Poise = 0, IReadOnlyList<float>? Phases = null, float Standoff = 4.2f, float Circling = 0.45f,
    Tactic Tactic = Tactic.Circle, bool Swims = false, GuardDef? Guard = null, IReadOnlyList<StageDef>? Stages = null, IReadOnlyList<PartDef>? Parts = null, string? Parting = null, float CalmSeconds = 2.6f) : IContentDef
{
    public AttackDef? Named(string? attack) { if (attack is not null) foreach (var a in Attacks) if (a.Name == attack) return a; return null; }
    /// <summary>What is special about a phase, counted from 1. Phases without an entry are ordinary.</summary>
    public StageDef Stage(int phase) => Stages is { } s && phase >= 1 && phase <= s.Count ? s[phase - 1] : StageDef.Plain;
    public float BodyHalfWidth => HalfWidth > 0 ? HalfWidth : Rank == EnemyRank.Normal ? 0.45f : 0.75f;
    public float BodyHeight => Height > 0 ? Height : Rank == EnemyRank.Normal ? 0.85f : 1.8f;
    /// <summary>1 for the first phase. Worked out from health alone, so every machine agrees.</summary>
    public int PhaseAt(int health, int most)
    {
        int n = 1; if (Phases is not null) foreach (float share in Phases) if (health < most * share) n++;
        return n;
    }
}

/// <summary>How a creature spends the time between its attacks. Circle: goes round you at its standoff. Skirmish: strikes, then runs well clear. Flank: works its way behind you.
/// Support: keeps its friends between you and itself, and fights like the rest once alone. A creature whose first attack is a shot always keeps its distance.</summary>
public enum Tactic : byte { Circle, Skirmish, Flank, Support }

/// <summary>A shield, a shell or a wall of thorns. Hits from the front do little until enough hard ones have broken it; blows from the saddle count three times.</summary>
/// <param name="Arc">Degrees covered, about the way it faces. 360 leaves no way round.</param>
/// <param name="Strength">Seconds of stagger it takes to break.</param>
/// <param name="Down">Seconds until it is raised again.</param>
/// <param name="Leak">Share of the damage that gets through.</param>
public sealed record GuardDef(float Arc = 150, float Strength = 1.6f, float Down = 6, float Leak = 0.15f, int FromPhase = 1);

/// <summary>What one phase of a boss changes.</summary>
/// <param name="Opens">The attack it begins with, by name.</param>
/// <param name="Pace">Multiplies how fast it moves.</param>
/// <param name="Haste">Multiplies the wait between attacks, so less is faster.</param>
/// <param name="Sheds">The part that breaks off as the phase begins, if the heroes have not broken it yet.</param>
public sealed record StageDef(string? Opens = null, float Pace = 1, float Haste = 1, float Power = 1, string? Sheds = null) { public static readonly StageDef Plain = new(); }

/// <summary>Something that can be knocked off a big creature, such as an arm. A hit wears down whichever part is nearest to where it came from.</summary>
/// <param name="Side">Where it is, in degrees from the front: 90 is its left, -90 its right, 180 behind.</param>
/// <param name="Share">Damage it takes, as a share of the creature's whole health.</param>
/// <param name="Pace">Multiplies how fast the creature moves without it.</param>
/// <param name="Stun">Seconds the creature reels when it goes.</param>
public sealed record PartDef(string Name, float Side, float Share, float Pace = 1, float Stun = 3);

/// <summary>What an attack does once its wind-up ends. Strike: hits an arc, or whatever a lunge touches. Rush: runs in a line until something stops it.
/// Rings: waves along the ground that must be jumped. Volley: goo lobbed at marked spots. Call: young ones answer.
/// Line: strikes a marked strip ahead. Leap: jumps onto a marked spot. Burrow: goes under, follows, and bursts out where the ground was marked. Rouse: friends near it hit harder and faster, and mend.</summary>
public enum AttackStyle : byte { Strike, Rush, Rings, Volley, Call, Line, Leap, Burrow, Rouse }

/// <summary>Every enemy attack must carry a readable pose and a sound. Windup below 0.35 s fails validation.</summary>
/// <param name="Count">Rings sent or shots lobbed, spread over the active part.</param>
/// <param name="Speed">Metres a second, of a rush or a ring. A ring with a speed below 0 closes in from its range instead of running out.</param>
/// <param name="WallStun">Seconds lost by rushing into something solid.</param>
/// <param name="Radius">Of each splash.</param>
/// <param name="Weight">How often it is chosen, against the others that are possible. At 0 it is only used when something names it.</param>
/// <param name="Then">The attack that follows straight on, by name, if the target is still in its reach. It has its own warning.</param>
/// <param name="Every">Least seconds between two uses.</param>
/// <param name="Width">Of a line, in metres.</param>
/// <param name="Linger">Seconds that the struck ground goes on hurting: goo, thorns, frost.</param>
/// <param name="LingerPower">Damage for each half second spent on it, on the same scale as Power.</param>
/// <param name="Spread">Degrees over which several shots of a Projectile attack fan out. Speed is then how fast they fly, and flat ones do not drop.</param>
/// <param name="Needs">The part it takes, by name. Once that is broken off the attack is gone.</param>
/// <param name="Shot">What a shot looks like: "spit", "stone", "arrow", "bolt", "knife", "burr".</param>
/// <param name="Boost">Share by which a Rouse makes friends hit harder; they also move and strike a little faster.</param>
/// <param name="Mend">Share of their health a Rouse gives back.</param>
/// <param name="Seconds">How long a Rouse lasts.</param>
/// <param name="Says">Words that stand over its head during the wind-up, as a text key.</param>
public sealed record AttackDef(string Name, float Windup, float Active, float Recovery, float Range, float ArcDegrees, float Power,
    string PoseKey, string SoundKey, bool Blockable,
    float Lunge = 0, float Cooldown = 1.5f, float MinRange = 0, bool Projectile = false, float Knock = 5, float Launch = 0,
    AttackStyle Style = AttackStyle.Strike, int Count = 1, float Speed = 0, float WallStun = 0, float Radius = 0, int FromPhase = 1, int ToPhase = 9, float Weight = 1,
    IReadOnlyList<string>? Calls = null, string? Then = null, float Every = 0, float Width = 2, float Linger = 0, float LingerPower = 0.03f, float Spread = 0, string? Needs = null,
    float Boost = 0, float Mend = 0, float Seconds = 8, string Shot = "spit", string? Says = null);

/// <summary>Creatures that live together at one spot, and come back some time after they are beaten.</summary>
/// <param name="Again">Seconds until they return, once nobody is near. Sooner for a friend who came too late and whose quest asks for them.</param>
/// <param name="Needs">A fact somebody near must have before they come out, for creatures the story brings.</param>
/// <param name="From">The level somebody near must have before they come out, so that a newcomer never rides into them.</param>
/// <param name="Unless">A fact that keeps them away from whoever has it, for somebody the story has moved on.</param>
public sealed record PackDef(ContentId Id, ContentId Location, System.Numerics.Vector2 Centre, int Level, IReadOnlyList<string> Members, float Again = 180, int UpTo = 0, string? Needs = null, string? Unless = null, int From = 0) : IContentDef
{
    /// <summary>The level it wakes at for a hero of this level: their own, but never below Level or above UpTo. Without UpTo it is always Level.</summary>
    public int LevelFor(int hero) => Math.Clamp(hero, Level, Math.Max(Level, UpTo));
}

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
