using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core;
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
}
