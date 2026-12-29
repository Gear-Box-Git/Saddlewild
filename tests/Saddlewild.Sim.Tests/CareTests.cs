using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;
using Saddlewild.Sim.Save;
using Xunit;
namespace Saddlewild.Sim.Tests;

public class CareTests
{
    static (SimWorld W, Hero H, MountRecord Own, MountRecord Other) Two(int level = 6, int other = 6)
    {
        var (w, h, _) = FirstField.Create(packs: false); h.Level = level; h.Stable[0] = h.Stable[0] with { Level = level, Bond = 0 }; h.Stable.Add(new(Guid.NewGuid(), MountKind.Emberjack, 0, "", other, 0, 0, [])); return (w, h, h.Stable[0], h.Stable[1]);
    }
    static string? Send(SimWorld w, Hero h, MountOrder o) { w.Context.Commands.Add((h, o)); w.Step(); string? why = null; foreach (var e in w.Events) if (e is Refused r) why = r.Why; return why; }
    static ItemInstance Give(Hero h, string id, int? level = null, Rarity rarity = Rarity.Common) { var i = new ItemInstance(Guid.NewGuid(), new(id), level ?? h.Level, rarity, 1, []); Assert.False(h.Items!.Add(i)); return i; }
    static MountRecord Rec(Hero h, MountRecord r) => h.Stable.Single(m => m.Id == r.Id);

    [Fact] public void AMountLearnsWithItsHeroAndCatchesUpButNeverPasses()
    {
        var (w, h, own, other) = Two(6, 2); w.Step(); int need = (int)Formulas.XpToNext(2);
        Assert.Null(w.Stable.Do(w.Context, h, new ChooseMount(other.Id))); MountCare.Learn(w.Context, h, (need + 1) / 2); Assert.Equal(3, Rec(h, other).Level); Assert.Equal(3, h.Companion!.Level); Assert.Equal(6, Rec(h, own).Level);
        for (int i = 0; i < 200; i++) MountCare.Learn(w.Context, h, need); Assert.Equal(6, Rec(h, other).Level); Assert.True(Rec(h, other).Xp <= h.Xp);
        w.Step(); w.Step(); for (int i = 0; i < 20; i++) w.Step(); Assert.Equal(MountRules.HealthOf(h.Companion), h.Companion.MaxHealth);
    }

    [Fact] public void BondGrowsByRidingFightingAndFeeding()
    {
        var (w, h, own, _) = Two(); MountSystem.Climb(w.Context, h.Companion!, h); for (int i = 0; i < 60 * 20; i++) { h.Input = new(w.Context.Tick, 0, new(0, -1), i * 0.004f, 0); w.Step(); }
        int ridden = Rec(h, own).Bond; Assert.InRange(ridden, 1, 4); Assert.True(h.Items!.Add(new("food.ember_pepper"), 2) == false); int had = h.Items.Count(new("food.ember_pepper"));
        Assert.Null(Send(w, h, new FeedMount(own.Id))); Assert.Equal(had - 1, h.Items.Count(new("food.ember_pepper"))); Assert.InRange(Rec(h, own).Bond, ridden + MountCare.FeedBond, ridden + MountCare.FeedBond + 1); Assert.Contains("full", Send(w, h, new FeedMount(own.Id))); Assert.Equal(had - 1, h.Items.Count(new("food.ember_pepper")));
        h.Items.Take(new("food.ember_pepper"), had - 1); Assert.Contains("none", Send(w, h, new FeedMount(h.Stable[1].Id)));
    }

    [Fact] public void HeartsAndSkillsMakeAMountStronger()
    {
        Assert.Equal(0, MountCare.Hearts(59)); Assert.Equal(1, MountCare.Hearts(60)); Assert.Equal(5, MountCare.Hearts(int.MaxValue)); Assert.Equal(1, MountCare.Along(2000));
        var (_, h, own, _) = Two(12, 12); h.Skills = new(ContentDb.Load(), h.Class, new Dictionary<string, int>()); Assert.Equal(default, MountCare.GearOf(h, own).Gear);
        var most = MountCare.GearOf(h, own with { Bond = 2000 }).Gear; Assert.Equal(0.25f, most.Bite, 2); Assert.Equal(0.2f, most.Health, 2); Assert.Equal(most, most.Rounded());
        h.Skills = new(ContentDb.Load(), h.Class, new Dictionary<string, int> { ["riding.bond"] = 2, ["riding.whistle"] = 1 }); var g = MountCare.GearOf(h, own).Gear; Assert.Equal(0.16f, g.Bite, 2); Assert.Equal(0.2f, g.Rest, 2); Assert.Equal(0.08f, g.Call, 2);
    }

    [Fact] public void TackIsWornByOneMountAtATimeAndMakesItFaster()
    {
        var (w, h, own, other) = Two(); int used = h.Items!.Used; var fast = Give(h, "tack.saddle.racing"); var plain = Give(h, "tack.saddle.trail"); w.Step(); var was = h.Companion!.RunSpeed; TackChanged? told = null;
        w.Context.Commands.Add((h, new PutOnTack(own.Id, fast.Uid))); w.Step(); foreach (var e in w.Events) told = e as TackChanged ?? told; Assert.Equal("tack.saddle.racing", told!.Look.Saddle); Assert.Equal(was * 1.07f, h.Companion.RunSpeed, 2); Assert.Equal(used + 1, h.Items.Used);
        Assert.NotNull(h.Items.WhyNot(new BreakDown(fast.Uid))); Assert.Null(Send(w, h, new PutOnTack(own.Id, plain.Uid))); Assert.Equal([plain.Uid], Rec(h, own).Tack); Assert.Null(Send(w, h, new PutOnTack(other.Id, plain.Uid))); Assert.Empty(Rec(h, own).Tack); Assert.Equal([plain.Uid], Rec(h, other).Tack);
        Assert.Null(Send(w, h, new TakeOffTack(other.Id, plain.Uid))); Assert.Equal(used + 2, h.Items.Used); Assert.Null(h.Items.WhyNot(new BreakDown(plain.Uid))); Assert.NotNull(h.Items.WhyNot(new Equip(plain.Uid)));
        Assert.Contains("not for a mount", Send(w, h, new PutOnTack(own.Id, h.Items.Bag.First(i => h.Items.Def(i)!.Slot is not null).Uid)));
    }

    [Fact] public void ArmourOnAMountTurnsBlows()
    {
        var (w, h, own, _) = Two(); w.Step(); Assert.Equal(0, h.Companion!.Armour); Assert.Null(Send(w, h, new PutOnTack(own.Id, Give(h, "tack.barding.copper").Uid))); Assert.InRange(h.Companion.Armour, 21, 23); Assert.True(MountRules.HealthOf(h.Companion) > MountRules.Health(h.Companion.Level));
    }

    [Fact] public void NamesAreCleanedAndTheLastMountStays()
    {
        var (w, h, own, other) = Two(); Assert.Null(Send(w, h, new NameMount(own.Id, "  Cin\nder\u202E and a very long tail "))); Assert.Equal("Cinder and a ver", Rec(h, own).Name); Assert.Null(Send(w, h, new NameMount(own.Id, ""))); Assert.Equal("Emberjack", MountCare.NameOf(Rec(h, own)));
        MountSystem.Climb(w.Context, h.Companion!, h); Assert.Contains("step off", Send(w, h, new ReleaseMount(own.Id)));
    }

    [Fact] public void LettingTheCompanionGoBringsAnother()
    {
        var (w, h, own, other) = Two(); var piece = Give(h, "tack.bell.brass"); Assert.Null(Send(w, h, new PutOnTack(own.Id, piece.Uid))); Assert.Null(Send(w, h, new ReleaseMount(own.Id))); Assert.Equal(other.Id, Assert.Single(h.Stable).Id); Assert.Equal(other.Id, h.Companion!.Record); Assert.Single(w.Context.Actors.OfType<Mount>()); Assert.False(h.Items!.IsWorn(piece.Uid));
        Assert.Contains("only mount", Send(w, h, new ReleaseMount(other.Id)));
    }

    [Fact] public void OrdersForAnothersMountAreRefused()
    { var (w, h, _, _) = Two(); Assert.Contains("not yours", Send(w, h, new NameMount(Guid.NewGuid(), "Mine"))); }

    [Fact] public void EveryoneWithAMountFindsTackNowAndThen()
    {
        var db = ContentDb.Load(); var r = new SimRandom(8); foreach (int level in new[] { 1, 15, 30 }) { var seen = new HashSet<string>(); for (int i = 0; i < 300; i++) { var got = LootSystem.Tack(db, level, Rarity.Fine, ref r); var d = db.Get<ItemDef>(got.Def); Assert.True(d.MinLevel <= level); seen.Add(d.Tack!); } Assert.Equal(3, seen.Count); }
    }
}
