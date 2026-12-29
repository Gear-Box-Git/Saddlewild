using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core;
using Xunit;

public class DifficultyTests
{
    static (SimWorld, Hero, Mount, Enemy) Start(Difficulty d)
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 9, w.OnGround(0, 4)); var m = w.AddMount("mount.emberjack", h, w.OnGround(4, 4)); var e = w.AddEnemy("enemy.snapper", 9, w.OnGround(0, -20));
        w.Context.Commands.Add((h, new SetDifficulty(d))); w.Step(); return (w, h, m, e);
    }
    static int Blow(SimWorld w, Actor by, Actor on, DamageSource s) => new CombatResolver().Resolve(w.Context, new(by.Id, on.Id, w.Context.NewHit(), w.Context.Tick, 40, s, Vector3.UnitX, 0, 0, 0)).Damage;

    [Fact] public void EachLevelScalesWhatOnePlayerTakesAndDeals()
    {
        var (n, nh, nm, ne) = Start(Difficulty.Normal); float took = Blow(n, ne, nh, DamageSource.Enemy), pet = Blow(n, ne, nm, DamageSource.Enemy), dealt = Blow(n, nh, ne, DamageSource.Basic);
        foreach (var d in ContentDb.Load().All<DifficultyDef>())
        {
            var (w, h, m, e) = Start(d.Level); Assert.Equal(d.Level, h.Difficulty);
            Assert.Equal(took * d.Taken, Blow(w, e, h, DamageSource.Enemy), 1f); Assert.Equal(pet * d.Taken, Blow(w, e, m, DamageSource.Enemy), 1f); Assert.Equal(dealt * d.Dealt, Blow(w, h, e, DamageSource.Basic), 1f); Assert.Equal(ne.MaxHealth, e.MaxHealth);
        }
    }
    [Fact] public void EveryLevelIsDefinedAndNormalChangesNothing()
    {
        var all = ContentDb.Load().All<DifficultyDef>(); Assert.Equal(Enum.GetValues<Difficulty>(), all.Select(d => d.Level).Order()); var n = all.Single(d => d.Level == Difficulty.Normal); Assert.Equal((1f, 1f), (n.Taken, n.Dealt));
        var by = all.OrderBy(d => d.Level).ToArray(); for (int i = 1; i < by.Length; i++) Assert.True(by[i].Taken > by[i - 1].Taken && by[i].Dealt < by[i - 1].Dealt);
    }
    [Fact] public void AMadeUpLevelIsIgnored() { var (_, h, _, _) = Start((Difficulty)99); Assert.Equal(Difficulty.Normal, h.Difficulty); }
}
