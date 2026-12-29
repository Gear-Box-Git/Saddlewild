using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Quests;

/// <summary>A quest is a set of facts, not a script position. A step is complete when its facts are true, however and in whatever order
/// they became true, so early kills, death, or a disconnect cannot break it.</summary>
/// <param name="Region">Where it belongs. Only for telling quests apart: no region is ever locked.</param>
public sealed record QuestDef(ContentId Id, string NameKey, bool Main, int Level, ContentId? Giver, IReadOnlyList<ContentId> NeedsQuests,
    IReadOnlyList<QuestStepDef> Steps, int RewardXp, ContentId? RewardLoot, Content.Region Region = Content.Region.MarrowFord) : Content.IContentDef;
public sealed record QuestStepDef(string TextKey, IReadOnlyList<FactGoal> Goals, bool AnyGoal, ContentId? MapLocation);
/// <param name="Fact">e.g. "killed.boss.tidemaw", "talked.npc.mara", "has.shard".</param>
public sealed record FactGoal(string Fact, int Count);

/// <summary>Counters per character, plus world facts owned by the host. Only ever goes up.</summary>
public interface IFactStore { int Get(string fact); void Add(string fact, int amount); }

/// <summary>One character's facts.</summary>
public sealed class FactBook : IFactStore
{
    readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal); readonly List<string> _new = [];
    /// <summary>Something is new, or the character has just been loaded, so quests need another look.</summary>
    public bool Changed { get; private set; } = true;
    public string[] TakeChanges() { string[] n = [.. _new]; _new.Clear(); Changed = false; return n; }
    public IReadOnlyDictionary<string, int> All => _counts;
    public int Get(string fact) => _counts.GetValueOrDefault(fact);
    public bool Has(string fact) => Get(fact) > 0;
    public void Add(string fact, int amount) 
    {
        if (amount <= 0) return;
        _counts[fact] = (int)Math.Min(int.MaxValue, (long)Get(fact) + amount); Changed = true; if (!_new.Contains(fact)) _new.Add(fact);
    }
    /// <summary>For a client, which hears each change from its host.</summary>
    public void Hear(string fact, int value) { if (value > Get(fact)) _counts[fact] = value; }
    /// <summary>Only for loading.</summary>
    public void Restore(IReadOnlyDictionary<string, int> facts) { _counts.Clear(); _new.Clear(); Changed = true; foreach (var (k, v) in facts) if (v > 0) _counts[k] = v; }
}
