using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

public sealed record Jumped(uint Tick, EntityId Actor) : ISimEvent;
public sealed record Landed(uint Tick, EntityId Actor, float Speed) : ISimEvent;
/// <summary>A hero has caught hold of a wall.</summary>
public sealed record TookHold(uint Tick, EntityId Hero) : ISimEvent;
/// <summary>A climber has a second or so left.</summary>
public sealed record ArmsTiring(uint Tick, EntityId Hero) : ISimEvent;
public sealed record GliderOpened(uint Tick, EntityId Hero) : ISimEvent;
public sealed record Dodged(uint Tick, EntityId Actor) : ISimEvent;
public sealed record Skidded(uint Tick, EntityId Mount) : ISimEvent;
public sealed record ChargeBegan(uint Tick, EntityId Mount, bool Launched) : ISimEvent;
public sealed record ChargeEnded(uint Tick, EntityId Mount, bool HitWall) : ISimEvent;
public sealed record FireLaid(uint Tick, Vector3 At) : ISimEvent;
/// <param name="Kind">The action or attack that made it, e.g. "skill.quake" or "slam".</param>
public sealed record Shockwave(uint Tick, Vector3 At, float Radius, string Kind) : ISimEvent;
public sealed record MountCalled(uint Tick, EntityId Hero, bool Answered) : ISimEvent;
public sealed record MountedUp(uint Tick, EntityId Hero, EntityId Mount, bool AtARun) : ISimEvent;
public sealed record Spat(uint Tick, EntityId From, EntityId Projectile) : ISimEvent;
public sealed record Splashed(uint Tick, Vector3 At, string Kind = "spit") : ISimEvent;
public sealed record Healed(uint Tick, EntityId Actor, int Amount, string Why) : ISimEvent;
public sealed record XpGained(uint Tick, EntityId Hero, int Amount, Vector3 At) : ISimEvent;
public sealed record LevelledUp(uint Tick, EntityId Hero, int Level) : ISimEvent;
public sealed record HeroReturned(uint Tick, EntityId Hero, string Why) : ISimEvent;
/// <summary>Asks to be put back at the campfire.</summary>
public sealed record Unstick : IHeroCommand;
public sealed record PackStirred(uint Tick, EntityId Enemy) : ISimEvent;
/// <summary>The button was understood but nothing could happen, such as a skill still cooling down.</summary>
public sealed record Refused(uint Tick, EntityId Hero, string Why) : ISimEvent;
/// <summary>A boss has entered a new phase, counted from 1.</summary>
public sealed record PhaseBegan(uint Tick, EntityId Enemy, int Phase) : ISimEvent;
/// <summary>A boss has lost its footing: by hard blows, or by running into something.</summary>
public sealed record Toppled(uint Tick, EntityId Enemy, float Seconds) : ISimEvent;
/// <summary>A wave runs out along the ground, or in from Range when its speed is below 0. Whoever stands on the ground when it passes is hit.</summary>
public sealed record RingLaid(uint Tick, Vector3 At, float Reach, float Speed, float Range) : ISimEvent;
/// <summary>Something will land here.</summary>
public sealed record GroundMarked(uint Tick, Vector3 At, float Radius, float Seconds) : ISimEvent;
/// <summary>Marked ground has been struck.</summary>
public sealed record Burst(uint Tick, Vector3 At, float Radius, string Kind = "goo") : ISimEvent;
/// <summary>The last of a pack from data has fallen.</summary>
public sealed record PackCleared(uint Tick, ContentId Pack) : ISimEvent;
/// <summary>A hero has reached a campfire and will wake here if knocked down.</summary>
public sealed record CampfireLit(uint Tick, EntityId Hero, ContentId Spot) : ISimEvent;
/// <summary>A strip of ground will be struck, from At in the direction of Yaw.</summary>
public sealed record LineMarked(uint Tick, EntityId Enemy, Vector3 At, float Yaw, float Length, float Width, float Seconds) : ISimEvent;
public sealed record LineStruck(uint Tick, Vector3 At, float Yaw, float Length, float Width) : ISimEvent;
/// <summary>The ground here goes on hurting for a while.</summary>
public sealed record PoolLaid(uint Tick, Vector3 At, float Radius, float Seconds, ContentId By) : ISimEvent;
public sealed record GuardBroken(uint Tick, EntityId Enemy) : ISimEvent;
/// <summary>One creature has stirred up its friends.</summary>
public sealed record FoesRoused(uint Tick, EntityId Enemy, float Radius) : ISimEvent;
/// <param name="Part">Its place in the creature's list of parts, or -1 when all of them are whole again.</param>
public sealed record PartBroken(uint Tick, EntityId Enemy, int Part) : ISimEvent;
public sealed record CalmingBegan(uint Tick, EntityId Hero, EntityId Beast) : ISimEvent;
/// <param name="Why">What broke the calm, in words for the player.</param>
public sealed record CalmingBroke(uint Tick, EntityId Hero, EntityId Beast, string Why) : ISimEvent;
/// <summary>A fraught beast has come back to itself. Counts like beating it, for experience, loot, quests and its pack.</summary>
public sealed record BeastCalmed(uint Tick, EntityId Beast, EntityId By) : ISimEvent;
