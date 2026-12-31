using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Balance;

/// <summary>How well a hero is equipped. Plain is the class's first weapon and nothing else; Usual is what someone who picks things up wears at that level;
/// Best is a Bellforged weapon with all 32 cubes of the kind that does most here.</summary>
public enum Kitted : byte { Plain, Usual, Best }

/// <param name="Mount">Null for someone who fights on foot.</param>
/// <param name="Path">Which of the class's two specialisations to fight as, 0 or 1. It decides the weapon at every level.</param>
public sealed record Fighter(HeroClass Class, MountKind? Mount, int Level, Kitted Gear = Kitted.Usual, float Skill = 0.7f, int Path = 0, Difficulty Difficulty = Difficulty.Normal);

/// <param name="Seconds">From the first blow or shot begun to the last creature falling.</param>
/// <param name="Lost">Health lost, in whole bars.</param>
public readonly record struct Bout(bool Won, float Seconds, float Lost, int Kills);

/// <summary>Fights with the game's own rules and scripted players, for tuning and for tests that hold the tuning in place.
/// Everything comes from content, so a new mount, creature or skill rank is measured as soon as it is in data.</summary>
public static class Lab
{
    public const string Snapper = "enemy.snapper", Bruiser = "enemy.snapper_bruiser", Mother = "enemy.mother_snapper";
    static readonly IContentDb Db = ContentDb.Load();

    /// <summary>On foot, then every mount the game has so far.</summary>
    public static IReadOnlyList<MountKind?> Mounts { get; } = [null, .. Db.All<MountDef>().Select(m => (MountKind?)m.Kind).Order()];

    /// <summary>Spreads every point the hero has over whatever works, dearest first: class skills and Saddle Strike in turn, then the rest.</summary>
    public static void SpendPoints(Hero h)
    {
        if (h.Skills is not { } book) return; bool any = true;
        while (any && book.Left(h.Level) > 0) { any = false; foreach (var n in book.Nodes) any |= book.Raise(n.Id, h.Level) is null; }
    }

    /// <summary>How many cubes someone who uses what they find has on their weapon.</summary>
    public static int UsualCubes(int level) => Math.Clamp((level - 1) * 4, 0, Formulas.MaxWeaponCubes);

    /// <summary>Puts a plain weapon of the kind that brings this specialisation, 0 or 1, in the hero's hand.</summary>
    public static void Arm(Hero h, int path)
    {
        if (h.Items is not { } bag || h.Skills is not { } book) return; var kind = book.WeaponFor(book.Nodes.Where(n => n.Column == SkillColumn.Path).ElementAt(path)); if (h.Weapon == kind) return;
        var i = new ItemInstance(Guid.NewGuid(), Db.All<ItemDef>().First(d => d.Model == kind.Id.Value).Id, h.Level, Rarity.Common, 1, []); bag.Add(i); bag.Do(new Equip(i.Uid)); HeroStats.Refresh(h);
    }

    public static void Equip(Hero h, Fighter f)
    {
        Arm(h, f.Path);
        if (f.Gear == Kitted.Plain || h.Items is not { } bag) return;
        int n = f.Gear == Kitted.Best ? Formulas.MaxWeaponCubes : UsualCubes(f.Level);
        var best = f.Mount is null ? CubeMaterial.Copper : CubeMaterial.SaddleGold;
        // Only number and material count for the rules, so the places do not matter here. The usual weapon has some of each kind.
        var cubes = Enumerable.Range(0, n).Select(i => new WeaponCube((sbyte)i, 0, 0, f.Gear == Kitted.Best ? best : (CubeMaterial)(i % 4)));
        var weapon = bag.Worn(Slots.Weapon)! with { Cubes = [.. cubes], Level = f.Gear == Kitted.Best ? f.Level : Math.Max(1, f.Level - 1), Rarity = f.Gear == Kitted.Best ? Rarity.Bellforged : f.Level < 4 ? Rarity.Common : f.Level < 12 ? Rarity.Fine : Rarity.Rare };
        var all = new List<ItemInstance> { weapon }; var worn = new Dictionary<string, Guid> { [Slots.Weapon] = weapon.Uid };
        foreach (string slot in Slots.All)
        {
            if (slot == Slots.Weapon || f.Gear == Kitted.Usual && f.Level < 3) continue;
            if (Db.All<ItemDef>().Where(d => d.Slot == slot && d.Weight > 0 && d.MinLevel <= f.Level && d.Suits(f.Class)).MaxBy(d => d.Weight) is not { } d) continue;
            var i = new ItemInstance(Guid.NewGuid(), d.Id, weapon.Level, weapon.Rarity, 1, []); all.Add(i); worn[slot] = i.Uid;
        }
        bag.Load(all, worn, []); HeroStats.Refresh(h); h.Health = h.MaxHealth;
    }

    /// <summary>One fight in open ground. The creatures have the hero's level unless told otherwise.</summary>
    public static Bout Fight(Fighter f, uint seed, string[] foes, int? level = null, float limit = 120)
    {
        var (w, h) = Place(f, 0, 4); int at = level ?? f.Level;
        for (int i = 0; i < foes.Length; i++) { var spot = Angles.Forward(MathF.Tau * i / foes.Length) * (foes.Length == 1 ? 0 : 2.2f); w.AddEnemy(foes[i], at, w.OnGround(spot.X, spot.Z - 12), 1); }
        return Run(w, h, f, seed, 1, limit);
    }

    /// <summary>A boss in its own arena, at any level: where its pack lives, with the hero some way off on the side given in degrees.</summary>
    public static Bout Boss(Fighter f, uint seed, int? level = null, string boss = Mother, float side = 180, float away = 16)
    {
        var at = Db.All<PackDef>().First(p => p.Members.Contains(boss)).Centre; var from = Angles.Forward(side * MathF.PI / 180) * away;
        var (w, h) = Place(f, at.X + from.X, at.Y + from.Z); w.AddEnemy(boss, level ?? f.Level, w.OnGround(at.X, at.Y), 1); return Run(w, h, f, seed, 1, 600);
    }

    static (SimWorld, Hero) Place(Fighter f, float x, float z)
    {
        var w = new SimWorld(FirstField.Seed, Db); var h = w.AddHero(f.Class, f.Level, w.OnGround(x, z)); h.Difficulty = f.Difficulty; SpendPoints(h); Equip(h, f);
        if (f.Mount is { } kind) { var m = w.AddMount(Db.All<MountDef>().First(d => d.Kind == kind).Id.Value, h, w.OnGround(x + 2.6f, z), TuningOf(kind)); MountSystem.Climb(w.Context, m, h); }
        return (w, h);
    }
    static string TuningOf(MountKind k) => "tuning.ride." + k.ToString().ToLowerInvariant();

    static Bout Run(SimWorld w, Hero h, Fighter f, uint seed, int pack, float limit)
    {
        w.Context.Random = new(seed * 7919u + 11); var bot = new FieldBot(w, h, f.Skill, seed * 31 + 7) { Pack = pack, OnFootOnly = f.Mount is null, AimError = 0.3f };
        float lost = 0; int start = -1, kills = 0;
        for (int t = 0; t < limit * SimConst.TicksPerSecond; t++)
        {
            h.Input = bot.Next(); w.Step(); bool left = false;
            foreach (var e in w.Events)
                switch (e)
                {
                    case ActionStarted a when start < 0 && a.Actor == h.Id: case ChargeBegan or DropBegan when start < 0: start = t; break;
                    case DamageDealt d when d.Hit.Target == h.Id: lost += d.Hit.Damage / (float)h.MaxHealth; break;
                    case ActorDefeated d when w.Context.Find(d.Actor) is Enemy: kills++; break;
                }
            foreach (var a in w.Context.Actors) left |= a is Enemy { Alive: true } e && (e.Pack == pack);
            if (!h.Alive || !left) return new(!left, (t - Math.Max(0, start) + 1) / (float)SimConst.TicksPerSecond, lost, kills);
        }
        return new(false, limit, lost, kills);
    }

    /// <summary>The same fight many times over.</summary>
    public static Summary Many(int times, Func<uint, Bout> fight)
    {
        var all = new Bout[times]; Parallel.For(0, times, i => all[i] = fight((uint)i + 1)); var won = all.Where(b => b.Won).Select(b => b.Seconds).Order().ToArray();
        return new(won.Length / (float)times, won.Length == 0 ? float.NaN : won[won.Length / 2], won.Length == 0 ? float.NaN : won[won.Length / 10], won.Length == 0 ? float.NaN : won[won.Length * 9 / 10], all.Average(b => b.Lost));
    }
}
/// <param name="Seconds">The middle fight of those won; Quick and Slow are the tenth and the ninetieth in a hundred.</param>
public readonly record struct Summary(float Won, float Seconds, float Quick, float Slow, float Lost);
