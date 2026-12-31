using System.Numerics;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Actors;

public enum Side : byte { Heroes, Beasts }

/// <summary>Live state of anything that moves. Owned by the host's SimWorld; the client only reads it.</summary>
public abstract class Actor
{
    public EntityId Id; public ContentId Def; public Side Side;
    public int Level = 1, Health = 1, MaxHealth = 1; public float Armour;
    /// <summary>Feet and Yaw are for this tick, Prev for the last one, so drawing can blend between them.</summary>
    public Vector3 Feet, PrevFeet, Velocity; public float Yaw, PrevYaw;
    public float HalfWidth = 0.35f, Height = 1.6f;
    public bool Grounded, InWater; public float StaggerLeft, SafeLeft;
    public ActionRun Action;

    /// <summary>Still able to act and be fought. A calmed beast is not, although it has its health.</summary>
    public virtual bool Alive => Health > 0;
    public Vector3 Forward => Angles.Forward(Yaw);
    public Vector3 Centre => Feet + new Vector3(0, Height * 0.5f, 0);
    public void Place(Vector3 feet, float yaw) { Feet = PrevFeet = feet; Yaw = PrevYaw = yaw; Velocity = Vector3.Zero; }
}

/// <summary>An action in progress. Phases run windup, active, recovery.</summary>
public struct ActionRun
{
    public ActionDef? Def; public float Time; public int Struck; public uint StartTick; public bool Released; public List<EntityId>? HitIds;
    public readonly ActionPhase Phase => Def is null ? ActionPhase.None : Time < Def.Windup ? ActionPhase.Windup
        : Time < Def.Windup + Def.Active ? ActionPhase.Active : Time < Def.Windup + Def.Active + Def.Recovery ? ActionPhase.Recovery : ActionPhase.None;
    public readonly bool Running => Def is not null;
}

public sealed class Hero : Actor
{
    public HeroClass Class; public string Name = "Hero"; public long Xp;
    /// <summary>Where the skill points went. Set as soon as the hero is made.</summary>
    public Progression.SkillBook? Skills;
    WeaponFrameDef? _weapon; ContentId? _weaponOf;
    /// <summary>The kind of weapon in hand. It decides the attacks and the specialisation. Read from Look, which every machine knows.</summary>
    public WeaponFrameDef Weapon { get { if (_weapon is { } known && _weaponOf == Look?.Weapon) return known; _weaponOf = Look?.Weapon; return _weapon = WeaponFrameDef.Of(Skills?.Content ?? ContentDb.Load(), _weaponOf, Class); } }
    /// <summary>The specialisation this hero has now, or null below level 10.</summary>
    public Progression.SkillNodeDef? Path => Skills?.PathOf(Weapon, Level);
    /// <summary>What that specialisation adds, or nothing if it is another one.</summary>
    public Progression.SkillGain PathGain(string id) => Weapon.Path.Value == id && Path is { Gain: { } g } ? g : Progression.SkillGain.None;
    public int SaddleStrike => Skills?.Rank("riding.saddle_strike") ?? 0;
    public InputFrame Input; public Buttons Previous, Buffered; public float BufferLeft;
    public readonly float[] Cooldowns = new float[4];
    public float DodgeLeft, DodgeWait, Coyote, AimYaw, RallyLeft, HealLeft, DefeatedLeft, SinceHurt = 99, LeapPower; public Vector3 DodgeDirection;
    /// <summary>A skill is carrying the hero (or their mount) along at this velocity.</summary>
    public Vector3 Rush; public float RushLeft;
    /// <summary>Seconds left out of sight, with a hawk's eye, and under their own healing rain.</summary>
    public float HiddenLeft, HawkLeft, RainLeft;
    /// <summary>How fresh the arms are for climbing, 0 to 1.</summary>
    public float Arms = 1;
    /// <summary>Seconds after a climb in which a wall is caught without a jump. The arms do not rest until it is over.</summary>
    public float ClimbOn; public bool Climbing, Gliding;
    public int Combo; public float ComboLeft; public bool Leaping, JumpHeld; public int Potions = 3;
    public Mount? Riding;
    /// <summary>1 while riding behind a friend, on their mount. 0 on foot or in your own saddle.</summary>
    public byte Seat;
    public Mount? Companion; public float WantsMount;
    public Vector3 Campfire, LastSafe;
    /// <summary>True for the one tick the Interact button is pressed. Whichever system uses the press sets it back to false.</summary>
    public bool Interact;
    /// <summary>1 for the one tick the next mount is asked for, -1 for the last one.</summary>
    public sbyte Swap;
    /// <summary>Every mount this hero has tamed, at most four.</summary>
    public readonly List<MountRecord> Stable = [];
    public EntityId Focus;
    /// <summary>Seconds left in which a friend can help this fallen hero up, and how far along that is, 0 to 1.</summary>
    public float DownLeft, Help;
    /// <summary>The lowest and highest level in the company near by, or 0 when nobody is of another level.</summary>
    public int PartyLow, PartyHigh;
    /// <summary>The level this hero fights a creature at. Alone it is their own. In mixed company it moves towards the creature's, no further than the company's levels reach.</summary>
    public int LevelAgainst(int foe) => PartyHigh == 0 ? Level : Math.Clamp(foe, Math.Min(PartyLow, Level), Math.Max(PartyHigh, Level));
    /// <summary>What a reward from a creature or place of some level is worth to this hero: in mixed company, and in the Far Reach where anyone may ride out as far as they dare, never far above their own.</summary>
    public int RewardLevel(int from) => PartyHigh != 0 ? Math.Min(from, Level + 3) : World.FarLand.Holds(Feet.X) ? Math.Min(from, Level + 5) : from;
    /// <summary>What is left of a lunge towards a target, or negative without one.</summary>
    public float LungeGap = -1;
    /// <summary>Chosen by this player. See DifficultyDef.</summary>
    public Difficulty Difficulty = Difficulty.Normal;
    public float DamageBonus => (RallyLeft > 0 ? 1.2f : 1f) * (HawkLeft > 0 ? HeroSystem.HawkBonus : 1);
    /// <summary>The number of the last command the host has handled.</summary>
    public uint LastCommand;
    /// <summary>Everything this character has ever done that a quest or a conversation may ask about.</summary>
    public readonly Quests.FactBook Facts = new();
    /// <summary>Which character file this is, and the quest pinned to the screen, or "".</summary>
    public Guid Character; public string Tracked = "";
    /// <summary>Null for other players' heroes in a world you have joined.</summary>
    /// <summary>The last thing eaten, and how many seconds it still helps.</summary>
    public ItemDef? Meal; public float MealLeft;
    public Inventory? Items; public HeroGear Gear; public WeaponLook? Look;
    /// <summary>How fast attacks run; 1 is normal.</summary>
    public float Pace => 1 + Gear.Speed;
    /// <summary>Raw damage of a blow of power 1, with gear counted.</summary>
    public float HitPower(DamageSource source) =>
        (float)Formulas.WeaponPower(Level) * (1 + Gear.Damage) * (source is DamageSource.SaddleSkill or DamageSource.Mount ? 1 : 1 + Gear.Copper) * (Riding is not null || source is DamageSource.SaddleSkill or DamageSource.LeapOff or DamageSource.Mount ? 1 + Gear.Mounted : 1);
    public Quests.TalkPlace Talk;
    public bool Bracing => Action.Def is { } d && d.Id.Value == "skill.brace" && Action.Phase == ActionPhase.Active;
}

public sealed class Mount : Actor
{
    public required MountDef Kind; public required RideTuning Tuning;
    public MountState State = MountState.Following; public Hero? Owner; public Hero? Rider;
    /// <summary>A friend in the second seat. Rider is always whoever steers.</summary>
    public Hero? Passenger;
    public float Meter = 1, YawRate, Speed, ChargeWindup, ChargeLeft, FireTimer, RunOn, StuckFor, BiteWait; public bool Skidding, WarnedLow;
    /// <summary>For flyers: beats left, the wait before the next, how long it has rested on water, and what a dive is aimed at and from how high.</summary>
    public int Wingbeats; public float BeatWait, FloatFor, DropFrom; public EntityId DropMark;
    public readonly List<EntityId> ChargeHits = [];
    public MountDoing Doing;
    /// <summary>Seconds a Shell Wall has been up.</summary>
    public float ShellFor;
    /// <summary>What bond, tack and skills add. Kits use Gear.Rush for their skill.</summary>
    public MountGear Gear;
    /// <summary>The tack it is drawn with.</summary>
    public TackLook Look = TackLook.Plain;
    internal TackLook? LookTold;
    public float RunSpeed => Kind.RunSpeed * (1 + Gear.Speed);
    public float SwimSpeed => Kind.SwimSpeed * (1 + Gear.Speed);
    /// <summary>A rush moved it this tick.</summary>
    public bool Rushed;
    public float RetreatLeft, SinceHurt = 99;
    /// <summary>Which record in the owner's stable this is.</summary>
    public Guid Record;
    /// <summary>0 to 3; see BreedDef.</summary>
    public byte Breed;
    /// <summary>Null once somebody owns it.</summary>
    public WildState? Wild;
    public bool Charging => ChargeLeft > 0;
}

public enum EnemyMood : byte { Idle, Alert, Fight, Return, Defeated, Calm }

public sealed class Enemy : Actor
{
    public required EnemyDef Kind; public EnemyMood Mood; public Vector3 Home, WanderTo; public int Pack;
    public Hero? Target; public AttackDef? Attack; public float AttackTime, Wait, AttackWait, OrbitSign = 1, GoneFor, BurnTick; public bool Struck, Tumbling;
    /// <summary>Held to the spot, and wet through, until these ticks.</summary>
    public uint PinnedUntil, SoakedUntil;
    /// <summary>How many heroes its health allows for, and its health against one.</summary>
    public int Crowd = 1, HealthAlone;
    public Vector3 AttackDirection;
    public AttackDef? LastAttack; public int Phase = 1, Sent; public float Poise, Roar, Blocked, Detour, Lost;
    public bool Boss => Kind.Rank == EnemyRank.Boss;
    public override bool Alive => Health > 0 && Mood != EnemyMood.Calm;
    /// <summary>When each of its attacks may be used again. Made on first use.</summary>
    public uint[]? ReadyAt;
    /// <summary>What it must do next: a follow-up, or the opening of a phase.</summary>
    public AttackDef? Next;
    /// <summary>Where the attack under way will land, once that is settled.</summary>
    public Vector3 Spot; public bool Aimed;
    /// <summary>Shield up, what is left of it, and seconds until it is raised again.</summary>
    public bool Guarding; public float GuardLeft, GuardDown;
    /// <summary>Seconds left of a friend's encouragement, and how much harder it hits meanwhile.</summary>
    public float Roused, Boost;
    /// <summary>One bit for each part that has been broken off, and the damage each has taken.</summary>
    public byte Broken; public int[]? Wear;
    /// <summary>How calm a fraught beast is, 0 to 1, and who is humming to it.</summary>
    public float Calm, HummedFor; public Hero? Soother;
    /// <summary>Someone is humming to it. Also known on a joined machine.</summary>
    public bool Hummed;
    /// <summary>Under the ground, where nothing can touch it.</summary>
    public bool Buried => Attack is { Style: AttackStyle.Burrow } a && AttackTime >= a.Windup && AttackTime < a.Windup + a.Active;
    public bool Has(string? part) { if (part is null || Kind.Parts is null) return true; for (int i = 0; i < Kind.Parts.Count; i++) if (Kind.Parts[i].Name == part) return (Broken & 1 << i) == 0; return true; }
}

/// <summary>A wave along the ground, running outwards, or closing in when its speed is below 0. It is gone at Most.</summary>
public sealed class Ring { public Vector3 At; public float Reach, Speed, Most, Power, Knock; public EntityId From; public readonly List<EntityId> Hit = []; }

/// <summary>Ground that goes on hurting heroes who stand on it.</summary>
public sealed class Pool { public Vector3 At; public float Radius, Life, Power; public EntityId From; }

/// <summary>A bush or the like that can be picked.</summary>
public sealed class Forage : Actor { public required ForageDef Kind; }

public sealed class Projectile { public EntityId Id, From; public Vector3 At, Previous, Velocity; public float Power, Radius = 0.35f, Life = 4; public float Knock, Launch, Stagger = 0.15f, Fall = 12;
    /// <summary>What it looks like: "spit", "arrow", "bolt", "knife"...</summary>
    public string Kind = "spit";
    /// <summary>Shot by a hero. HeroSystem moves these; EnemySystem moves the rest.</summary>
    public bool ByHero; public float Seek, Burst, Pin; public int Through; public EntityId Mark; public Combat.DamageSource Source; public List<EntityId>? Struck;
    /// <summary>Metres around the landing that are hit too, for creatures' shots. 0 hits only what it touches.</summary>
    public float Blast, Linger, LingerPower; public string Attack = ""; }

/// <summary>Burning ground left by a charge.</summary>
public sealed class Hazard { public Vector3 At; public float Radius = 0.9f, Life = 3, Power; public EntityId From; }

public static class Angles
{
    public static Vector3 Forward(float yaw) => new(-MathF.Sin(yaw), 0, -MathF.Cos(yaw));
    public static float Of(in Vector3 d) => MathF.Atan2(-d.X, -d.Z);
    public static float Wrap(float a) { a = (a + MathF.PI) % MathF.Tau; if (a < 0) a += MathF.Tau; return a - MathF.PI; }
    public static float Towards(float from, float to, float most) { float d = Wrap(to - from); return Wrap(from + Math.Clamp(d, -most, most)); }
    public static float Approach(float from, float to, float most) => from + Math.Clamp(to - from, -most, most);
    public static Vector3 Approach(in Vector3 from, in Vector3 to, float most) { var d = to - from; float l = d.Length(); return l <= most || l < 1e-6f ? to : from + d * (most / l); }
    public static Vector3 Flat(in Vector3 v) => v with { Y = 0 };
    public static Vector3 FlatUnit(in Vector3 v, in Vector3 otherwise) { var f = Flat(v); float l = f.Length(); return l < 1e-4f ? otherwise : f / l; }
}
