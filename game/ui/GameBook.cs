using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.After;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Net;
using Saddlewild.Sim.Progression;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Ui;

/// <summary>Lets the menus read the hero being played.</summary>
public sealed class GameBook(ISession session) : IBook
{
    Hero Me => session.Me!;
    public HeroClass Class => Me.Class; public int Level => Me.Level; public SkillBook Skills => Me.Skills!; public bool ByCampfire => SkillOrders.ByCampfire(Me);
    public string? Raise(ContentId node) => Ask(new RaiseSkill(node)); public string? Respec() => Ask(new Respec());
    /// <summary>Answers at once, even while the world is paused. In a friend's world the host is asked as well, and has the last word.</summary>
    string? Ask(IHeroCommand order) { string? why = SkillOrders.Do(Me, order); if (why is null && session is NetClient) session.Do(order); return why; }
    public Inventory Items => Me.Items!;
    /// <summary>In your own world this is done here and now, as the world may be paused. In a friend's world the session shows it at once and asks the host.</summary>
    public string? Ask(ItemOrder order)
    {
        if (Items.WhyNot(order) is { } no) return char.ToUpperInvariant(no[0]) + no[1..]; if (session is NetClient) session.Do(order); else { Items.Do(order); HeroStats.Refresh(Me); } return null;
    }
    public IReadOnlyList<RecipeDef> Recipes => Db.All<RecipeDef>(); public (ItemDef What, float Left)? Meal => Me.Meal is { } m ? (m, Me.MealLeft) : null;
    public IReadOnlyList<MountRecord> Mounts => Me.Stable; public Guid WithMe => Me.Companion?.Record ?? default; public int TackSkill => MountCare.Rank(Me, "riding.tack");
    public BreedDef Breed(MountRecord m) => MountRules.BreedOf(Db, m.Kind, m.Breed); public MountDef? Kind(MountRecord m) => MountRules.DefOf(Db, m.Kind); public (MountGear, float) GearOf(MountRecord m) => MountCare.GearOf(Me, m); public ItemInstance? Worn(MountRecord m, string slot) => MountCare.Worn(Me, m, slot);
    /// <summary>Alone, the world is paused and this is done at once. With friends in it the world runs on, and the order takes its turn.</summary>
    public string? Ask(MountOrder order)
    {
        string? no = MountCare.WhyNot(Me, order); if (no is null) { if (session is NetHost { IsOpen: false }) no = session.World!.Stable.Do(session.World.Context, Me, order); else session.Do(order); }
        return no is null ? null : char.ToUpperInvariant(no[0]) + no[1..];
    }
    public MapFacts Map
    {
        get
        {
            var w = session.World!; static System.Numerics.Vector2 At(Actor a) => new(a.Feet.X, a.Feet.Z); var q = QuestLog.Tracked(Db, Me.Facts, Me.Tracked);
            return new(w.Terrain.Generator as ReachGenerator ?? new(), w.Terrain.Seed, At(Me), Me.Yaw, [.. w.Context.Actors.OfType<Hero>().Where(h => h != Me).Select(h => (h.Name, At(h)))], q is not null && QuestLog.Where(Db, q) is { } to ? (Words.Of(Db, q.Def.NameKey), to) : null, Db.All<LocationDef>(), Db.All<BreedDef>(), l => Me.Facts.Get("visited." + l.Id.Value) > 0);
        }
    }
    IContentDb Db => session.World!.Context.Content;
    public string NoPages => "People you meet will ask for help. What they ask is kept here, so you can leave it and come back.";
    /// <summary>Quests under way, done, or on offer. Steps still to come are not told.</summary>
    public IReadOnlyList<JournalPage> Pages => [.. PagesOf(Db, Me.Facts, Me.Tracked), .. RecordsOf(Db, Me.Facts)];
    public static IReadOnlyList<JournalPage> PagesOf(IContentDb db, IFactStore facts, string pinned)
    {
        var all = new List<JournalPage>(); string? following = QuestLog.Tracked(db, facts, pinned)?.Def.Id.Value;
        foreach (var v in QuestLog.All(db, facts))
        {
            var d = v.Def; if (v.State == QuestState.Locked || v.State == QuestState.Offered && d.Giver is null) continue;
            var steps = new List<JournalStep>(); string about = "";
            if (v.State == QuestState.Offered) { var who = db.Get<NpcDef>(d.Giver!.Value); about = $"{Words.Of(db, who.NameKey)} has something to ask you, at {Words.Of(db, db.Get<LocationDef>(who.Place ?? db.Get<SpotDef>(who.Spot!.Value).Location).NameKey)}."; }
            else for (int i = 0; i <= Math.Min(v.Step, d.Steps.Count - 1); i++)
                {
                    bool now = i == v.Step; int have = now ? 0 : 1, need = 1;
                    // One goal shows its count; several show how many are met. When any one will do there is nothing to count.
                    if (now && !d.Steps[i].AnyGoal) (have, need) = v.Goals.Count == 1 ? (v.Goals[0].Have, v.Goals[0].Goal.Count) : (v.Goals.Count(g => g.Met), v.Goals.Count);
                    steps.Add(new(Words.Of(db, d.Steps[i].TextKey), !now, now, have, need));
                }
            all.Add(new(d.Id.Value, Words.Of(db, d.NameKey), about, d.Main, d.Level, v.State switch { QuestState.Offered => PageState.Offered, QuestState.Active => PageState.Active, _ => PageState.Done }, d.Id.Value == following, steps, d.RewardXp));
        }
        return all;
    }
    /// <summary>Medals, tolls and leagues. A race or a bell not yet found is only hinted at, and a page with nothing on it is left out.</summary>
    public static IReadOnlyList<JournalPage> RecordsOf(IContentDb db, IFactStore f)
    {
        var all = new List<JournalPage>(); string W(string k) => Words.Of(db, k); string At(ContentId l) => W(db.Get<LocationDef>(l).NameKey);
        void Page(string id, string title, string about, List<JournalStep> steps) => all.Add(new("record." + id, title, about, false, 0, PageState.Record, false, steps, 0));
        var races = new List<JournalStep>(); int medals = 0;
        foreach (var r in db.All<RaceDef>())
        {
            var medal = (Medal)f.Get(r.MedalFact); if (medal > 0) medals++; bool found = f.Get("visited." + r.Start.Value) > 0;
            races.Add(new(!found ? $"Somewhere in {W("region." + db.Get<LocationDef>(r.Start).Region.ToString().ToLowerInvariant())}, a race you have not found" : AfterStory.BestOf(f, r.BestFact) is { } b ? $"{W(r.NameKey)}: {(medal == 0 ? "no medal yet" : medal.ToString().ToLowerInvariant())}, {AfterCard.Clock(b / 100f)}" : $"{W(r.NameKey)}, made for a {r.Mount}. Not ridden yet", medal == Medal.Gold, found, 0, 0));
        }
        if (races.Any(r => r.Now)) Page("races", "Mount races", "Banners by the road mark the start. Ride up and call the race. Gold also leaves a treasure, once.", races);
        var tolls = new List<JournalStep>(); foreach (var r in db.All<ReplayDef>()) if (f.Get(r.NeedsFact) > 0) { int deep = f.Get(r.TollFact); tolls.Add(new($"{At(r.Location)}: {(deep == 0 ? "not rung yet" : $"toll {deep} of {ReplaySystem.MostTolls}, best {AfterCard.Clock((AfterStory.BestOf(f, r.BestFact) ?? 0) / 100f, false)}")}", deep >= ReplaySystem.MostTolls, true, 0, 0)); }
        if (tolls.Count > 0) Page("tolls", "Bells that remember", "Where you have beaten a place, a small bell stands outside it. Ring it, and everyone in there comes back, stronger with every toll.", tolls);
        if (f.Get("visited.location.answering_shore") > 0) Page("far", "The Far Reach", "East over the causeway. Ring the old bells, hold out until they are answered, and follow the light.", [Count("Bells answered", "far.bells"), Count("Hoards opened", "far.hoards"), Count("Echoes laid to rest", "far.echoes"), Count("Furthest league", "far.league")]);
        JournalStep Count(string what, string fact) => new($"{what}: {f.Get(fact)}", false, true, 0, 0);
        return all;
    }
    /// <summary>Shown at once. The rules take the same order at the next tick, and save it.</summary>
    public string? Track(string quest)
    {
        if (Db.All<QuestDef>().FirstOrDefault(q => q.Id.Value == quest) is not { } d || QuestLog.StateOf(d, Me.Facts) != QuestState.Active) return "That is not under way"; Me.Tracked = quest; session.Do(new TrackQuest(d.Id)); return null;
    }
    public string Text(string key) => session.World!.Context.Content.Text(key);
}
