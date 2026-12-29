using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Combat;

public enum HeroClass : byte { Warden, Fletcher, Stormhand, Slipknife }

/// <summary>Slot order is fixed: Skill1 is always the defence skill.</summary>
public static class ClassSkills
{
    public static readonly IReadOnlyDictionary<HeroClass, string[]> Slots = new Dictionary<HeroClass, string[]>
    {
        [HeroClass.Warden] = ["skill.brace", "skill.whirl", "skill.quake", "skill.rally"],
        [HeroClass.Fletcher] = ["skill.backspring", "skill.pinning_shot", "skill.split_volley", "skill.hawkeye"],
        [HeroClass.Stormhand] = ["skill.thunderstep", "skill.arc", "skill.downburst", "skill.mending_rain"],
        [HeroClass.Slipknife] = ["skill.smoke_fold", "skill.slipcut", "skill.fan_of_knives", "skill.finish"],
    };
}

public enum ActionPhase : byte { None, Windup, Active, Recovery }
public enum DamageSource : byte { Basic, ClassSkill, SaddleSkill, LeapOff, Mount, Enemy, World, Ambush }

/// <param name="Power">Raw damage before armour, blocks and bonuses.</param>
/// <param name="Knock">Push along Direction in m/s; Launch is the upward part; Stagger is seconds.</param>
/// <param name="HitId">Unique per swing per target, so a resent message can never hit twice.</param>
public readonly record struct HitRequest(EntityId Attacker, EntityId Target, uint HitId, uint AttackerTick, float Power, DamageSource Source, Vector3 Direction,
    float Knock = 0, float Launch = 0, float Stagger = 0, GroundHit? Ground = null);

/// <summary>For a hit that comes from the ground and not from a body: where it was centred and how far it reached. Jumped is true if being in the air avoids it.</summary>
/// <param name="Along">For a strip of ground, the way from At to its far end; Reach is then half its width.</param>
public sealed record GroundHit(Vector3 At, float Reach, bool Jumped, Vector3 Along = default)
{
    /// <summary>How far a point is, over the ground, from the middle of what was struck.</summary>
    public float From(in Vector3 p)
    {
        var to = Actors.Angles.Flat(p - At); float l = Along.LengthSquared(); if (l < 0.01f) return to.Length();
        return (to - Along * Math.Clamp(Vector3.Dot(to, Along) / l, 0, 1)).Length();
    }
}
public readonly record struct HitResult(EntityId Attacker, EntityId Target, uint HitId, int Damage, bool Blocked, bool Killed, bool Staggered);

public sealed record DamageDealt(uint Tick, HitResult Hit, DamageSource Source, Vector3 At) : ISimEvent;
public sealed record ActionStarted(uint Tick, EntityId Actor, ContentId Action, float Windup) : ISimEvent;
public sealed record ActorDefeated(uint Tick, EntityId Actor, EntityId By) : ISimEvent;

/// <summary>Host-side. Validates range against positions rewound to AttackerTick, at most Protocol.MaxRewindMs back.</summary>
public interface ICombatResolver { HitResult Resolve(SimContext ctx, in HitRequest request); }
