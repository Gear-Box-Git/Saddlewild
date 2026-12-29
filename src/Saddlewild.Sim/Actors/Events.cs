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
