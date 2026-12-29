using System.Numerics;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Actors;

public sealed record Jumped(uint Tick, EntityId Actor) : ISimEvent;
public sealed record Landed(uint Tick, EntityId Actor, float Speed) : ISimEvent;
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
public sealed record Splashed(uint Tick, Vector3 At) : ISimEvent;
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
/// <summary>A wave runs out along the ground. Whoever stands on the ground when it passes is hit.</summary>
public sealed record RingLaid(uint Tick, Vector3 At, float Reach, float Speed, float Range) : ISimEvent;
/// <summary>Something will land here.</summary>
public sealed record GroundMarked(uint Tick, Vector3 At, float Radius, float Seconds) : ISimEvent;
/// <summary>Marked ground has been struck.</summary>
public sealed record Burst(uint Tick, Vector3 At, float Radius) : ISimEvent;
/// <summary>The last of a pack from data has fallen.</summary>
public sealed record PackCleared(uint Tick, ContentId Pack) : ISimEvent;
/// <summary>A hero has reached a campfire and will wake here if knocked down.</summary>
public sealed record CampfireLit(uint Tick, EntityId Hero, ContentId Spot) : ISimEvent;
