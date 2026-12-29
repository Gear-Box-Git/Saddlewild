using System.Numerics;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Combat;

/// <summary>What one class fights with: three swings or shots in turn, one for the saddle, and four skills. All numbers are in data/actions.</summary>
public sealed record ClassKit(HeroClass Class, ActionDef[] Combo, ActionDef Mounted, ActionDef[] Skills)
{
    /// <summary>How long the player may pause without starting the combo again.</summary>
    public const float ComboSeconds = 0.95f;
    /// <summary>Shoots, so it aims where the player looks rather than where they run.</summary>
    public bool Ranged => Combo[0].Shot is not null;

    public static ClassKit Load(IContentDb content, HeroClass c)
    {
        string w = c switch { HeroClass.Fletcher => "bow", HeroClass.Stormhand => "staff", HeroClass.Slipknife => "blades", _ => "mace" };
        ActionDef A(string id) => content.Get<ActionDef>(new(id));
        return new(c, [A($"attack.{w}.1"), A($"attack.{w}.2"), A($"attack.{w}.3")], A($"attack.{w}.mounted"), [.. ClassSkills.Slots[c].Select(A)]);
    }
}

/// <summary>A hero's shot has left the hand. The projectile itself is in SimContext.Projectiles.</summary>
public sealed record ShotLoosed(uint Tick, EntityId From, string Kind, Vector3 At, Vector3 Way) : ISimEvent;
/// <param name="Struck">True if it ended in a creature, false for ground or air.</param>
public sealed record ShotEnded(uint Tick, EntityId From, EntityId Shot, string Kind, Vector3 At, EntityId Struck) : ISimEvent;
/// <summary>One link of a lightning chain.</summary>
public sealed record Arced(uint Tick, EntityId From, Vector3 A, Vector3 B) : ISimEvent;
/// <summary>Gone from one place and standing in another in the same moment.</summary>
public sealed record Blinked(uint Tick, EntityId Actor, Vector3 A, Vector3 B) : ISimEvent;
