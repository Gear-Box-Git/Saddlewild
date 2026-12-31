using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
namespace Saddlewild.Sim.Progression;

/// <summary>Where a hero's skill points have gone. It only keeps ranks: what a rank does belongs to the system that owns the skill.
/// Class nodes share the id of their skill, such as "skill.whirl". A specialisation has no rank: it comes with the weapon in hand. Ranks is what CharacterSave.SkillRanks stores.</summary>
public sealed class SkillBook
{
    readonly IContentDb _content; readonly Dictionary<string, int> _ranks = [];
    public HeroClass Class { get; }
    internal IContentDb Content => _content;
    public IReadOnlyDictionary<string, int> Ranks => _ranks;
    /// <summary>The nodes this class can see, in the order they are shown.</summary>
    public IReadOnlyList<SkillNodeDef> Nodes { get; }

    /// <param name="saved">Ranks from a save. Unknown nodes are dropped and high ranks lowered, so an old save still opens and its points come back.</param>
    public SkillBook(IContentDb content, HeroClass kind, IReadOnlyDictionary<string, int>? saved = null)
    {
        (_content, Class) = (content, kind);
        var slots = ClassSkills.Slots[kind];
        Nodes = [.. slots.Select(s => content.Get<SkillNodeDef>(new(s))), .. content.All<SkillNodeDef>().Where(n => n.Column != SkillColumn.Class && (n.For ?? kind) == kind).OrderBy(n => n.Column).ThenBy(n => n.Order)];
        if (saved is not null) foreach (var n in Nodes) if (n.Column != SkillColumn.Path && saved.TryGetValue(n.Id.Value, out int r) && r > 0) _ranks[n.Id.Value] = Math.Min(r, n.MaxRank);
    }

    public int Rank(ContentId node) => _ranks.GetValueOrDefault(node.Value);
    public int Rank(string node) => _ranks.GetValueOrDefault(node);
    /// <summary>What the ranks bought so far add to this skill.</summary>
    public SkillGain Gain(string node) { int r = Rank(node); if (r > 0) foreach (var n in Nodes) if (n.Id.Value == node) return n.Gain?.Times(r) ?? SkillGain.None; return SkillGain.None; }
    /// <summary>What one more rank brings, in words, or "" where the skill does not say.</summary>
    public string PerRank(SkillNodeDef n)
    {
        string key = n.NameKey + ".rank", t = _content.Text(key); if (n.Gain is not { } g || t == key) return "";
        static string P(float share) => MathF.Round(share * 100).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return t.Replace("{power}", P(g.Power), StringComparison.Ordinal).Replace("{cooldown}", P(g.Cooldown), StringComparison.Ordinal).Replace("{time}", P(g.Time), StringComparison.Ordinal).Replace("{reach}", P(g.Reach), StringComparison.Ordinal);
    }
    /// <summary>The specialisation this kind of weapon brings at this level, or null while it is too low.</summary>
    public SkillNodeDef? PathOf(WeaponFrameDef weapon, int level) { foreach (var n in Nodes) if (n.Id == weapon.Path) return level >= n.UnlockLevel ? n : null; return null; }
    /// <summary>The kind of weapon that brings a specialisation.</summary>
    public WeaponFrameDef WeaponFor(SkillNodeDef path) => _content.All<WeaponFrameDef>().First(f => f.Path == path.Id);
    /// <summary>Points spent.</summary>
    public int Spent { get { int n = 0; foreach (var r in _ranks.Values) n += r; return n; } }
    public int Left(int level) => Math.Max(0, Formulas.SkillPoints(level) - Spent);

    /// <summary>What a locked node still needs, or null when it is open.</summary>
    public string? Needs(SkillNodeDef n, int level)
    {
        if (!n.Works) return "Coming later";
        if (level < n.UnlockLevel) return $"Level {n.UnlockLevel}";
        if (n.NeedsNode is { } other && Rank(other) < n.NeedsRank) return $"Needs {_content.Text(_content.Get<SkillNodeDef>(other).NameKey)} {n.NeedsRank}";
        return null;
    }

    /// <summary>Why one more rank cannot be bought, or null when it can.</summary>
    public string? CannotRaise(SkillNodeDef n, int level)
    {
        if (!Nodes.Contains(n)) return "Another class's skill";
        if (Needs(n, level) is { } needs) return needs;
        if (n.Column == SkillColumn.Path) return $"Comes with a {_content.Text(WeaponFor(n).NameKey).ToLowerInvariant()}";
        if (Rank(n.Id) >= n.MaxRank) return "As good as it gets";
        return Left(level) < 1 ? "No skill points left" : null;
    }

    /// <summary>Spends a point. Returns why not, or null when done.</summary>
    public string? Raise(ContentId node, int level)
    {
        var n = _content.Get<SkillNodeDef>(node); if (CannotRaise(n, level) is { } why) return why;
        _ranks[node.Value] = Rank(node) + 1; return null;
    }

    /// <summary>Copies a rank the host sent. The index is a place in Nodes.</summary>
    internal void Set(int index, int rank) { if (index >= Nodes.Count) return; var n = Nodes[index]; if (rank <= 0 || n.Column == SkillColumn.Path) _ranks.Remove(n.Id.Value); else _ranks[n.Id.Value] = Math.Min(rank, n.MaxRank); }

    /// <summary>Gives every point back. Free, but only by a campfire, which the caller checks.</summary>
    public void Respec() => _ranks.Clear();
}

/// <summary>Spend one skill point.</summary>
public sealed record RaiseSkill(ContentId Node) : IHeroCommand;
/// <summary>Take every skill point back.</summary>
public sealed record Respec : IHeroCommand;

/// <summary>Skill choices, checked by whoever runs the world. A menu calls Do on its own hero to show the answer at once.</summary>
public static class SkillOrders
{
    public const float CampfireReach = 9;
    public static bool ByCampfire(Actors.Hero h) => System.Numerics.Vector3.Distance(h.Feet, h.Campfire) < CampfireReach;
    internal static void Step(SimContext ctx) { foreach (var (h, c) in ctx.Commands) Do(h, c); }
    /// <returns>Why it was refused, or null.</returns>
    public static string? Do(Actors.Hero h, IHeroCommand c)
    {
        if (h.Skills is not { } book) return null;
        switch (c)
        {
            case RaiseSkill r: return book.Nodes.Any(n => n.Id == r.Node) ? book.Raise(r.Node, h.Level) : "Another class's skill";
            case Respec: if (!ByCampfire(h)) return "Sit by a campfire to take your points back"; book.Respec(); return null;
            default: return null;
        }
    }
}
