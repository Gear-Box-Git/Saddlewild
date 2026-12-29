using Saddlewild.Sim.Quests;
using Saddlewild.Sim.Save;
using System.Diagnostics; using System.Numerics;
using Saddlewild.Net; using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Net;
using Xunit; using Xunit.Abstractions;

public class PartyTests(ITestOutputHelper say)
{
    static readonly Vector2 North = new(0, -1);
    static float At(List<float> sizes, float share) { var s = sizes.Order().ToList(); return s.Count == 0 ? 0 : s[(int)(share * (s.Count - 1))]; }

    /// <summary>The milestone: two players share the field at 150 ms, with jitter and loss on top.</summary>
    [Theory] [InlineData(150, 0, 0)] [InlineData(150, 20, 0.02f)]
    public void TwoPlayersShareTheFieldAt150Ms(float ping, float jitter, float loss)
    {
        using var p = new Party(2, ping, jitter, loss); int shown = 0, confirmed = 0, defeated = 0; var apart = new List<float>(); var past = new Dictionary<(uint, EntityId), Vector3>();
        p.AfterHost = () => { foreach (var a in p.World.Context.Actors) if (a is Hero) past[(p.World.Context.Tick, a.Id)] = a.Feet; foreach (var e in p.World.Events) if (e is ActorDefeated d && p.World.Context.Find(d.Actor) is Enemy) defeated++; };
        p.After = c =>
        {   // the other player is drawn exactly where the host had them at that moment
            if (c.World is not { } w || c.Me is null) return; float view = w.Context.Tick - c.Stats.BehindTicks; uint t = (uint)Math.Max(0, view);
            foreach (var a in w.Context.Actors) if (a is Hero && a != c.Me && past.TryGetValue((t, a.Id), out var x) && past.TryGetValue((t + 1, a.Id), out var y)) apart.Add(Angles.Flat(a.Feet - Vector3.Lerp(x, y, view - t)).Length());      // flat, because steps are drawn as slopes on purpose
        };
        p.Run(60);
        foreach (var c in p.Clients)
        {
            Assert.Equal(SessionState.Playing, c.State); Assert.Equal(2, c.World!.Context.Actors.Count(a => a is Hero)); Assert.Equal(2, c.World.Context.Actors.Count(a => a is Mount)); var s = c.Stats; shown += s.HitsShown; confirmed += s.HitsConfirmed;
            say.WriteLine($"{ping}/{jitter}/{loss}: {s.HitsConfirmed} of {s.HitsShown} hits confirmed, corrections 95% {At(s.CorrectionSizes, .95f):0.000} m, 99% {At(s.CorrectionSizes, .99f):0.000} m, largest {s.LargestCorrection:0.0} m, others {s.BehindTicks:0.0} ticks behind");
            Assert.True(At(s.CorrectionSizes, 0.99f) < 0.6f, "the player's own hero jerks about");
        }
        say.WriteLine($"others drawn within {At(apart, .5f):0.000} m, 99% {At(apart, .99f):0.000} m; {defeated} beaten; largest message {p.Net.LargestUnreliable}, {p.Net.BytesToClients / 1024f / 60 / 2:0.0} KB/s each");
        Assert.True(defeated > 5); Assert.True(shown > 60 && confirmed > shown * 0.75f, $"only {confirmed} of {shown} hits stood"); Assert.True(At(apart, 0.95f) < 0.1f, "the other player is not where they were"); Assert.InRange(p.Net.LargestUnreliable, 1, Protocol.MaxDatagram); Assert.True(p.Net.BytesToClients / 60 / 2 < 32 * 1024);
    }

    /// <summary>One rider in one fight can be unlucky, so this judges twelve of them together: 19 corrections in 20 must be too small to see.</summary>
    [Fact] public void CorrectionsAreRarelySeen()
    {
        var all = new List<float>(); Parallel.For(1, 7, seed => { using var p = new Party(2, 150, 20, 0.02f, (ulong)seed); p.Run(60); lock (all) foreach (var c in p.Clients) all.AddRange(c.Stats.CorrectionSizes); });
        say.WriteLine($"95% {At(all, .95f):0.000} m, 99% {At(all, .99f):0.000} m, {all.Count(x => x > .3f)} of {all.Count} over 30 cm, {all.Count(x => x > 1)} over 1 m, largest {all.Max():0.0} m"); Assert.True(At(all, 0.95f) < 0.02f && At(all, 0.99f) < 0.1f, $"{At(all, .95f)} {At(all, .99f)}");
    }

    [Fact] public void FourPlayersOnAPoorLineKeepPlaying()
    {
        using var p = new Party(4, 220, 60, 0.08f); p.Run(45);
        foreach (var c in p.Clients) { Assert.Equal(SessionState.Playing, c.State); Assert.Equal(4, c.World!.Context.Actors.Count(a => a is Hero)); Assert.True(Vector3.Distance(c.Me!.Feet, p.OnHost(c).Feet) < 12); Assert.True(c.Stats.HitsConfirmed > 5); }
    }

    /// <summary>One of each class at 150 ms: arrows, bolts and blinks answer at once, and the host agrees with them.</summary>
    [Fact] public void EveryClassPlaysWellAt150Ms()
    {
        using var p = new Party(4, 150, 20, 0.02f, classes: Enum.GetValues<HeroClass>()); int mine = 0, others = 0;
        p.After = c => { if (c.World is not { } w || c.Me is not { } me) return; foreach (var s in w.Context.Projectiles) if (s.ByHero) mine++; else if (s.Kind != "spit") others++; Assert.True(w.Context.Projectiles.Count < 200); };
        p.Run(60);
        foreach (var c in p.Clients)
        {
            var s = c.Stats; say.WriteLine($"{c.Me!.Class}: {s.HitsConfirmed} of {s.HitsShown} hits confirmed, {s.HitsLate} late, corrections 95% {At(s.CorrectionSizes, .95f):0.000}, 99% {At(s.CorrectionSizes, .99f):0.000} m");
            Assert.Equal(SessionState.Playing, c.State); Assert.Equal(p.OnHost(c).Class, c.Me.Class); Assert.True(s.HitsShown > 15 && s.HitsConfirmed > s.HitsShown * 0.7f, $"{c.Me.Class}: only {s.HitsConfirmed} of {s.HitsShown} hits stood"); Assert.True(At(s.CorrectionSizes, 0.95f) < 0.03f && At(s.CorrectionSizes, 0.99f) < 0.8f, $"{c.Me.Class} jerks about");
        }
        Assert.True(mine > 50 && others > 50, $"{mine} of my own shots seen, {others} of others'"); Assert.Equal(4, p.Clients.Select(c => c.Me!.Class).Distinct().Count());
    }

    [Fact] public void YourOwnHeroAnswersAtOnce()
    {
        using var p = new Party(1, 150, packs: false) { Script = _ => default }; p.Run(3); var c = p.Clients[0]; var from = c.Me!.Feet; bool jumped = false; int steps = 0;
        p.Script = _ => new(0, Buttons.Jump, North, 0, 0); p.After = k => { if (steps++ == 0) jumped = k.World!.Events.Any(e => e is Jumped); }; p.Run(0.05f); Assert.True(jumped, "the jump waited for the host"); Assert.True(c.Me.Feet.Z < from.Z);
        int again = 0; p.Script = _ => default; p.After = k => again += k.World!.Events.Count(e => e is Jumped); p.Run(1); Assert.Equal(0, again);      // the host's word on it is not shown twice
    }

    /// <summary>What you do about a bite on your own screen is what counts, though the host saw it land long before.</summary>
    [Theory] [InlineData(0)] [InlineData(150)] [InlineData(220)]
    public void ADodgeSeenInTimeIsInTime(float ping)
    {
        int Bitten(bool dodge)
        {
            using var p = new Party(1, ping, packs: false) { Script = _ => default }; p.Run(2); var h = p.OnHost(p.Clients[0]); h.Companion = null; int hurt = 0; Buttons last = 0;
            var foe = p.World.AddEnemy("enemy.snapper", 9, p.World.OnGround(h.Feet.X, h.Feet.Z - 4), 1); p.AfterHost = () => { h.Health = h.MaxHealth; foe.Health = foe.MaxHealth; foreach (var e in p.World.Events) if (e is DamageDealt d && d.Hit.Target == h.Id) hurt++; };
            p.Script = c =>
            {
                Buttons b = 0; var away = Vector2.Zero;
                foreach (var a in c.World?.Context.Actors ?? []) if (a is Enemy { Attack: { } k } e && e.AttackTime > k.Windup - 0.08f && e.AttackTime < k.Windup && dodge && (last & Buttons.Dodge) == 0) { b = Buttons.Dodge; var d = Angles.FlatUnit(c.Me!.Feet - e.Feet, Vector3.UnitX); away = new(-d.Z, d.X); }
                last = b; return new(0, b, away, 0, 0);
            };
            p.Run(90); return hurt;
        }
        int still = Bitten(false), dodging = Bitten(true); say.WriteLine($"{ping} ms: bitten {still} times standing still, {dodging} dodging"); Assert.True(still >= 6, $"{still}"); Assert.True(dodging <= still / 4, $"{dodging} of {still}");
    }

    /// <summary>The same for a wave along the ground: jumped on your screen is jumped.</summary>
    [Theory] [InlineData(0)] [InlineData(150)] [InlineData(220)]
    public void AWaveJumpedOnYourScreenIsJumped(float ping)
    {
        int Struck(bool jump)
        {
            using var p = new Party(1, ping, packs: false) { Script = _ => default }; p.Run(2); var h = p.OnHost(p.Clients[0]); h.Companion = null; int hurt = 0; var seen = new List<(Vector3 At, float Reach, float Speed)>(); Buttons last = 0;
            var at = p.World.OnGround(h.Feet.X, h.Feet.Z - 9); var her = p.World.AddEnemy("enemy.mother_snapper", 6, at, 1); her.Mood = EnemyMood.Fight; her.Target = h;
            p.AfterHost = () => { h.Health = h.MaxHealth; her.AttackWait = 9; if (her.Attack is null) her.Place(at, 0); foreach (var e in p.World.Events) if (e is DamageDealt d && d.Hit.Target == h.Id) hurt++; };
            p.Script = c =>
            {
                for (int i = 0; i < seen.Count; i++) seen[i] = seen[i] with { Reach = seen[i].Reach + seen[i].Speed / 60 }; foreach (var e in c.World?.Context.Events ?? []) if (e is RingLaid r) seen.Add((r.At, r.Reach, r.Speed));
                Buttons b = 0; foreach (var r in seen) if (jump && last == 0 && (Angles.Flat(c.Me!.Feet - r.At).Length() - r.Reach) / r.Speed is > 0 and < .17f) b = Buttons.Jump; last = b; return new(0, b, default, 0, 0);
            };
            for (int k = 0; k < 12; k++) { her.Attack = her.Kind.Attacks.First(a => a.Name == "stomp"); her.AttackTime = 0; her.Sent = 0; her.Struck = false; h.Place(p.World.OnGround(at.X, at.Z + 9), 0); p.Run(3.2f); }
            return hurt;
        }
        int still = Struck(false), jumping = Struck(true); say.WriteLine($"{ping} ms: struck {still} of 12 times standing still, {jumping} jumping"); Assert.True(still >= 10, $"{still}"); Assert.True(jumping <= 1, $"{jumping} of {still}");
    }

    [Fact] public void ALineCutForASecondRecovers()
    {
        using var p = new Party(2, 80, 10, 0.01f); p.Run(10); p.Net.Cut = true; p.Run(1.2f); p.Net.Cut = false; p.Run(6); p.Script = _ => default; p.Run(6);
        foreach (var c in p.Clients) { Assert.Equal(SessionState.Playing, c.State); Assert.True(Vector3.Distance(c.Me!.Feet, p.OnHost(c).Feet) < 0.6f, $"{c.Me.Feet} and {p.OnHost(c).Feet}"); }
    }

    [Fact] public void SomeoneLeavingIsForgottenAndSomeoneNewCanJoin()
    {
        using var p = new Party(4, 60); p.Run(8); Assert.Equal(4, p.World.Context.Actors.Count(a => a is Hero)); var fifth = p.Join("Late"); p.Run(1); Assert.Equal(SessionState.Ended, fifth.State); Assert.Contains("full", fifth.Ended);
        p.Clients[3].Dispose(); p.Run(3); Assert.Equal(3, p.World.Context.Actors.Count(a => a is Hero)); Assert.Equal(3, p.World.Context.Actors.Count(a => a is Mount)); Assert.Equal(3, p.Clients[0].World!.Context.Actors.Count(a => a is Hero));
        var next = p.Join("\u202e New\nRider with a very long name "); p.Run(3); Assert.Equal(SessionState.Playing, next.State); Assert.Equal("NewRider with a v", p.OnHost(next).Name); Assert.Equal(4, p.World.Context.Actors.Count(a => a is Hero));
    }
    [Fact] public void ChoicesArriveOnceAndInOrder()
    {
        using var p = new Party(1, 150, 30, 0.1f, packs: false) { Script = _ => new(0, 0, North, 0, 0) }; p.Run(4); var c = p.Clients[0]; int rescued = 0; uint last = 0; p.AfterHost = () => rescued += p.World.Events.Count(e => e is HeroReturned);
        for (int i = 0; i < 5; i++) { last = c.Do(new Unstick()); p.Run(0.1f); } Assert.Equal(5u, last); p.Run(2); Assert.Equal(5, rescued); Assert.Equal(5u, c.Me!.LastCommand); Assert.Empty(p.World.Context.Commands);
        for (int i = 0; i < 400; i++) c.Do(new Unstick()); p.Run(4); Assert.Equal(SessionState.Ended, c.State); Assert.Contains("too much", c.Ended);          // a flood is refused
    }
    /// <summary>More than the bag holds goes to the chest, and things this version does not know are kept.</summary>
    static void NothingLost(CharacterSave now) => Assert.Equal(400, now.Bag.Concat(now.OverflowChest).Count(i => i.Def.Value.StartsWith("item.unknown.", StringComparison.Ordinal)));
    static CharacterSave Traveller() => CharacterSave.Fresh("Ada", HeroClass.Warden) with { Level = 4, Xp = 70, Potions = 2, Facts = new Dictionary<string, int> { ["met.miller"] = 1 }, PlayedSeconds = 100, Place = new(Guid.NewGuid(), new(5, 6, 7), 1, default), Stable = [new(Guid.NewGuid(), Saddlewild.Sim.Mounts.MountKind.Emberjack, 0, "Cinder", 3, 0, 0, [])],
        Bag = [.. Enumerable.Range(0, 400).Select(i => new Saddlewild.Sim.Items.ItemInstance(Guid.NewGuid(), new("item.unknown." + i), 1, default, 1, []))] };
    [Theory, InlineData(false), InlineData(true)] public void YouBringYourCharacterAndTakeThemHome(bool hostCloses)
    {
        using var p = new Party(0, 150, 30, 0.05f, packs: false) { Script = _ => new(0, 0, North, 0, 0) }; var was = Traveller(); int kept = 0; var c = p.Join("Ada", character: was); c.Kept += _ => kept++; p.Run(4);
        var h = p.OnHost(c); Assert.Equal((4, 2, was.Id, 1), (h.Level, h.Potions, h.Character, h.Facts.All["met.miller"])); Assert.True(h.Xp > 70, "finding a new place is worth something"); Assert.Equal(h.Xp, c.Me!.Xp); Assert.Equal((4, 1), (c.Me!.Level, c.Me.Facts.All["met.miller"]));
        Assert.Equal(was.Stable[0].Id, h.Companion!.Record); Assert.Equal(h.Companion.Id, c.Me.Companion!.Id); Assert.Single(c.World!.Context.Actors, a => a is Mount);      // their own mount, and only that one
        Assert.Contains(h.Facts.All, f => f.Key.StartsWith("visited.", StringComparison.Ordinal)); Assert.Equal(h.Facts.All.OrderBy(f => f.Key), c.Me.Facts.All.OrderBy(f => f.Key));      // what was learned here is known on both sides
        var twin = p.Join("Ada again", character: was); p.Run(2); Assert.Contains("already here", twin.Ended);
        h.Xp = 190; p.Run(14); Assert.Equal(2, kept); Assert.Equal(190, c.Character!.Xp);                          // soon after finding a place, then every 15 seconds
        h.Xp = 195; h.Potions = 1; if (hostCloses) p.Host.Close(); else c.Leave(); p.Run(2); Assert.Equal(SessionState.Ended, c.State);
        var now = c.Character; Assert.Equal((was.Id, "Ada", 4, 195L, 1, was.Place), (now.Id, now.Name, now.Level, now.Xp, now.Potions, now.Place)); NothingLost(now); Assert.InRange(now.PlayedSeconds, 116, 123); Assert.Equal("Cinder", Assert.Single(now.Stable).Name);
        if (!hostCloses) Assert.DoesNotContain(p.World.Context.Actors, a => a is Hero or Mount);
    }
    /// <summary>In the middle of a quest the line goes dead, with no goodbye. What the quest gave is already at home, and so is a big chest of things.</summary>
    [Theory, InlineData(500, 4), InlineData(6000, 20)] public void ALineThatDiesMidQuestCostsNothingThatMattered(int things, float after)
    {
        using var p = new Party(0, 150, 30, 0.05f, packs: false) { Script = _ => default }; var was = Traveller() with { Bag = [], OverflowChest = [.. Enumerable.Range(0, things).Select(_ => new ItemInstance(Guid.NewGuid(), new("gear.body.coat"), 9, Rarity.Rare, 1, [], [ItemTrait.Hearty]))] };
        var c = p.Join("Ada", character: was); p.Run(MathF.Max(6, after)); Assert.Equal(SessionState.Playing, c.State); var h = p.OnHost(c); h.Facts.Add("told.test", 1); var quest = new Saddlewild.Sim.Core.ContentId("quest.main.02"); bool once = false;
        h.Facts.Add(Facts.Started(quest), 1); h.Xp = 191; p.AfterHost = () => { if (!once) { once = true; RewardSystem.Grant(p.World.Context, h, 5000, h.Feet); c.Do(new Unstick()); } }; int level = h.Level; p.Run(after);
        Assert.True(h.Level > level); p.Net.Cut = true; c.Dispose(); var home = c.Character!; Assert.Equal(h.Level, home.Level); Assert.Equal((1, 1), (home.Facts.GetValueOrDefault("told.test"), home.Facts.GetValueOrDefault(Facts.Started(quest)))); Assert.Equal(things, home.Bag.Concat(home.OverflowChest).Count(i => i.Def.Value == "gear.body.coat"));
    }
    /// <summary>The host's program ends straight after closing, over real sockets and a poor line. The player and the line run on their own thread, as on another machine.</summary>
    [Fact] public void AHostThatQuitsStillSendsEveryoneHome()
    {
        var (w, me, _) = FirstField.Create(packs: false); var ears = UdpTransport.Listen(0); var host = new NetHost(w, me, ears); using var relay = new BadRelay(0, ears.Port) { PingMs = 150, JitterMs = 20, Loss = 0.02f };
        var c = new NetClient(UdpTransport.Join("127.0.0.1:" + relay.Port), new("Ada", default, Traveller())); var stop = false;
        var elsewhere = new Thread(() => { while (!Volatile.Read(ref stop)) { relay.Pump(); if (c.State != SessionState.Ended) c.Step(default); else c.Dispose(); Thread.Sleep(3); } }); elsewhere.Start();
        try
        {
            Hero? h = null; for (int i = 0; i < 2000 && h is null; i++) { host.Step(default); h = w.Context.Actors.OfType<Hero>().FirstOrDefault(a => a != me); Thread.Sleep(5); }
            Assert.NotNull(h); for (int i = 0; i < 100; i++) { host.Step(default); Thread.Sleep(5); }
            h.Xp = 99; var clock = Stopwatch.StartNew(); host.Dispose(); say.WriteLine($"closing took {clock.ElapsedMilliseconds} ms"); Assert.True(clock.ElapsedMilliseconds < 2500); Thread.Sleep(400);
        }
        finally { Volatile.Write(ref stop, true); elsewhere.Join(); }
        Assert.Equal(SessionState.Ended, c.State); Assert.Equal(99, c.Character!.Xp); NothingLost(c.Character);
    }
    /// <summary>A guest with a new character plays the first quest in someone else's story, seeing only what the host sends.</summary>
    [Fact] public void AGuestCanPlayQuests()
    {
        var (world, _) = Story.Create(CharacterSave.Fresh("Host", HeroClass.Warden), WorldSave.Fresh("Theirs", FirstField.Seed)); using var p = new Party(0, 150, 20, 0.02f, world: world);
        var c = p.Join("Ada", character: CharacterSave.Fresh("Ada", HeroClass.Warden)); StoryBot? bot = null; int talks = 0, finished = 0; const string done = "quest.done.quest.main.01";
        p.Script = _ =>
        {
            if (c.World is not { } w || c.Me is not { } me) return default; bot ??= new(w, me); var next = bot.Next();
            foreach (var (_, order) in w.Context.Commands) c.Do(order); w.Context.Commands.Clear(); return next;
        };
        p.After = _ => { foreach (var e in c.World?.Events ?? []) { if (e is TalkTurned { Node: not "" }) talks++; if (e is QuestCompleted) finished++; } };
        int seconds = 0; for (; seconds < 240 && c.Me?.Facts.Has(done) != true; seconds += 5) p.Run(5);
        Assert.True(c.Me!.Facts.Has(done), $"{c.State} {c.Ended}: " + string.Join(", ", c.Me.Facts.All)); Assert.True(p.OnHost(c).Facts.Has(done)); say.WriteLine($"done after {seconds} s and {talks} lines"); Assert.True(talks >= 2); Assert.Equal(1, finished);
        Assert.Null(c.Me.Companion); c.Leave(); p.Run(2); Assert.Equal(1, c.Character!.Facts[done]);
    }
    [Fact] public void AGuestCanHelpAnotherUp()
    {
        using var p = new Party(2, 150, 20, 0.02f, packs: false) { Script = _ => new(0, 0, North, 0, 0) }; p.Run(4); var (ada, bo) = (p.Clients[0], p.Clients[1]); p.Script = _ => default; p.Run(1); var fallen = p.OnHost(ada); var helper = p.OnHost(bo);
        helper.Place(fallen.Feet + new Vector3(1, 0, 0), 0); p.Run(1); p.World.AddEnemy("enemy.snapper", 9, fallen.Feet); fallen.Companion = helper.Companion = null; p.World.Context.Actors.RemoveAll(a => a is Mount); int helped = 0; p.After = c => helped += c.World?.Events.Count(e => e is HelpedUp) ?? 0;
        for (int i = 0; i < 200 && fallen.Alive; i++) { helper.Health = helper.MaxHealth; fallen.Health = 1; p.Run(0.1f); } Assert.False(fallen.Alive); p.World.Context.Actors.RemoveAll(a => a is Enemy); p.Run(0.5f);
        Assert.False(ada.Me!.Alive); Assert.InRange(ada.Me.DownLeft, 10, 20); var seen = bo.World!.Context.Actors.OfType<Hero>().Single(h => h != bo.Me); Assert.True(FriendSystem.CanHelp(bo.Me!, seen));
        p.Script = c => c == bo ? new(0, Buttons.Interact, default, 0, 0) : default; p.Run(1.5f); Assert.InRange(ada.Me.Help, 0.2f, 0.9f); p.Run(2);
        Assert.True(ada.Me.Alive); Assert.True(seen.Alive); Assert.Equal(2, helped); Assert.Equal(0, seen.DownLeft);
    }
    [Fact] public void AGuestWhoIsRemovedGoesHomeWithTheirThingsAndStaysAway()
    {
        using var p = new Party(1, 80); var c = p.Join("Ada", character: Traveller()); p.Run(3); var h = p.OnHost(c); h.Xp = 321; Assert.True(p.Host.Dismiss(h.Id)); p.Run(1);
        Assert.Contains("removed you", c.Ended); Assert.Equal(321, c.Character!.Xp); Assert.Equal(SessionState.Playing, p.Clients[0].State); Assert.Single(p.Host.Guests); Assert.False(p.Host.Dismiss(h.Id));
        var again = p.Join("Not Ada", character: c.Character); p.Run(2); Assert.Contains("not to come back", again.Ended); Assert.Single(p.Host.Guests);
    }
    [Fact] public void GuestsCanTradeAndBothAreSavedAtOnce()
    {
        using var p = new Party(0, 150, 20, 0.02f, packs: false); var ada = p.Join("Ada", character: Traveller()); var bo = p.Join("Bo", character: Traveller() with { Id = Guid.NewGuid() }); p.Run(4); var scrap = Saddlewild.Sim.Items.ItemIds.Scrap; int before = p.OnHost(bo).Items!.Count(scrap);
        p.OnHost(bo).Place(p.OnHost(ada).Feet + new Vector3(1, 0, 0), 0); p.OnHost(ada).Items!.Add(scrap, 9); p.Run(1); TradeTable? table = null; p.After = c => { foreach (var e in c.World?.Events ?? []) if (e is TradeTable t && c == bo) table = t; };
        ada.Do(new AskToTrade(p.OnHost(bo).Id)); p.Run(1); bo.Do(new AskToTrade(ada.Me!.Id)); p.Run(1); var pile = ada.Me.Items!.Bag.Last(i => i.Def == scrap); ada.Do(new OfferItem(pile.Uid, 6)); p.Run(1); Assert.Equal(6, table!.Theirs.Single().Count);
        int kept = 0; ada.Kept += _ => kept++; bo.Kept += _ => kept++; ada.Do(new AgreeToTrade(table.Version)); bo.Do(new AgreeToTrade(table.Version)); p.Run(1); Assert.Equal(before + 6, bo.Me!.Items!.Count(scrap)); Assert.InRange(kept, 2, 4); Assert.Equal(before + 6, bo.Character!.Bag.Where(i => i.Def == scrap).Sum(i => i.Count));
    }
    [Fact] public void AServerWithoutAPlayerRunsTheRealWorld()
    {
        var net = new BadNetwork(); var w = Story.Open(7); using var host = new NetHost(w, null, net.Host); var ada = CharacterSave.Fresh("Ada", HeroClass.Warden); NetClient Come() => new(net.Connect(), new("Ada", ada.Class, ada));
        void Run(NetClient c, int ticks) { for (int i = 0; i < ticks; i++) { net.Advance(1000 / 60f); host.Step(default); c.Step(default); } }
        using var c = Come(); Run(c, 240); Assert.Equal(SessionState.Playing, c.State); Assert.Equal(1, c.Me!.Level); Assert.Null(c.Me.Companion); Assert.Contains(w.Context.Actors, a => a is Mount { State: Saddlewild.Sim.Mounts.MountState.Trapped });
        // Whoever comes back stands where they were.
        host.Guests.Single().Place(w.OnGround(12, 9), 0); Run(c, 60); c.Leave(); Run(c, 120); Assert.Empty(host.Guests); using var again = Come(); Run(again, 240); Assert.Equal(SessionState.Playing, again.State); Assert.True(Vector3.Distance(w.OnGround(12, 9), again.Me!.Feet) < 1);
    }
    [Fact] public void ADamagedCharacterIsRefused()
    {
        var net = new BadNetwork(); var (w, me, _) = FirstField.Create(packs: false); using var host = new NetHost(w, me, net.Host); var line = net.Connect(); var m = new WireWriter(); m.U8(1); m.U16(Protocol.Version); m.U64(WorldCheck.BuildStamp); m.Text("Odd"); m.U8(0); m.U32(0); line.Send(0, Channel.Events, m.Written);
        var bytes = SaveFormats.Character.Write(Traveller()); bytes[^20] ^= 1; m.Clear(); m.U8(2); m.U64(WorldCheck.TerrainHash(w.Terrain.Generator, w.Terrain.Seed)); m.Var((ulong)bytes.Length); m.Raw(bytes); line.Send(0, Channel.Events, m.Written);
        for (int i = 0; i < 5; i++) { net.Advance(17); host.Step(default); } string last = ""; while (line.TryReceive(out _, out _, out var data)) { var r = new WireReader(data.Span); if (r.U8() == 33) last = r.Text(); } Assert.Contains("could not read your character", last); Assert.Single(w.Context.Actors, a => a is Hero);
    }
    [Fact] public void TheHostsOwnChoicesWorkTheSameWay()
    { var (w, me, _) = FirstField.Create(packs: false); using var h = new NetHost(w, me); for (int i = 0; i < 90; i++) h.Step(new(0, 0, North, 0, 0)); Assert.Equal(1u, h.Do(new Unstick())); h.Step(default); Assert.Equal(1u, me.LastCommand); Assert.True(Vector3.Distance(me.Feet, me.Campfire) < 0.5f); }

    [Fact] public void ClosingTellsEveryoneWhy() { var p = new Party(2, 60); p.Run(3); p.Host.Close("Supper time."); p.Run(1); Assert.All(p.Clients, c => { Assert.Equal(SessionState.Ended, c.State); Assert.Equal("Supper time.", c.Ended); }); }
    /// <summary>Everyone has the host's time of day, and each player their own difficulty.</summary>
    [Fact] public void GuestsShareTheSkyAndChooseTheirOwnDifficulty()
    {
        using var p = new Party(2, 150); p.World.Sky.Start = 6.9; p.Run(3); p.Clients[0].Do(new SetDifficulty(Difficulty.Gentle)); p.Run(2);
        foreach (var c in p.Clients) { Assert.Equal(p.World.Context.Now, c.World!.Context.Now, 0.0005); Assert.True(Saddlewild.Sim.World.WorldSky.IsNight(c.World.Context.Now)); }
        Assert.Equal((Difficulty.Gentle, Difficulty.Normal), (p.Clients[0].Me!.Difficulty, p.Clients[1].Me!.Difficulty)); Assert.Equal((Difficulty.Gentle, Difficulty.Normal), (p.OnHost(p.Clients[0]).Difficulty, p.OnHost(p.Clients[1]).Difficulty));
    }
    [Fact] public void ADifferentLandIsRefused() { using var p = new Party(1, 40, build: _ => new SimWorld(99)); p.Run(2); Assert.Contains("came out differently", p.Clients[0].Ended); Assert.DoesNotContain(p.World.Context.Actors, a => a is Hero); }
    [Fact] public void ADifferentVersionIsRefused()
    {
        var net = new BadNetwork(); var (w, me, _) = FirstField.Create(); using var host = new NetHost(w, me, net.Host); var line = net.Connect(); var m = new WireWriter(); m.U8(1); m.U16(Protocol.Version + 1); m.Text("Old"); line.Send(0, Channel.Events, m.Written);
        for (int i = 0; i < 5; i++) { net.Advance(17); host.Step(default); } Assert.True(line.TryReceive(out _, out _, out var data)); var r = new WireReader(data.Span); r.U8(); Assert.Contains("different versions", r.Text());
    }

    [Fact] public void NonsenseNeverHurtsTheHost()
    {
        var net = new BadNetwork(); var (w, me, _) = FirstField.Create(); using var host = new NetHost(w, me, net.Host); var r = new SimRandom(8); using var good = new NetClient(net.Connect(), new("Good", default)); var b = new byte[300]; Assert.Equal(SessionState.Connecting, good.State);
        for (int i = 0; i < 1500; i++)
        {
            net.Advance(17); if (i % 5 == 0) { var bad = net.Connect(); net.Advance(0.1); host.Step(default); var hello = new WireWriter(); hello.U8(1); hello.U16(Protocol.Version); hello.U64(WorldCheck.BuildStamp); hello.Text("Bad"); hello.U8(0); if (i % 10 == 0) bad.Send(0, Channel.Events, hello.Written);
                for (int k = 0; k < 4; k++) { int n = r.Range(0, b.Length); for (int j = 0; j < n; j++) b[j] = (byte)r.NextULong(); if (n > 0) b[0] = (byte)r.Range(0, 6); bad.Send(0, Channel.Events, b.AsSpan(0, n)); } net.Advance(1); host.Step(default); bad.Dispose(); }
            host.Step(new(0, 0, North, 0, 0)); good.Step(default); if (i == 20) Assert.Equal(SessionState.Playing, good.State);
        }
        Assert.Equal(SessionState.Playing, good.State); Assert.Equal(2, w.Context.Actors.Count(a => a is Hero)); Assert.True(float.IsFinite(me.Feet.Length()));
    }
    [Fact] public void NonsenseEndsAClientPolitely()
    {
        var r = new SimRandom(3); var b = new byte[200];
        for (int run = 0; run < 25; run++)
        {
            var net = new BadNetwork((ulong)run); var (w, me, _) = FirstField.Create(); using var host = new NetHost(w, me, net.Host); using var c = new NetClient(net.Connect(), new("Me", default));
            for (int i = 0; i < 90; i++)
            {
                net.Advance(17); host.Step(default); if (i > 40) { int n = r.Range(1, b.Length); for (int j = 0; j < n; j++) b[j] = (byte)r.NextULong(); b[0] = (byte)r.Range(32, 42); net.Host.Send(1, i % 2 == 0 ? Channel.Snapshot : Channel.Events, b.AsSpan(0, n)); }
                c.Step(default);
            }
            Assert.True(c.State == SessionState.Playing || c.Ended is { Length: > 0 });
        }
    }

    [Fact] public void SoloIsTheSameGameWithNobodyElse()
    {
        var (a, ha, _) = FirstField.Create(); var (b, hb, _) = FirstField.Create(); using var solo = new NetHost(b, hb); var bot = new FieldBot(a, ha); int events = 0;
        for (int i = 0; i < 3000; i++) { var f = bot.Next(); ha.Input = f; a.Step(); solo.Step(f); events += b.Events.Count; Assert.Equal(a.Events.Count, b.Events.Count); }
        Assert.Equal(ha.Feet, hb.Feet); Assert.Equal(ha.Xp, hb.Xp); Assert.True(events > 100);
    }

    /// <summary>The same over real sockets, through a relay that delays and loses packets. Takes real time.</summary>
    [Fact] public void TwoPlayersJoinOverRealSockets()
    {
        var (w, me, _) = FirstField.Create(); using var ears = UdpTransport.Listen(0); using var host = new NetHost(w, me, ears); using var relay = new BadRelay(0, ears.Port) { PingMs = 150, JitterMs = 20, Loss = 0.02f }; var hostBot = new FieldBot(w, me);
        NetClient[] all = [new(UdpTransport.Join("127.0.0.1:" + relay.Port), new("Ada", default)), new(UdpTransport.Join("127.0.0.1:" + relay.Port), new("Bo", default))]; var bots = new FieldBot?[2]; var due = new double[3]; var clock = Stopwatch.StartNew(); double last = 0;
        while (clock.Elapsed.TotalSeconds < 9)
        {
            relay.Pump(); double now = clock.Elapsed.TotalSeconds, d = Math.Min(0.1, now - last); last = now; for (due[2] += d; due[2] >= SimConst.Dt; due[2] -= SimConst.Dt) host.Step(hostBot.Next());
            for (int i = 0; i < 2; i++) for (due[i] += d * all[i].Rate; due[i] >= SimConst.Dt; due[i] -= SimConst.Dt) { if (bots[i] is null && all[i].World is { } mine && all[i].Me is { } h) bots[i] = new(mine, h, seed: (uint)i + 3); all[i].Step(bots[i]?.Next() ?? default); }
            Thread.Sleep(1);
        }
        foreach (var c in all) { say.WriteLine($"{c.State} {c.Ended} ping {c.PingMs}, {c.Stats.HitsConfirmed} of {c.Stats.HitsShown} hits, corrections 99% {At(c.Stats.CorrectionSizes, .99f):0.000}"); Assert.Equal(SessionState.Playing, c.State); Assert.True(c.PingMs >= 130);          // a busy build machine adds its own delay on top
            Assert.Equal(3, c.World!.Context.Actors.Count(a => a is Hero)); Assert.True(At(c.Stats.CorrectionSizes, .9f) < 0.1f); }          // one bite is a large share of nine seconds; the long runs above are stricter
        host.Close("Done."); var until = clock.Elapsed.TotalSeconds + 2; while (clock.Elapsed.TotalSeconds < until && all.Any(c => c.State != SessionState.Ended)) { relay.Pump(); ears.TryReceive(out _, out _, out _); foreach (var c in all) c.Step(default); Thread.Sleep(2); }
        Assert.All(all, c => Assert.Equal("Done.", c.Ended)); foreach (var c in all) c.Dispose();
    }

    /// <summary>A guest picks, cooks and eats at 150 ms over a line that drops messages. Both sides end with the same things, and only the cook is fed.</summary>
    [Fact] public void AGuestCooksAndEats()
    {
        bool press = false; using var p = new Party(2, 150, 0, 0.05f, packs: false); p.Script = c => new(0, press && c == p.Clients[0] ? Buttons.Interact : 0, default, 0, 0); p.Run(3); var c = p.Clients[0]; var h = p.OnHost(c); var other = p.OnHost(p.Clients[1]);
        ContentId cap = new("food.bell_cap"), stew = new("meal.bell_cap_stew"); h.Items!.Add(new ContentId("food.wild_barley"), 1); p.World.AddForage("forage.bell_cap", h.Feet.X + 1, h.Feet.Z); p.Run(1); int before = c.Me!.MaxHealth, others = other.MaxHealth;
        press = true; p.Run(0.1f); press = false; p.Run(1); Assert.Equal((2, 2), (h.Items.Count(cap), c.Me.Items!.Count(cap)));
        c.Do(new Make(new("recipe.meal.bell_cap_stew"))); Assert.Equal((0, 1), (c.Me.Items.Count(cap), c.Me.Items.Count(stew))); p.Run(1); Assert.Equal((0, 1, 0, 1), (h.Items.Count(cap), h.Items.Count(stew), c.Me.Items.Count(cap), c.Me.Items.Count(stew)));
        c.Do(new Eat(stew)); p.Run(1); Assert.Equal((0, 0), (h.Items.Count(stew), c.Me.Items.Count(stew))); Assert.Equal((stew, stew), (h.Meal!.Id, c.Me.Meal!.Id)); Assert.InRange(c.Me.MealLeft - h.MealLeft, 0, 1); Assert.True(c.Me.MaxHealth > before); Assert.Equal(h.MaxHealth, c.Me.MaxHealth); Assert.Equal(others, other.MaxHealth); Assert.Null(other.Meal);
        c.Do(new Make(new("recipe.gear.head.cap"))); p.Run(1); Assert.Equal(h.Items.Bag.Count, c.Me.Items.Bag.Count); h.MealLeft = .1f; p.Run(1); Assert.Null(c.Me.Meal); Assert.Equal(before, c.Me.MaxHealth);
    }

    [Fact] public void AGuestOpensAChestForThemselves()
    {
        bool press = false; using var p = new Party(2, 150, 0, 0.02f, packs: false); p.Script = c => new(0, press && c == p.Clients[0] ? Buttons.Interact : 0, default, 0, 0); p.Run(3); var (a, b) = (p.OnHost(p.Clients[0]), p.OnHost(p.Clients[1])); var t = p.World.Treasure.All[0]; var at = p.World.Treasure.PlaceOf(p.World.Context, t);
        a.Place(p.World.OnGround(at.X + 1.2f, at.Z), 0); b.Place(p.World.OnGround(at.X - 1.2f, at.Z), 0); p.Run(1.5f); Assert.NotNull(p.Clients[0].World!.Treasure.Near(p.Clients[0].World!.Context, p.Clients[0].Me!));
        int had = a.Items!.Bag.Count, others = b.Items!.Bag.Count, heard = 0, told = 0; p.After = c => { foreach (var e in c.World!.Events) if (e is TreasureOpened) { if (c == p.Clients[0]) heard++; else told++; } }; press = true; p.Run(0.1f); press = false; p.Run(1.5f);
        Assert.Equal((1, 0), (heard, told)); Assert.True(a.Items.Bag.Count > had); Assert.Equal(a.Items.Bag.Count, p.Clients[0].Me!.Items!.Bag.Count); Assert.Equal(others, b.Items.Bag.Count); Assert.False(b.Facts.Has(t.Fact));
    }

    /// <summary>Things change on your own screen at once, the host agrees, and the others see the weapon you built.</summary>
    [Theory] [InlineData(0, 0)] [InlineData(150, 0.05f)]
    public void ItemsAreTheHostsButAnswerAtOnce(float ping, float loss)
    {
        using var p = new Party(2, ping, 0, loss, packs: false) { Script = _ => default }; p.Run(3); var c = p.Clients[0]; var host = p.OnHost(c); var mine = c.Me!.Items!; string All(Inventory i) => System.Text.Json.JsonSerializer.Serialize((i.Bag.Select(b => b with { Traits = b.Traits ?? [] }), i.Equipped, i.Chest.Select(b => b with { Traits = b.Traits ?? [] })), new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        Assert.Equal(All(host.Items!), All(mine)); var copper = ItemIds.Cubes[CubeMaterial.Copper]; host.Items!.Add(copper, 6); var rare = new ItemInstance(Guid.NewGuid(), new("gear.body.coat"), 9, Rarity.Rare, 1, [], [ItemTrait.Hearty]); host.Items.Add(rare); p.Run(1); Assert.Equal(6, mine.Count(copper));

        var weapon = mine.Worn(Slots.Weapon)!.Uid; for (int i = 0; i < 5; i++) { c.Do(new PlaceCube(weapon, i < 4 ? new(0, (sbyte)(20 + i), 0, CubeMaterial.Copper) : new(-1, 20, 0, CubeMaterial.Copper))); Assert.Equal(i + 1, mine.Worn(Slots.Weapon)!.Cubes.Count); }
        if (ping > 0) Assert.Empty(host.Items.Worn(Slots.Weapon)!.Cubes); int flicker = 0; p.After = k => { if (k == c && mine.Worn(Slots.Weapon)!.Cubes.Count is not (5 or 4)) flicker++; }; p.Run(0.1f); c.Do(new RemoveCube(weapon, -1, 20, 0)); c.Do(new Equip(rare.Uid)); p.Run(2);
        Assert.Equal(0, flicker); Assert.Equal(All(host.Items), All(mine)); Assert.Equal(4, host.Look!.Cubes.Count); Assert.Equal(host.Gear, c.Me.Gear); Assert.Equal(host.MaxHealth, c.Me.MaxHealth); Assert.True(host.Gear.Health > 0);
        var seen = p.Clients[1].World!.Context.Actors.OfType<Hero>().Single(h => h.Id == host.Id); Assert.Null(seen.Items); Assert.Equal(host.Look.Cubes, seen.Look!.Cubes);
        var late = p.Join("Late"); p.Run(3); Assert.Equal(host.Look.Cubes, late.World!.Context.Actors.OfType<Hero>().Single(h => h.Id == host.Id).Look!.Cubes);

        // A request the host will not allow is undone, even if this machine thought it was fine.
        c.Me.Items!.Add(copper, 1); host.Items.Take(copper, 2); c.Do(new PlaceCube(weapon, new(-1, 20, 0, CubeMaterial.Copper))); p.Run(2); Assert.Equal(All(host.Items), All(mine)); Assert.Equal(4, mine.Worn(Slots.Weapon)!.Cubes.Count);
    }

    [Fact] public void LootIsToldOnlyToItsOwner()
    {
        using var p = new Party(2, 80, packs: false) { Script = _ => default }; var heard = new int[2]; p.After = c => heard[p.Clients.IndexOf(c)] += c.World?.Events.Count(e => e is LootGained) ?? 0; p.Run(2);
        var h = p.OnHost(p.Clients[0]); p.OnHost(p.Clients[1]).Items = null; var foe = p.World.AddEnemy("enemy.snapper_bruiser", 9, h.Feet + new Vector3(0, 0, -8), 1); foe.Health = 1; h.Riding = null;
        p.World.Context.Hazards.Add(new() { At = foe.Feet, From = h.Id, Power = 50, Radius = 3 }); p.Run(2); Assert.True(heard[0] >= 2, $"heard of {heard[0]}"); Assert.Equal(0, heard[1]);
    }
}
