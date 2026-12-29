using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Quests; using Saddlewild.Sim.Save; using Saddlewild.Sim.World;
using Xunit;
public class QuestTests
{
    static readonly ContentDb Db = ContentDb.Load();
    static (SimWorld, Hero) Start(int level = 1) { var w = new SimWorld(7, Db); return (w, w.AddHero(HeroClass.Warden, level, w.OnGround(0, 4))); }
    static void Kill(SimWorld w, Hero h, string def = "enemy.snapper") { var e = w.AddEnemy(def, 1, h.Feet + new Vector3(2, 0, 0)); e.Health = 0; w.Context.Events.Clear(); w.Context.Events.Add(new ActorDefeated(w.Context.Tick, e.Id, h.Id)); w.Quests.Step(w.Context); w.Context.Actors.Remove(e); }
    static void Go(SimWorld w, Hero h, NpcDef n) { h.Place(TalkSystem.PlaceOf(w.Context, n) + new Vector3(1, 0.01f, 0), 0); }
    static NpcDef Npc(string id) => Db.Get<NpcDef>(new(id));
    static void Settle(SimWorld w) { w.Context.Events.Clear(); w.Quests.Step(w.Context); }
    static void Press(SimWorld w, Hero h) { w.Context.Events.Clear(); h.Interact = true; w.Quests.Step(w.Context); }
    /// <summary>Talks to someone, always taking the first answer.</summary>
    static void Chat(SimWorld w, Hero h, string who, int pick = 0)
    {
        Go(w, h, Npc(who)); Press(w, h); Assert.True(h.Talk.Going);
        for (int i = 0; i < 20 && h.Talk.Going; i++) { var n = h.Talk.Node!; var c = TalkSystem.Choices(n, h.Facts).ToList(); w.Quests.Talk.Answer(w.Context, h, new(new(who), n.Name, c.Count == 0 ? -1 : n.Choices!.ToList().IndexOf(c[Math.Min(pick, c.Count - 1)]))); }
        Assert.False(h.Talk.Going); Settle(w);
    }
    static QuestState State(Hero h, string q) => QuestLog.StateOf(Db.Get<QuestDef>(new(q)), h.Facts);

    [Fact] public void EveryPersonHasALook() { foreach (var n in Db.All<NpcDef>()) Assert.True(Db.Has<LookDef>(new("look." + n.Look)), $"{n.Id} looks like {n.Look}, which is nothing"); }

    [Fact] public void TheFirstQuestPlaysThrough()
    {
        var (w, h) = Start(); w.Step(); Assert.Contains(w.Events, e => e is QuestStarted); Assert.Equal("quest.main.01", h.Tracked); Assert.Equal(QuestState.Active, State(h, "quest.main.01"));
        Chat(w, h, "npc.juniper"); Assert.Equal(1, QuestLog.Tracked(Db, h.Facts, h.Tracked)!.Step);
        for (int i = 0; i < 3; i++) Kill(w, h);
        Chat(w, h, "npc.juniper"); Assert.Equal(QuestState.Done, State(h, "quest.main.01")); Assert.Equal("quest.main.02", h.Tracked);
        Assert.Equal(QuestState.Offered, State(h, "quest.marrow.rope"));
    }

    [Fact] public void EarlyKillsCountAndAStepDoneOutOfOrderIsNotAskedForAgain()
    {
        var (w, h) = Start(); for (int i = 0; i < 5; i++) Kill(w, h);
        Assert.Equal(0, QuestLog.Tracked(Db, h.Facts, "")!.Step); Chat(w, h, "npc.juniper");
        Assert.Equal(2, QuestLog.Tracked(Db, h.Facts, "")!.Step);
    }

    [Fact] public void ARewardIsGivenOnceEvenAcrossALoad()
    {
        var (w, h) = Start(); w.Step(); foreach (string f in new[] { "told.juniper.hello", "told.juniper.clear" }) h.Facts.Add(f, 1); h.Facts.Add("killed.enemy.snapper", 3);
        long before = h.Xp; Settle(w); Assert.Single(w.Events.OfType<QuestCompleted>()); long after = h.Xp + (h.Level > 1 ? 100 : 0); Assert.Equal(Db.Get<QuestDef>(new("quest.main.01")).RewardXp, after - before);
        var s = HeroSave.Capture(h, CharacterSave.Fresh("a", HeroClass.Warden), Guid.Empty, 0); var (w2, h2) = Start(); HeroSave.Apply(h2, s, w2, Guid.Empty); long xp = h2.Xp; Settle(w2); Assert.Empty(w2.Events.OfType<QuestCompleted>()); Assert.Equal(xp, h2.Xp);
    }

    [Fact] public void OnlyAnswersOnOfferCount()
    {
        var (w, h) = Start(); w.Step(); Go(w, h, Npc("npc.juniper")); Press(w, h); var at = h.Talk;
        w.Quests.Talk.Answer(w.Context, h, new(new("npc.wick"), "hello", 0)); w.Quests.Talk.Answer(w.Context, h, new(new("npc.juniper"), "clear", 0)); w.Quests.Talk.Answer(w.Context, h, new(new("npc.juniper"), "hello", 9)); w.Quests.Talk.Answer(w.Context, h, new(new("npc.juniper"), "hello", -1));
        Assert.Equal(at, h.Talk); h.Place(w.OnGround(40, 40), 0); Settle(w); Assert.False(h.Talk.Going);
    }

    [Fact] public void FriendsNearbyShareTheCredit()
    {
        var (w, h) = Start(); var near = w.AddHero(HeroClass.Warden, 1, w.OnGround(20, 4)); var far = w.AddHero(HeroClass.Warden, 1, w.OnGround(200, 4)); Kill(w, h);
        Assert.Equal((1, 1, 0), (h.Facts.Get("killed.enemy.snapper"), near.Facts.Get("killed.enemy.snapper"), far.Facts.Get("killed.enemy.snapper")));
    }

    /// <summary>One friend beats a pack alone. The other comes later, waits where the quest sends them, and the pack returns for them. For whoever has beaten it already, it does not.</summary>
    [Theory, InlineData(true), InlineData(false)] public void AFriendWhoComesTooLateStillGetsTheirPack(bool asked)
    {
        var (w, h) = Start(6); const string den = "pack.old_mill.1"; w.AddPacksFromData(p => p.Id.Value == den); var at = Db.Get<PackDef>(new(den)).Centre; h.Facts.Add(Facts.Done(new("quest.main.01")), 1); h.Place(w.OnGround(at.X + 20, at.Y), 0);
        var bot = new FieldBot(w, h) { Pack = w.PackNumber(den), OnFootOnly = true }; for (int i = 0; i < 3600 && !h.Facts.Has("cleared." + den); i++) { h.Input = bot.Next(); w.Step(); h.Health = h.MaxHealth; }
        Assert.True(h.Facts.Has("cleared." + den)); h.Input = default; h.Place(w.OnGround(0, 4), 0); var late = w.AddHero(HeroClass.Warden, 6, w.OnGround(at.X + 14, at.Y)); if (asked) { late.Facts.Add(Facts.Done(new("quest.main.01")), 1); late.Facts.Add(Facts.Started(new("quest.marrow.mill")), 1); }
        bool back = false; for (int t = 0; t < 60 * 60 && !back; t++) { w.Step(); back = w.Context.Actors.Exists(a => a is Enemy { Alive: true }); } Assert.Equal(asked, back);
    }

    [Fact] public void ANewPlaceIsFoundOnce()
    {
        var (w, h) = Start(); int found = 0; h.Place(w.OnGround(-50, 118), 0);
        for (int i = 0; i < 120; i++) { w.Step(); found += w.Events.Count(e => e is PlaceFound); } Assert.Equal(1, found); Assert.True(h.Facts.Has("visited.location.odiles_tower"));
    }

    /// <summary>The real start of the game, played with buttons alone and closed without warning every few seconds. Nothing but the last moments may be lost.</summary>
    [Fact] public void TheOpeningCanBePlayedAndClosedAtAnyPoint()
    {
        string folder = Path.Combine(Path.GetTempPath(), "saddlewild-" + Guid.NewGuid().ToString("N"));
        try
        {
            int minutes = 0, sittings = 0;
            for (; sittings < 60; sittings++)
            {
                using var store = new SaveStore(folder); var (c, land) = Story.Continue(store, out var note); Assert.Null(note); var (w, h) = Story.Create(c, land); var auto = new Autosave(store, c, land); if (sittings == 0) auto.Now(h); var bot = new StoryBot(w, h);
                int sitting = h.Facts.Has(Facts.Done(new("quest.main.01"))) && h.Facts.Has("visited.location.ember_glade") ? 80 : 23;      // peppers are not saved yet, so taming needs one longer sitting
                for (int i = 0; i < 60 * sitting; i++, minutes++) { h.Input = bot.Next(); w.Step(); auto.Step(w, h); }
                if (h.Facts.Has(Facts.Done(new("quest.main.02")))) { auto.Now(h); break; }
            }
            using var last = new SaveStore(folder); var end = Story.Continue(last, out _).Item1; Assert.True(end.Facts.ContainsKey("quest.done.quest.main.02"), $"after {sittings} sittings: " + string.Join(", ", end.Facts)); Assert.True(end.Level >= 3, $"level {end.Level}"); Assert.Single(end.Stable); Assert.Single(last.Characters.List()); Assert.Single(last.Worlds.List());
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    static void Skip(Hero h, params string[] quests) { foreach (string q in quests) { h.Facts.Add(Facts.Started(new(q)), 1); h.Facts.Add(Facts.Done(new(q)), 1); } }

    [Fact] public void TheSmithsCubesAreGivenOnceAndSheCanSetTheFirst()
    {
        var (w, h) = Start(3); Skip(h, "quest.main.01", "quest.main.02"); int Cubes() => ItemIds.Cubes.Values.Sum(h.Items!.Count);
        QuestView Now() => QuestLog.View(Db.Get<QuestDef>(new("quest.main.03")), h.Facts); var to = QuestLog.Where(Db, Now())!.Value; Assert.True(Vector2.Distance(to, new(TalkSystem.PlaceOf(w.Context, Npc("npc.bettany")).X, TalkSystem.PlaceOf(w.Context, Npc("npc.bettany")).Z)) < 1);
        Chat(w, h, "npc.bettany"); Assert.Equal(Db.Get<PackDef>(new("pack.orchard_ruin.1")).Centre, QuestLog.Where(Db, Now())); Kill(w, h, "enemy.snapper_bruiser"); Assert.Equal(0, Cubes());
        Chat(w, h, "npc.bettany", 1); Assert.Equal(6, Cubes()); Assert.Empty(h.Items!.Worn(Slots.Weapon)!.Cubes);        // "I'll do it myself"
        Chat(w, h, "npc.bettany"); Assert.Equal(5, Cubes()); Assert.Single(h.Items.Worn(Slots.Weapon)!.Cubes);
        h.Place(w.OnGround(0, 4), 0); for (int i = 0; i < 31; i++) w.Step(); Assert.True(h.Facts.Has("did.place_cube")); Chat(w, h, "npc.bettany");
        Assert.Equal(QuestState.Done, State(h, "quest.main.03")); Assert.True(h.Items.Bag.Count(i => i.Cubes.Count == 0 && h.Items.Def(i)!.Slot is not null) > 0);      // and a piece of gear as thanks
    }

    [Fact] public void TheSmithsQuestCanBePlayed()
    {
        var c = CharacterSave.Fresh("a", HeroClass.Warden) with { Level = 3 }; var (w, h) = Story.Create(c, WorldSave.Fresh("w", FirstField.Seed)); Skip(h, "quest.main.01", "quest.main.02"); var bot = new StoryBot(w, h); int t = 0;
        for (; t < 60 * 400 && State(h, "quest.main.03") != QuestState.Done; t++) { h.Input = bot.Next(); w.Step(); }
        Assert.True(State(h, "quest.main.03") == QuestState.Done, $"at {h.Feet} on step {QuestLog.View(Db.Get<QuestDef>(new("quest.main.03")), h.Facts).Step}"); Assert.NotEmpty(h.Items!.Worn(Slots.Weapon)!.Cubes);
    }

    [Fact] public void TheHollowCanBePlayed()
    {
        var c = CharacterSave.Fresh("a", HeroClass.Warden) with { Level = 7 }; var (w, h) = Story.Create(c, WorldSave.Fresh("w", FirstField.Seed)); Skip(h, "quest.main.01", "quest.main.02", "quest.main.03"); var bot = new StoryBot(w, h); int t = 0;
        for (; t < 60 * 3600 && State(h, "quest.main.04") != QuestState.Done; t++) { h.Input = bot.Next(); w.Step(); }
        Assert.True(State(h, "quest.main.04") == QuestState.Done, $"at {h.Feet} on step {QuestLog.View(Db.Get<QuestDef>(new("quest.main.04")), h.Facts).Step}");
    }

    [Theory, InlineData(HeroClass.Warden), InlineData(HeroClass.Fletcher), InlineData(HeroClass.Stormhand), InlineData(HeroClass.Slipknife)]
    public void TheWholeOfMarrowFordCanBePlayed(HeroClass kind)
    {
        var (w, h) = Story.Create(CharacterSave.Fresh("a", kind), WorldSave.Fresh("w", FirstField.Seed)); var bot = new StoryBot(w, h); int t = 0, falls = 0;
        for (; t < 60 * 5400 && Db.All<QuestDef>().Any(q => q.Region == Region.MarrowFord && State(h, q.Id.Value) != QuestState.Done); t++) { h.Input = bot.Next(); w.Step(); foreach (var e in w.Events) if (e is ActorDefeated d && d.Actor == h.Id) falls++; }
        Assert.True(t < 60 * 5400, $"level {h.Level} at {h.Feet} after {falls} falls: " + string.Join(", ", QuestLog.All(Db, h.Facts).Where(v => v.State != QuestState.Done).Select(v => $"{v.Def.Id} {v.State} step {v.Step}")));
    }

    [Fact] public void ClearingAPackIsRememberedByThoseNearby()
    {
        var (w, h) = Start(9); w.AddPacksFromData(); for (int i = 0; i < 61; i++) w.Step();
        var bot = new FieldBot(w, h) { Pack = w.PackNumber("pack.clover_rest.1"), OnFootOnly = true }; bool cleared = false;
        for (int i = 0; i < 1800 && !cleared; i++) { h.Input = bot.Next(); w.Step(); cleared = w.Events.Any(e => e is PackCleared); Assert.Equal(cleared, h.Facts.Has("cleared.pack.clover_rest.1")); }
        Assert.True(cleared);
    }

    // ---- the content itself ----

    static IEnumerable<string> Facts0() => Db.All<EnemyDef>().Select(e => "killed." + e.Id.Value).Concat(Db.All<LocationDef>().Select(l => "visited." + l.Id.Value)).Concat(Db.All<PackDef>().Select(p => "cleared." + p.Id.Value)).Concat(Db.All<EnemyDef>().Where(e => e.Calmable).Select(e => "calmed." + e.Id.Value)).Concat(Db.All<ForageDef>().Select(f => "foraged." + f.Food.Value)).Concat(Db.All<TreasureDef>().Select(t => t.Fact)).Concat(Db.All<MountDef>().Select(m => "tamed." + m.Kind.ToString().ToLowerInvariant()))
        .Concat(["killed.any", "calmed.any", "killed.mounted", "did.saddle_hit", "did.leap_off", "did.place_cube", "tamed.any", "freed.emberjack", "level", "far.bells", "far.hoards", "far.echoes", "far.league"]).Distinct();

    [Fact] public void EveryKeyHasWordsAndEveryNameLeadsSomewhere()
    {
        var bad = new List<string>(); void Key(string k) { if (Words.Of(Db, k) == k) bad.Add("no words for " + k); }
        var told = Db.All<TalkDef>().SelectMany(t => t.Nodes).SelectMany(n => n.Facts ?? []).ToHashSet(); var known = Facts0().Concat(told).Concat(Db.All<QuestDef>().SelectMany(q => new[] { Facts.Started(q.Id), Facts.Done(q.Id) })).ToHashSet();
        foreach (var q in Db.All<QuestDef>())
        {
            Key(q.NameKey); Assert.NotEmpty(q.Steps); foreach (var n in q.NeedsQuests) Db.Get<QuestDef>(n);
            foreach (var s in q.Steps) { Key(s.TextKey); Assert.NotEmpty(s.Goals); if (s.MapLocation is { } l) Db.Get<LocationDef>(l); foreach (var g in s.Goals) if (!known.Contains(g.Fact) || g.Count < 1) bad.Add($"{q.Id}: nothing makes {g.Fact}"); }
            if (q.Giver is { } who && !Db.All<TalkDef>().Any(t => t.Npc == who && t.Nodes.Any(n => n.Starts == q.Id))) bad.Add($"{who} never offers {q.Id}");
        }
        foreach (var n in Db.All<NpcDef>()) { Key(n.NameKey); n.At(Db); Assert.Single(Db.All<TalkDef>(), t => t.Npc == n.Id); }
        foreach (var t in Db.All<TalkDef>())
        {
            Db.Get<NpcDef>(t.Npc); if (!t.Nodes.Any(n => n.Open && n.When is null)) bad.Add($"{t.Id} can leave someone with nothing to say"); Assert.Equal(t.Nodes.Count, t.Nodes.Select(n => n.Name).Distinct().Count());
            foreach (var n in t.Nodes)
            {
                Assert.NotEmpty(n.Lines); foreach (string l in n.Lines) Key(l); if (n.Starts is { } q) Db.Get<QuestDef>(q); foreach (var c in n.Choices ?? []) Key(c.TextKey);
                if ((n.Choices?.Count ?? 0) > 4) bad.Add($"{t.Id}/{n.Name} has too many choices");
                foreach (string to in (n.Choices ?? []).Select(c => c.Go).Append(n.Then).OfType<string>()) if (t.Nodes.All(x => x.Name != to)) bad.Add($"{t.Id}/{n.Name} leads to missing {to}");
                foreach (var c in (n.When ?? []).Concat((n.Choices ?? []).SelectMany(x => x.When ?? []))) if (!known.Contains(c.Fact)) bad.Add($"{t.Id}/{n.Name} waits for unknown {c.Fact}");
            }
        }
        Assert.True(bad.Count == 0, string.Join('\n', bad));
    }

    /// <summary>Does everything in a random order, walks out of talks, dies, and reloads between any two steps. Every quest must still end.</summary>
    [Theory, InlineData(Region.MarrowFord), InlineData(Region.Fernreach), InlineData(Region.Rustlands), InlineData(Region.BelltideSea), InlineData(Region.Whitehorn), InlineData(Region.CopperholdKeep)]
    public void EveryQuestCanBeFinishedInAnyOrder(Region region)
    {
        // One region at a time, with the quests of all the others already done.
        var mine = Db.All<QuestDef>().Where(q => q.Region == region).ToList(); if (mine.Count == 0) return; var others = Db.All<QuestDef>().Except(mine).Select(q => q.Id.Value).ToArray();
        var steps = mine.SelectMany(q => q.Steps).SelectMany(s => s.Goals).Select(g => g.Fact).ToHashSet();
        // The people of this region, and anyone elsewhere whom one of its quests sends you to.
        var people = Db.All<NpcDef>().Where(n => Db.Get<LocationDef>(n.Spot is { } s ? Db.Get<SpotDef>(s).Location : n.Place!.Value).Region == region || Db.All<TalkDef>().Any(t => t.Npc == n.Id && t.Nodes.Any(x => (x.Facts ?? []).Any(steps.Contains)))).ToList(); var talks = Db.All<TalkDef>().Where(t => people.Any(n => n.Id == t.Npc)).SelectMany(t => t.Nodes).ToList();
        var asked = mine.SelectMany(q => q.Steps).SelectMany(s => s.Goals).Select(g => g.Fact).Concat(talks.SelectMany(n => (n.When ?? []).Concat((n.Choices ?? []).SelectMany(c => c.When ?? []))).Select(x => x.Fact)).ToHashSet(); var todo = Facts0().Where(asked.Contains).ToList();
        for (ulong seed = 1; seed <= 200; seed++)
        {
            var r = new SimRandom(seed); var (w, h) = Start(); Skip(h, others); int left = 0;
            for (int i = 0; i < 6000 && mine.Any(q => QuestLog.StateOf(q, h.Facts) != QuestState.Done); i++, left++)
            {
                int what = r.Range(0, 20);
                if (what == 0) { var s = HeroSave.Capture(h, CharacterSave.Fresh("a", HeroClass.Warden), Guid.Empty, 0); w.Context.Actors.Clear(); h = w.AddHero(HeroClass.Warden, 1, h.Feet); HeroSave.Apply(h, s, w, Guid.Empty); }
                else if (what == 1) { h.Health = 0; Settle(w); Assert.False(h.Talk.Going); h.Health = 1; }
                else if (what < 8) { string f = todo[r.Range(0, todo.Count)]; h.Facts.Add(f, r.Range(1, 6)); Settle(w); }
                else
                {
                    var n = people[r.Range(0, people.Count)]; Go(w, h, n); if (!When.All(n.When, h.Facts)) continue; Press(w, h);
                    while (h.Talk.Node is { } at && r.Range(0, 10) > 0) w.Quests.Talk.Answer(w.Context, h, new(n.Id, at.Name, at.Choices is { Count: > 0 } c ? r.Range(0, c.Count) : -1));
                    TalkSystem.End(w.Context, h); Settle(w);
                }
            }
            Assert.True(left < 6000, $"seed {seed} stuck on " + string.Join(", ", QuestLog.All(Db, h.Facts).Where(v => v.State != QuestState.Done).Select(v => $"{v.Def.Id} step {v.Step} {v.State}")));
        }
    }

    /// <summary>Whether the world can still give this hero this fact: a pack that waits for something, or is gone for good, cannot be beaten.</summary>
    static bool Possible(string f, Hero h)
    {
        bool There(PackDef p) => (p.Needs is not { } n || h.Facts.Has(n)) && !(p.Unless is { } u && h.Facts.Has(u));
        if (f.StartsWith("cleared.", StringComparison.Ordinal)) return There(Db.Get<PackDef>(new(f[8..])));
        if (!f.StartsWith("killed.enemy.", StringComparison.Ordinal) && !f.StartsWith("calmed.enemy.", StringComparison.Ordinal)) return !f.StartsWith("told.", StringComparison.Ordinal) && !f.StartsWith("quest.", StringComparison.Ordinal) && f != Facts.Level;
        var homes = Db.All<PackDef>().Where(p => p.Members.Contains(f[7..])).ToList(); return homes.Count == 0 || homes.Exists(There);
    }
    /// <summary>One thing a player who follows nobody's order might do, anywhere in the Reach.</summary>
    static void Wander(SimWorld w, Hero h, ref SimRandom r)
    {
        int what = r.Range(0, 10); if (what == 0) { if (h.Level < 20) h.Level++; Settle(w); return; }
        var goals = QuestLog.All(Db, h.Facts).Where(v => v.State == QuestState.Active).SelectMany(v => v.Def.Steps).SelectMany(s => s.Goals).Select(g => g.Fact).Where(f => Possible(f, h)).ToList();
        if (what < 5 && goals.Count > 0)
        {
            string f = goals[r.Range(0, goals.Count)]; if (f.StartsWith("cleared.", StringComparison.Ordinal)) foreach (string m in Db.Get<PackDef>(new(f[8..])).Members) h.Facts.Add("killed." + m, 1);
            if (!f.StartsWith("cleared.", StringComparison.Ordinal) || !h.Facts.Has(f)) h.Facts.Add(f, f.StartsWith("cleared.", StringComparison.Ordinal) ? 1 : r.Range(1, 6)); Settle(w); return;
        }
        var people = Db.All<NpcDef>().Where(n => When.All(n.When, h.Facts)).ToList(); Go(w, h, people[r.Range(0, people.Count)]); Press(w, h);
        while (h.Talk is { Npc: { } n, Node: { } at } && r.Range(0, 12) > 0) w.Quests.Talk.Answer(w.Context, h, new(n.Id, at.Name, at.Choices is { Count: > 0 } c ? r.Range(0, c.Count) : -1));
        TalkSystem.End(w.Context, h); Settle(w);
    }
    static string Left(SimWorld w, Hero h, ref SimRandom r)
    {
        for (int i = 0; i < 6000; i++) { if (QuestLog.All(Db, h.Facts).All(v => v.State == QuestState.Done)) return ""; Wander(w, h, ref r); }
        return string.Join(", ", QuestLog.All(Db, h.Facts).Where(v => v.State != QuestState.Done).Select(v => $"{v.Def.Id} step {v.Step} {v.State}"));
    }
    /// <summary>People move on as the story does, so a quest from one region must survive whatever is done first in another.</summary>
    [Fact] public void EveryQuestCanBeFinishedWhateverIsDoneFirstInTheWholeReach()
    {
        for (ulong seed = 1; seed <= 60; seed++) { var r = new SimRandom(seed); var (w, h) = Start(); Assert.Equal("", Left(w, h, ref r)); }
    }
    /// <summary>Characters saved before regions were given more to do, each with quests half done. Everything must load, keep what was finished, and still be possible to finish.</summary>
    [Fact] public void OldSavesWithQuestsHalfDoneCanStillFinishEverything()
    {
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "saves", "half-done")).Order().ToList(); Assert.Equal(8, files.Count); int half = 0;
        foreach (string f in files)
        {
            Assert.Equal(SaveTrouble.None, SaveFormats.Character.Read(File.ReadAllBytes(f), out var s)); var (w, h) = Start(); HeroSave.Apply(h, s!, w, Guid.Empty); Settle(w); var r = new SimRandom(5);
            foreach (string done in s!.Facts.Keys.Where(k => k.StartsWith("quest.done.", StringComparison.Ordinal))) Assert.True(h.Facts.Has(done), done);
            half += QuestLog.All(Db, h.Facts).Count(v => v.State == QuestState.Active); Assert.Equal("", Left(w, h, ref r));
        }
        Assert.True(half > 20, $"only {half} quests were half done");
    }
}
