using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Mounts;

/// <summary>What a wild mount is doing, for drawing it and for the words on the trust card.</summary>
public enum WildMood : byte { Trapped, Grazing, Watching, Startled, Coming, Testing, Eating }

/// <summary>The part of a mount's state that matters only while nobody owns it. Players who joined are told Trust, Mood and Suitor.</summary>
public sealed class WildState
{
    public WildMood Mood = WildMood.Grazing;
    /// <summary>0 to 4. The whole number is what has been won for good; the rest is the part being won now.</summary>
    public float Trust;
    /// <summary>Whoever won the trust so far.</summary>
    public Hero? Suitor;
    public Vector3 Home, GoTo, From; public float Wait, Startled, Eating, OfferFor; public bool Offering;
    /// <summary>The pack that must be beaten before a snare can be opened; 0 for none.</summary>
    public int Guards;
    public int Parts => (int)(Trust + 0.0001f);
}

/// <summary>Something to pick, such as a pepper bush. It goes when picked and grows back later.</summary>
/// <param name="Food">The item it gives.</param>
public sealed record ForageDef(ContentId Id, ContentId Food, int Count) : Content.IContentDef;
/// <summary>A few of one kind growing round a place, wherever there is dry, open ground.</summary>
public sealed record PatchDef(ContentId Id, ContentId Forage, Vector2 Centre, int Count = 4, float Radius = 9) : Content.IContentDef;
/// <summary>A place where wild mounts live, with their food growing nearby. They are only there while someone is near.</summary>
/// <param name="Homes">One mount at each, in metres.</param>
/// <param name="Breeds">The breed at each home, in the same order. Without it, the common one.</param>
public sealed record WildDef(ContentId Id, ContentId Mount, int Level, IReadOnlyList<System.Numerics.Vector2> Homes, ContentId Forage, IReadOnlyList<System.Numerics.Vector2> Bushes, IReadOnlyList<int>? Breeds = null) : Content.IContentDef;

/// <summary>How one kind of mount wins trust. Four parts, each a different test of keeping still.</summary>
/// <param name="Seconds">How long each part takes before it comes to eat.</param>
/// <param name="Nocturnal">Wild ones are only there at night.</param>
/// <param name="KindKey">Text key for what it is good for, in a word: Runner, Climber.</param>
public sealed record TamingDef(ContentId Id, string KindKey, IReadOnlyList<float> Seconds, float NoticeRange, float FleeSpeed, bool Nocturnal = false) : Content.IContentDef;

public sealed record MountFreed(uint Tick, EntityId Player, EntityId Mount) : ISimEvent;
public sealed record MountStartled(uint Tick, EntityId Mount, EntityId Player, string Why) : ISimEvent;
public sealed record FoodOffered(uint Tick, EntityId Player, EntityId Mount) : ISimEvent;
/// <param name="Why">Empty when it ended well.</param>
public sealed record OfferEnded(uint Tick, EntityId Player, EntityId Mount, string Why) : ISimEvent;
/// <summary>It has eaten from the player's hand. Parts counts from 1 to 4.</summary>
public sealed record TrustGained(uint Tick, EntityId Player, EntityId Mount, int Parts) : ISimEvent;
public sealed record Foraged(uint Tick, EntityId Player, ContentId Food, int Count, Vector3 At) : ISimEvent;
/// <summary>Too hurt to go on: it runs clear, rests and comes back. Mounts never die.</summary>
public sealed record MountRetreated(uint Tick, EntityId Mount, float Seconds) : ISimEvent;
public sealed record MountRecovered(uint Tick, EntityId Mount) : ISimEvent;
/// <summary>It cannot reach its hero and has sat down to wait.</summary>
public sealed record MountWaits(uint Tick, EntityId Mount) : ISimEvent;
