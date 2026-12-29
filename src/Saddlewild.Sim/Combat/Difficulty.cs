using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Combat;

public enum Difficulty : byte { Story, Gentle, Normal, Fierce }

/// <summary>What a difficulty does to one hero and their mount. Normal is exactly 1 and 1. Creatures, experience and loot are the same for everyone, so friends can each play at their own.</summary>
/// <param name="Taken">Multiplies damage this hero and their mount take.</param>
/// <param name="Dealt">Multiplies damage they deal.</param>
public sealed record DifficultyDef(ContentId Id, Difficulty Level, float Taken, float Dealt) : Content.IContentDef
{
    public static DifficultyDef Of(Content.IContentDb content, Hero h)
    {
        var all = content.All<DifficultyDef>(); for (int i = 0; i < all.Count; i++) if (all[i].Level == h.Difficulty) return all[i];
        throw new KeyNotFoundException($"No difficulty {h.Difficulty}");
    }
}

/// <summary>A player chooses how hard the world is on them.</summary>
public sealed record SetDifficulty(Difficulty To) : IHeroCommand;
