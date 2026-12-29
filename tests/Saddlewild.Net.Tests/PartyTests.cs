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
        say.WriteLine($"95% {At(all, .95f):0.000} m, 99% {At(all, .99f):0.000} m"); Assert.True(At(all, 0.95f) < 0.02f && At(all, 0.99f) < 0.4f, $"{At(all, .95f)} {At(all, .99f)}");
    }

    [Fact] public void FourPlayersOnAPoorLineKeepPlaying()
    {
        using var p = new Party(4, 220, 60, 0.08f); p.Run(45);
        foreach (var c in p.Clients) { Assert.Equal(SessionState.Playing, c.State); Assert.Equal(4, c.World!.Context.Actors.Count(a => a is Hero)); Assert.True(Vector3.Distance(c.Me!.Feet, p.OnHost(c).Feet) < 12); Assert.True(c.Stats.HitsConfirmed > 5); }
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
    [Fact] public void TheHostsOwnChoicesWorkTheSameWay()
    { var (w, me, _) = FirstField.Create(packs: false); using var h = new NetHost(w, me); for (int i = 0; i < 90; i++) h.Step(new(0, 0, North, 0, 0)); Assert.Equal(1u, h.Do(new Unstick())); h.Step(default); Assert.Equal(1u, me.LastCommand); Assert.True(Vector3.Distance(me.Feet, me.Campfire) < 0.5f); }

    [Fact] public void ClosingTellsEveryoneWhy() { var p = new Party(2, 60); p.Run(3); p.Host.Close("Supper time."); p.Run(1); Assert.All(p.Clients, c => { Assert.Equal(SessionState.Ended, c.State); Assert.Equal("Supper time.", c.Ended); }); }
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
                for (int k = 0; k < 4; k++) { int n = r.Range(0, b.Length); for (int j = 0; j < n; j++) b[j] = (byte)r.NextULong(); if (n > 0) b[0] = (byte)r.Range(0, 5); bad.Send(0, Channel.Events, b.AsSpan(0, n)); } net.Advance(1); host.Step(default); bad.Dispose(); }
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
                net.Advance(17); host.Step(default); if (i > 40) { int n = r.Range(1, b.Length); for (int j = 0; j < n; j++) b[j] = (byte)r.NextULong(); b[0] = (byte)r.Range(32, 41); net.Host.Send(1, i % 2 == 0 ? Channel.Snapshot : Channel.Events, b.AsSpan(0, n)); }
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
