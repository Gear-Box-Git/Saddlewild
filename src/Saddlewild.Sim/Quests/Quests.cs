using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Quests;

/// <summary>A quest is a set of facts, not a script position. A step is complete when its facts are true, however and in whatever order
/// they became true, so early kills, death, or a disconnect cannot break it.</summary>
public sealed record QuestDef(ContentId Id, string NameKey, bool Main, int Level, ContentId? Giver, IReadOnlyList<ContentId> NeedsQuests,
    IReadOnlyList<QuestStepDef> Steps, int RewardXp, ContentId? RewardLoot) : Content.IContentDef;
public sealed record QuestStepDef(string TextKey, IReadOnlyList<FactGoal> Goals, bool AnyGoal, ContentId? MapLocation);
/// <param name="Fact">e.g. "killed.boss.tidemaw", "talked.npc.mara", "has.shard".</param>
public sealed record FactGoal(string Fact, int Count);

/// <summary>Counters per character, plus world facts owned by the host. Only ever goes up.</summary>
public interface IFactStore { int Get(string fact); void Add(string fact, int amount); }
