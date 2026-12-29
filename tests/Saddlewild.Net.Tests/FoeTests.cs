using System.Numerics;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core;
using Xunit;

/// <summary>What a guest at 150 ms sees and does of the enemy toolkit.</summary>
public class FoeTests
{
    [Fact] public void AGuestCalmsABeastByKeepingStill()
    {
        using var p = new Party(2, 150, 10, 0.01f, packs: false) { Script = _ => default }; p.Run(2); var c = p.Clients[0]; var h = p.OnHost(c); foreach (var k in p.Clients) p.World.Context.Actors.Remove(p.OnHost(k).Companion!);
        var hare = p.World.AddEnemy("enemy.fraught_hare", 9, p.World.OnGround(h.Feet.X, h.Feet.Z - 3), 1); hare.Mood = EnemyMood.Fight; hare.Target = h; hare.Health = hare.MaxHealth / 3; hare.AttackWait = 9; p.Run(2);
        var seen = c.World!.Context.Actors.OfType<Enemy>().Single(); Assert.Same(seen, CalmSystem.Near(c.World.Context, c.Me!)); float most = 0; bool hummed = false, told = false;
        p.After = k => { if (k.World is not { } w || w.Context.Find(hare.Id) is not Enemy e) return; most = MathF.Max(most, e.Calm); hummed |= e.Hummed; told |= k == p.Clients[1] && w.Events.Any(x => x is BeastCalmed); }; int t = 0;
        p.Script = k => k == c && t++ is > 5 and < 9 ? new(0, Buttons.Interact, default, 0, 0) : default; p.Run(5);
        Assert.True(hummed && most > 0.6f, $"{most}"); Assert.True(told, "the other guest never heard"); Assert.Equal(EnemyMood.Calm, hare.Mood); Assert.Equal(EnemyMood.Calm, seen.Mood); Assert.False(seen.Alive);
        Vector3 was = seen.Feet; p.Run(8); Assert.True(Vector3.Distance(was, seen.Feet) > 0.5f, "it stands frozen"); Assert.Equal(1, h.Facts.Get("calmed.any"));
    }

    [Fact] public void ALateGuestSeesALimbThatIsAlreadyGone()
    {
        // The limbs come from data, so this lends some to a creature that both machines know.
        var db = ContentDb.Load(); var def = db.Get<EnemyDef>(new("enemy.mother_snapper"));
        using var p = new Party(1, 60, packs: false) { Script = _ => default }; p.Run(2); var h = p.OnHost(p.Clients[0]); var e = p.World.AddEnemy(def.Id.Value, 9, p.World.OnGround(h.Feet.X, h.Feet.Z - 16), 1); e.Kind = e.Kind with { Parts = [new("left", 90, 0.1f), new("right", -90, 0.1f)] }; p.Run(1);
        CombatResolver.Break(p.World.Context, e, 1); Assert.Equal(2, e.Broken); p.Join("Late"); p.Run(3); var late = p.Clients[1].World!.Context.Actors.OfType<Enemy>().Single(); Assert.Equal(2, late.Broken);
    }
}
