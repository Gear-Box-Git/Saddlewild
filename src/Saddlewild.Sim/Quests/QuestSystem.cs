using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.Quests;

public sealed record FactRaised(uint Tick, EntityId Hero, string Fact, int Value) : IPersonalEvent;
public sealed record QuestStarted(uint Tick, EntityId Hero, ContentId Quest) : IPersonalEvent;
/// <param name="Step">How many steps are now complete.</param>
public sealed record QuestAdvanced(uint Tick, EntityId Hero, ContentId Quest, int Step) : IPersonalEvent;
public sealed record QuestCompleted(uint Tick, EntityId Hero, ContentId Quest) : IPersonalEvent;
/// <summary>Pins a quest to the screen. Only one in progress can be pinned.</summary>
public sealed record TrackQuest(ContentId Quest) : IHeroCommand;
public sealed record PlaceFound(uint Tick, EntityId Hero, ContentId Location) : IPersonalEvent;

/// <summary>Turns what happened into facts, and facts into quest progress. Runs last, so a quest, its reward and the facts behind it are always in the same save.</summary>
public sealed class QuestSystem : ISimSystem
{
    /// <summary>Same reach as experience: friends who were near share the credit.</summary>
    public const float ShareReach = 60;
    readonly IReadOnlyList<QuestDef> _quests; readonly IReadOnlyList<World.LocationDef> _places; readonly TalkSystem _talk;
    readonly Dictionary<ContentId, string> _killed, _visited;

    public QuestSystem(IContentDb content)
    {
        _quests = content.All<QuestDef>(); _places = content.All<World.LocationDef>(); _talk = new(content);
        _killed = content.All<EnemyDef>().ToDictionary(e => e.Id, e => "killed." + e.Id.Value); _visited = _places.ToDictionary(p => p.Id, p => "visited." + p.Id.Value);
    }
    public TalkSystem Talk => _talk;

    public void Step(SimContext ctx)
    {
        int count = ctx.Events.Count; for (int i = 0; i < count; i++) Note(ctx, ctx.Events[i]);
        for (int i = 0; i < ctx.Commands.Count; i++)
        {
            var (h, c) = ctx.Commands[i];
            if (c is AnswerTalk said) _talk.Answer(ctx, h, said);
            if (c is TrackQuest t) foreach (var q in _quests) if (q.Id == t.Quest && QuestLog.StateOf(q, h.Facts) == QuestState.Active) h.Tracked = q.Id.Value;
        }
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Hero h) continue;
            if ((ctx.Tick + h.Id.Value) % 30 == 0) Look(ctx, h);
            _talk.Step(ctx, h); h.Interact = false;
            if (h.Facts.Get(Facts.Level) < h.Level) h.Facts.Add(Facts.Level, h.Level - h.Facts.Get(Facts.Level));
            if (h.Facts.Changed) Settle(ctx, h);
        }
    }

    // ---- facts ----

    void Note(SimContext ctx, ISimEvent e)
    {
        switch (e)
        {
            case ActorDefeated d when ctx.Find(d.Actor) is Enemy foe:
                foreach (var a in ctx.Actors) if (a is Hero h && Vector3.Distance(h.Feet, foe.Feet) < ShareReach) { h.Facts.Add(_killed[foe.Def], 1); h.Facts.Add("killed.any", 1); if (h.Riding is not null) h.Facts.Add("killed.mounted", 1); }
                break;
            // A calmed beast counts as dealt with, so that a quest to clear the hares never asks for harm.
            case BeastCalmed c when ctx.Find(c.Beast) is Enemy foe:
                foreach (var a in ctx.Actors) if (a is Hero h && Vector3.Distance(h.Feet, foe.Feet) < ShareReach) { h.Facts.Add(_killed[foe.Def], 1); h.Facts.Add("killed.any", 1); h.Facts.Add("calmed." + foe.Def.Value, 1); h.Facts.Add("calmed.any", 1); }
                break;
            case PackCleared p:
                var den = ctx.Content.Get<PackDef>(p.Pack); foreach (var a in ctx.Actors) if (a is Hero h && Vector2.Distance(new(h.Feet.X, h.Feet.Z), den.Centre) < ShareReach) Once(ctx, h.Id, "cleared." + p.Pack.Value);
                break;
            case ActionStarted s: Did(ctx, s.Actor, s.Action.Value); break;
            case MountedUp m: Did(ctx, m.Hero, "mount_up"); break;
            case MountCalled c: Did(ctx, c.Hero, "whistle"); break;
            case LeaptOff l: Did(ctx, l.Player, "leap_off"); break;
            case Dodged d: Did(ctx, d.Actor, "dodge"); break;
            case DamageDealt { Source: DamageSource.SaddleSkill } d: Did(ctx, (ctx.Find(d.Hit.Attacker) as Mount)?.Rider?.Id ?? d.Hit.Attacker, "saddle_hit"); break;
            case ClimbEnded { Why: "top" } c when ctx.Find(c.Mount) is Mount { Rider: { } up }: Did(ctx, up.Id, "climb"); break;
            case MountFreed f when ctx.Find(f.Mount) is Mount m: Once(ctx, f.Player, "freed." + m.Kind.Kind.ToString().ToLowerInvariant()); break;
            case Foraged f when ctx.Find(f.Player) is Hero h: h.Facts.Add("foraged." + f.Food.Value, Math.Max(1, f.Count)); break;
            case MountTamed t when ctx.Find(t.Player) is Hero h: h.Facts.Add("tamed." + t.Mount.Kind.ToString().ToLowerInvariant(), 1); h.Facts.Add("tamed.any", 1); break;
        }
    }
    /// <summary>Things worth remembering once, such as the first charge. Not counted, so they cost nothing afterwards.</summary>
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Names = new();
    static void Once(SimContext ctx, EntityId who, string fact) { if (ctx.Find(who) is Hero h && !h.Facts.Has(fact)) h.Facts.Add(fact, 1); }
    static void Did(SimContext ctx, EntityId who, string what)
    {
        if (ctx.Find(who) is not Hero h) return;
        string fact = Names.GetOrAdd(what, static w => "did." + w); if (!h.Facts.Has(fact)) h.Facts.Add(fact, 1);
    }

    void Look(SimContext ctx, Hero h)
    {
        if (!h.Alive) return;
        if (h.Items?.Worn(Slots.Weapon) is { Cubes.Count: > 0 }) Once(ctx, h.Id, "did.place_cube");      // looked at, not heard of, so any way of getting there counts
        var at = new Vector2(h.Feet.X, h.Feet.Z);
        foreach (var p in _places)
        {
            if (Vector2.Distance(at, p.Centre) > p.FlatRadius + 4 || h.Facts.Has(_visited[p.Id])) continue;
            h.Facts.Add(_visited[p.Id], 1); ctx.Events.Add(new PlaceFound(ctx.Tick, h.Id, p.Id));
            // Riding out to see things is worth a couple of kills, or less once the place is easy.
            RewardSystem.Grant(ctx, h, Progression.Formulas.PlaceXp * Progression.Formulas.EnemyXp(Math.Min(h.Level, p.MaxLevel)), h.Centre);
        }
    }

    // ---- quests ----

    /// <summary>Finishing one quest may start or finish another, so this goes round until nothing changes.</summary>
    void Settle(SimContext ctx, Hero h)
    {
        bool again;
        do
        {
            again = false;
            foreach (var q in _quests)
            {
                var state = QuestLog.StateOf(q, h.Facts);
                if (state == QuestState.Offered && q.Giver is null) { h.Facts.Add(Facts.Started(q.Id), 1); state = QuestState.Active; }
                if (state != QuestState.Active) continue;
                string told = Facts.Told(q.Id); int step = QuestLog.StepOf(q, h.Facts), before = h.Facts.Get(told);
                // Told counts from one, so that zero means the start has not been announced.
                if (before == 0) { h.Facts.Add(told, 1); before = 1; ctx.Events.Add(new QuestStarted(ctx.Tick, h.Id, q.Id)); if (h.Tracked == "") h.Tracked = q.Id.Value; }
                if (step + 1 > before) { h.Facts.Add(told, step + 1 - before); if (step < q.Steps.Count) ctx.Events.Add(new QuestAdvanced(ctx.Tick, h.Id, q.Id, step)); }
                if (step < q.Steps.Count) continue;
                h.Facts.Add(Facts.Done(q.Id), 1); if (h.Tracked == q.Id.Value) h.Tracked = "";
                ctx.Events.Add(new QuestCompleted(ctx.Tick, h.Id, q.Id)); RewardSystem.Grant(ctx, h, q.RewardXp, h.Centre); if (q.RewardLoot is { } loot) LootSystem.GiveTable(ctx, h, loot, h.Level, h.Centre); again = true;
            }
            if (h.Level > h.Facts.Get(Facts.Level)) { h.Facts.Add(Facts.Level, h.Level - h.Facts.Get(Facts.Level)); again = true; }
        } while (again);
        foreach (string f in h.Facts.TakeChanges()) ctx.Events.Add(new FactRaised(ctx.Tick, h.Id, f, h.Facts.Get(f)));
    }
}
