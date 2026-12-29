using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Quests;

/// <summary>Locked = an earlier quest comes first; Offered = someone will give it to you; a quest without a giver starts by itself.</summary>
public enum QuestState : byte { Locked, Offered, Active, Done }
public readonly record struct GoalView(FactGoal Goal, int Have) { public bool Met => Have >= Goal.Count; }
/// <param name="Step">The first step not yet complete, or the number of steps when all are.</param>
/// <param name="Goals">Of that step. Empty when the quest is done.</param>
/// <param name="Known">What the hero knows, for finding people who move about.</param>
public sealed record QuestView(QuestDef Def, QuestState State, int Step, IReadOnlyList<GoalView> Goals, IFactStore? Known = null)
{
    public QuestStepDef? Now => Step < Def.Steps.Count ? Def.Steps[Step] : null;
}

/// <summary>Names of the facts the engine itself writes. Content may use any other name.</summary>
public static class Facts
{
    public const string Level = "level";
    public static string Started(ContentId quest) => "quest.started." + quest.Value;
    public static string Done(ContentId quest) => "quest.done." + quest.Value;
    /// <summary>How many steps the player has been told are complete. Only for announcing; progress itself is always worked out afresh.</summary>
    public static string Told(ContentId quest) => "quest.steps." + quest.Value;
}

/// <summary>Works out where every quest stands from facts alone. Nothing here is stored, so there is no quest state to break.</summary>
public static class QuestLog
{
    public static QuestState StateOf(QuestDef q, IFactStore f)
    {
        if (f.Get(Facts.Done(q.Id)) > 0) return QuestState.Done;
        if (f.Get(Facts.Started(q.Id)) > 0) return QuestState.Active;
        foreach (var need in q.NeedsQuests) if (f.Get(Facts.Done(need)) == 0) return QuestState.Locked;
        return QuestState.Offered;
    }
    public static bool Complete(QuestStepDef s, IFactStore f)
    {
        foreach (var g in s.Goals) if (f.Get(g.Fact) >= g.Count == s.AnyGoal) return s.AnyGoal;
        return !s.AnyGoal;
    }
    public static int StepOf(QuestDef q, IFactStore f)
    {
        for (int i = 0; i < q.Steps.Count; i++) if (!Complete(q.Steps[i], f)) return i;
        return q.Steps.Count;
    }
    public static QuestView View(QuestDef q, IFactStore f)
    {
        var state = StateOf(q, f); int step = state == QuestState.Done ? q.Steps.Count : StepOf(q, f);
        return new(q, state, step, step >= q.Steps.Count ? [] : [.. q.Steps[step].Goals.Select(g => new GoalView(g, Math.Min(g.Count, f.Get(g.Fact))))], f);
    }
    /// <summary>Main quests first, then by level.</summary>
    public static IReadOnlyList<QuestView> All(IContentDb content, IFactStore f) =>
        [.. content.All<QuestDef>().OrderBy(q => !q.Main).ThenBy(q => q.Level).ThenBy(q => q.Id.Value, StringComparer.Ordinal).Select(q => View(q, f))];

    /// <summary>Where the present step sends the player, east and south in metres: to the person who has to be spoken to, the pack that has to be beaten, or else the place it names.</summary>
    public static System.Numerics.Vector2? Where(IContentDb content, QuestView v)
    {
        foreach (var g in v.Goals) if (!g.Met && Teller(content, g.Goal.Fact, v.Known) is { } n) return n.At(content);
        foreach (var g in v.Goals) if (!g.Met && Den(content, g.Goal.Fact, v.Now?.MapLocation, v.Known) is { } den) return den.Centre;
        return v.Now?.MapLocation is { } l ? content.Get<World.LocationDef>(l).Centre : null;
    }
    /// <summary>The pack a fact is about: the one to clear, or the easiest that holds a creature rarer than a plain snapper. With a place given, packs there come first, and packs the hero has not beaten yet come before those that may not be back.</summary>
    public static PackDef? Den(IContentDb content, string fact, ContentId? place, IFactStore? known = null)
    {
        if (fact.StartsWith("cleared.", StringComparison.Ordinal)) return content.Get<PackDef>(new(fact[8..]));
        if (!fact.StartsWith("killed.enemy.", StringComparison.Ordinal) || fact == "killed.enemy.snapper") return null;
        return content.All<PackDef>().Where(p => p.Members.Contains(fact[7..])).OrderBy(p => known?.Get("cleared." + p.Id.Value) > 0).ThenBy(p => place is { } at && p.Location != at).ThenBy(p => p.Level).FirstOrDefault();
    }
    /// <summary>The person whose words make this fact true, if anyone's do. Somebody who has moved is two people with one name: the one who is there now is meant.</summary>
    public static NpcDef? Teller(IContentDb content, string fact, IFactStore? known = null)
    {
        NpcDef? away = null;
        foreach (var t in content.All<TalkDef>()) foreach (var n in t.Nodes) if (n.Facts?.Contains(fact) == true) { var who = content.Get<NpcDef>(t.Npc); if (known is null || When.All(who.When, known)) return who; away ??= who; }
        return away;
    }

    /// <summary>Whether a quest under way now asks for this pack to be beaten, or for one of the creatures in it.</summary>
    public static bool AsksFor(IContentDb content, PackDef p, IFactStore f)
    {
        foreach (var q in content.All<QuestDef>())
        {
            if (StateOf(q, f) != QuestState.Active || StepOf(q, f) is var i && i >= q.Steps.Count) continue;
            foreach (var g in q.Steps[i].Goals)
                if (f.Get(g.Fact) < g.Count && (g.Fact == "cleared." + p.Id.Value || g.Fact.StartsWith("killed.", StringComparison.Ordinal) && p.Members.Contains(g.Fact[7..]) || g.Fact.StartsWith("calmed.", StringComparison.Ordinal) && p.Members.Contains(g.Fact[7..]))) return true;
        }
        return false;
    }
    /// <summary>Who gives a quest now: its giver or, once they have moved on, the same person where they stand today.</summary>
    public static NpcDef? Giver(IContentDb content, QuestDef q, IFactStore known)
    {
        if (q.Giver is not { } id || content.Get<NpcDef>(id) is not { } usual) return null; if (When.All(usual.When, known)) return usual;
        foreach (var t in content.All<TalkDef>()) if (t.Nodes.Any(n => n.Starts == q.Id) && content.Get<NpcDef>(t.Npc) is var now && When.All(now.When, known)) return now;
        return usual;
    }

    /// <summary>The quest to show on screen: the one the player pinned while it is active, otherwise the first active one.</summary>
    public static QuestView? Tracked(IContentDb content, IFactStore f, string pinned)
    {
        var active = All(content, f).Where(v => v.State == QuestState.Active).ToList();
        return active.Find(v => v.Def.Id.Value == pinned) ?? active.FirstOrDefault();
    }
}

public static class Words
{
    /// <summary>The wording for a key, or the key itself so that a gap can be seen. A test finds gaps in quests and conversations.</summary>
    public static string Of(IContentDb content, string key)
    {
        try { return content.Get<TextDef>(new(key)).Text; } catch (KeyNotFoundException) { return key; }
    }
}
