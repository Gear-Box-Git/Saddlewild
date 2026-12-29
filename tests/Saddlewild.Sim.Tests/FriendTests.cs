using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Xunit;

public class FriendTests
{
    static (SimWorld, Hero Ada, Hero Bo) Two(bool packs = false)
    {
        var (w, ada, _) = FirstField.Create(packs: packs); var bo = w.AddHero(HeroClass.Warden, ada.Level, ada.Feet + new Vector3(1.5f, 0, 0)); for (int i = 0; i < 30; i++) w.Step(); return (w, ada, bo);
    }
    /// <summary>Falls as a hero does in play: a creature's blow, through the same rules.</summary>
    static void Fell(SimWorld w, Hero h)
    {
        var foe = w.AddEnemy("enemy.snapper", 9, h.Feet + new Vector3(0, 0, -1.2f)); h.Health = 1; for (int i = 0; i < 1200 && h.Alive; i++) w.Step(); Assert.False(h.Alive); w.Context.Actors.Remove(foe);
    }
    static int Until(SimWorld w, Func<bool> done, int most = 3000) { int i = 0; for (; i < most && !done(); i++) w.Step(); return i; }

    [Fact] public void AFriendCanHelpYouUp()
    {
        var (w, ada, bo) = Two(); bo.Place(bo.Feet + new Vector3(8, 0, 0), 0); Fell(w, ada); Assert.InRange(ada.DownLeft, 15, 20); var where = ada.Feet;
        bo.Place(w.OnGround(ada.Feet.X + 1, ada.Feet.Z), 0); bo.Health = bo.MaxHealth; bo.Input = new(0, Buttons.Interact, default, 0, 0); int took = Until(w, () => ada.Alive);
        Assert.InRange(took, 145, 160); Assert.Contains(w.Events, e => e is HelpedUp u && u.Hero == ada.Id && u.By == bo.Id); Assert.Equal(ada.MaxHealth * 2 / 5, ada.Health); Assert.True(Vector3.Distance(where, ada.Feet) < 1); Assert.Equal(0, ada.DownLeft);
        w.Step(); Assert.True(ada.Alive);
    }
    [Fact] public void WithoutHelpYouGoToTheCampfireAndCanChooseTo()
    {
        foreach (bool hurry in new[] { false, true })
        {
            var (w, ada, bo) = Two(); bo.Place(bo.Feet + new Vector3(8, 0, 0), 0); Fell(w, ada); if (hurry) ada.Input = new(0, Buttons.Interact, default, 0, 0); int took = Until(w, () => ada.Alive);
            if (hurry) Assert.InRange(took, 60, 180); else Assert.InRange(took, 1100, 1300); Assert.True(Vector3.Distance(ada.Feet, ada.Campfire) < 1); Assert.Equal(ada.MaxHealth, ada.Health);
        }
    }
    [Fact] public void AloneOrWithNobodyLeftThereIsNoWait()
    {
        var (w, ada, bo) = Two(); w.Context.Actors.Remove(bo); Fell(w, ada); Assert.Equal(0, ada.DownLeft); Assert.True(Until(w, () => ada.Alive) < 200);
        (w, ada, bo) = Two(); bo.Place(bo.Feet + new Vector3(8, 0, 0), 0); Fell(w, ada); Fell(w, bo); w.Step(); Assert.Equal(0, ada.DownLeft); Assert.True(Until(w, () => ada.Alive && bo.Alive) < 200);
    }
    [Fact] public void CreaturesLastLongerAgainstMoreHeroesAndGoBackAfterwards()
    {
        var (w, ada, bo) = Two(); var foe = w.AddEnemy("enemy.snapper", 9, ada.Feet + new Vector3(0, 0, -10)); int alone = foe.MaxHealth; foe.Health = alone / 2; Until(w, () => foe.Crowd == 2);
        Assert.Equal((int)(alone * 1.6f), foe.MaxHealth); Assert.InRange(foe.Health, foe.MaxHealth * .48f, foe.MaxHealth * .56f);
        foreach (var h in new[] { ada, bo }) h.Place(w.OnGround(h.Feet.X + 90, h.Feet.Z), 0); Until(w, () => foe.Crowd == 1); Assert.Equal(alone, foe.MaxHealth); Assert.Equal(alone, foe.Health);
    }
    [Fact] public void AloneCreaturesAreAsTheyWere()
    {
        var (w, ada, bo) = Two(); w.Context.Actors.Remove(bo); var foe = w.AddEnemy("enemy.snapper", 9, ada.Feet + new Vector3(0, 0, -6)); int alone = foe.MaxHealth; for (int i = 0; i < 300; i++) { ada.Health = ada.MaxHealth; w.Step(); } Assert.Equal(alone, foe.MaxHealth); Assert.Equal(1, foe.Crowd);
    }
    [Fact] public void FriendsOfDifferentLevelsFightAsEquals()
    {
        var (w, low, _) = FirstField.Create(packs: false); low.Level = 3; var high = w.AddHero(HeroClass.Warden, 15, low.Feet + new Vector3(2, 0, 0)); for (int i = 0; i < 30; i++) w.Step(); Assert.Equal((3, 15), (low.PartyLow, low.PartyHigh)); Assert.Equal((3, 15), (high.PartyLow, high.PartyHigh));
        Assert.Equal(new[] { 3, 9, 15 }, new[] { 1, 9, 20 }.Select(low.LevelAgainst)); Assert.Equal(6, low.RewardLevel(15)); Assert.Equal(3, high.RewardLevel(3));
        var foe = w.AddEnemy("enemy.snapper", 9, low.Feet + new Vector3(0, 0, -30)); var c = new CombatResolver(); uint hit = 90000;
        int Deal(Hero h) { foe.Health = foe.MaxHealth; return c.Resolve(w.Context, new(h.Id, foe.Id, ++hit, w.Context.Tick, (float)Saddlewild.Sim.Progression.Formulas.WeaponPower(h.Level), DamageSource.Basic, Vector3.UnitZ, 0, 0, 0)).Damage; }
        double Hurt(Hero h) { h.Health = h.MaxHealth = Saddlewild.Sim.Progression.Formulas.PlayerHealth(h.Level); h.SafeLeft = 0; h.Armour = 0; return c.Resolve(w.Context, new(foe.Id, h.Id, ++hit, w.Context.Tick, 40, DamageSource.Enemy, Vector3.UnitZ, 0, 0, 0)).Damage / (double)h.MaxHealth; }
        Assert.InRange(Deal(low) - Deal(high), -1, 1); Assert.InRange(Hurt(low) - Hurt(high), -0.02, 0.02);
        high.Place(w.OnGround(high.Feet.X + 90, high.Feet.Z), 0); for (int i = 0; i < 30; i++) w.Step(); Assert.Equal(3, low.LevelAgainst(9)); Assert.Equal(15, high.LevelAgainst(9)); Assert.Equal(15, low.RewardLevel(15));
    }
    static ItemInstance Put(Hero h, string id, int count) { h.Items!.Add(new(id), count); return h.Items.Bag.Last(i => i.Def.Value == id); }
    static void Say(SimWorld w, params (Hero, IHeroCommand)[] what) { foreach (var c in what) w.Context.Commands.Add(c); w.Step(); }
    static TradeTable Table(SimWorld w, Hero h) => w.Events.OfType<TradeTable>().Single(t => t.Hero == h.Id);

    [Fact] public void ATradeChangesHandsOnlyWhenBothAgreeToTheSameTable()
    {
        var (w, ada, bo) = Two(); string cube = ItemIds.Cubes[CubeMaterial.Oak].Value; var cubes = Put(ada, cube, 7); var scrap = Put(bo, ItemIds.Scrap.Value, 5); int adaScrap = ada.Items!.Count(ItemIds.Scrap), boCubes = bo.Items!.Count(new(cube));
        Say(w, (ada, new AskToTrade(bo.Id))); Assert.Contains(w.Events, e => e is TradeAsked a && a.Hero == bo.Id && a.From == ada.Id); Say(w, (bo, new AskToTrade(ada.Id))); Assert.Empty(Table(w, ada).Mine);
        Say(w, (ada, new OfferItem(cubes.Uid, 4)), (bo, new OfferItem(scrap.Uid, 5))); var t = Table(w, bo); Assert.Equal(4, t.Theirs.Single().Count); Say(w, (bo, new AgreeToTrade(t.Version))); Assert.True(Table(w, ada).TheyAgreed);
        // Changing the offer takes the other's yes away, and an old yes no longer counts.
        Say(w, (ada, new OfferItem(cubes.Uid, 3))); Assert.False(Table(w, bo).Agreed); Say(w, (bo, new AgreeToTrade(t.Version)), (ada, new AgreeToTrade(Table(w, ada).Version))); Assert.Contains(w.Events, e => e is Refused r && r.Hero == bo.Id); Assert.Equal(7, ada.Items.Count(new(cube)));
        Say(w, (bo, new AgreeToTrade(Table(w, bo).Version))); Assert.Equal(2, w.Events.Count(e => e is TradeEnded { Made: true }));
        Assert.Equal((4, boCubes + 3, adaScrap + 5, 0), (ada.Items.Count(new(cube)), bo.Items.Count(new(cube)), ada.Items.Count(ItemIds.Scrap), bo.Items.Bag.Count(i => i.Uid == scrap.Uid)));
    }
    [Fact] public void ATradeCannotTakeWhatIsWornGoneOrFarAway()
    {
        var (w, ada, bo) = Two(); var cubes = Put(ada, ItemIds.Cubes[CubeMaterial.Oak].Value, 3); Say(w, (ada, new AskToTrade(bo.Id))); Say(w, (bo, new AskToTrade(ada.Id)));
        foreach (var bad in new[] { new OfferItem(ada.Items!.Worn(Slots.Weapon)!.Uid, 1), new OfferItem(cubes.Uid, 4), new OfferItem(Guid.NewGuid(), 1) }) { Say(w, (ada, bad)); Assert.Contains(w.Events, e => e is Refused r && r.Hero == ada.Id); }
        Say(w, (ada, new OfferItem(cubes.Uid, 3))); uint v = Table(w, bo).Version; Say(w, (bo, new AgreeToTrade(v))); ada.Items.Take(cubes.Def, 1); w.Step(); Assert.Empty(Table(w, bo).Theirs); Assert.False(Table(w, bo).Agreed);
        bo.Place(w.OnGround(bo.Feet.X + 20, bo.Feet.Z), 0); w.Step(); Assert.Equal(2, w.Events.Count(e => e is TradeEnded { Made: false })); Assert.Equal(2, ada.Items.Count(cubes.Def));
    }
}
