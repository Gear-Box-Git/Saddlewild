using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Core;

/// <summary>The whole running game, one tick at a time. Solo play, the tests and the server all drive this same class.</summary>
public sealed class SimWorld
{
    readonly ISimSystem[] _systems; readonly HeroSystem _heroes;
    readonly List<PackSpawn> _packs = []; readonly TamingSystem _taming;
    public SimContext Context { get; }
    public VoxelWorld Terrain { get; }
    /// <summary>What happened in the last tick. Cleared at the start of the next.</summary>
    public IReadOnlyList<ISimEvent> Events => Context.Events;
    public Saddlewild.Sim.Quests.QuestSystem Quests { get; }
    public TreasureSystem Treasure { get; }
    public IReadOnlyList<ActionDef> ClassSkills => _heroes.Skills;

    sealed class PackSpawn { public Vector3 At; public int Level; public string[] Members = []; public float Empty; public int Id; }

    public SimWorld(uint seed, IContentDb? content = null, IWorldGenerator? generator = null, string heroTuning = "tuning.hero")
    {
        content ??= ContentDb.Load();
        Terrain = new VoxelWorld(generator ?? new ReachGenerator(), seed, ReachGenerator.WaterCube * SimConst.CubeSize + 0.35f);
        Context = new() { World = Terrain, Content = content, Random = new(seed), Loot = new(seed ^ 0x100715) };
        var combat = new CombatResolver(); _heroes = new(content, combat, heroTuning);
        // Order is part of the contract: input and skills, mounts, enemies, friends, taming, treasure, items, loot, rewards, then quests.
        _systems = [_heroes, new MountSystem(content, combat), new EnemySystem(combat), new FriendSystem(), _taming = new(content), Treasure = new(content), new ItemSystem(), new LootSystem(), new RewardSystem(), Quests = new(content)];
    }

    public void Step()
    {
        Context.Tick++; Context.Events.Clear();
        foreach (var a in Context.Actors) { a.PrevFeet = a.Feet; a.PrevYaw = a.Yaw; }
        foreach (var s in _systems) s.Step(Context);
        Context.Commands.Clear(); Respawn();
    }

    public Vector3 OnGround(float x, float z) => new(x, Terrain.GroundAt(x, z) + 0.01f, z);

    public Hero AddHero(HeroClass kind, int level, Vector3 at, float yaw = 0)
    {
        var h = new Hero { Id = Context.NewId(), Def = new("hero." + kind.ToString().ToLowerInvariant()), Class = kind, Level = level, Campfire = at, LastSafe = at };
        h.MaxHealth = h.Health = Formulas.PlayerHealth(level); h.Place(at, yaw); h.AimYaw = yaw; h.Grounded = true; Inventory.Fresh(Context.Content, h); HeroStats.Refresh(h); Context.Actors.Add(h); return h;
    }

    public Mount AddMount(string def, Hero owner, Vector3 at, string tuning = "tuning.ride.emberjack")
    {
        var m = MountRules.Create(Context, new(def), owner.Level, at, owner.Yaw, tuning); m.Owner = owner; owner.Companion = m; Context.Actors.Add(m);
        var record = new MountRecord(MountRules.NewGuid(ref Context.Random), m.Kind.Kind, 0, "", owner.Level, 0, 0, []); m.Record = record.Id; owner.Stable.Add(record); return m;
    }

    /// <summary>Puts a mount from the hero's stable beside them, in place of any they have out.</summary>
    public Mount? BringOut(Hero h, MountRecord record)
    {
        MountDef? kind = null; foreach (var k in Context.Content.All<MountDef>()) if (k.Kind == record.Kind) kind = k; if (kind is null) return null;
        if (h.Companion is { } old) { if (old.Rider is not null) return null; Context.Actors.Remove(old); }
        var m = MountRules.Create(Context, kind.Id, h.Level, h.Feet, h.Yaw); m.Owner = h; m.Record = record.Id; h.Companion = m; Context.Actors.Add(m); MountSystem.BringClose(Context, m, h, 4); return m;
    }

    /// <summary>A wild mount that roams around a place and can be tamed.</summary>
    public Mount AddWild(string mount, float x, float z, int level) => _taming.AddHome(Context, mount, OnGround(x, z), level);
    /// <summary>A mount caught in a snare. Its guards must be beaten before it can be freed.</summary>
    public Mount AddRescue(string mount, float x, float z, int level, params string[] guards) => _taming.AddHome(Context, mount, OnGround(x, z), level, true, guards.Length == 0 ? 0 : AddPack(x, z, level, guards));
    /// <summary>A bush that gives mount food, by its forage id.</summary>
    public Forage AddForage(string kind, float x, float z) => _taming.AddBush(Context, kind, OnGround(x, z));

    public Enemy AddEnemy(string def, int level, Vector3 at, int pack = 0)
    {
        var kind = Context.Content.Get<EnemyDef>(new(def)); bool big = kind.Rank != EnemyRank.Normal;
        var e = new Enemy { Id = Context.NewId(), Def = kind.Id, Kind = kind, Side = Side.Beasts, Level = level, Pack = pack, Home = at, WanderTo = at, HalfWidth = big ? 0.75f : 0.45f, Height = big ? 1.8f : 0.85f, OrbitSign = Context.Random.NextFloat() < 0.5f ? -1 : 1 };
        e.MaxHealth = e.Health = Math.Max(1, (int)(Formulas.EnemyHealth(level, kind.Rank) * kind.HealthScale));
        e.Place(at, Context.Random.NextFloat() * MathF.Tau - MathF.PI); e.Grounded = true; Context.Actors.Add(e); return e;
    }

    /// <summary>A pack that comes back some time after it is beaten, once nobody is near.</summary>
    public int AddPack(float x, float z, int level, params string[] members)
    {
        var p = new PackSpawn { At = OnGround(x, z), Level = level, Members = members, Id = _packs.Count + 1 }; _packs.Add(p); Fill(p); return p.Id;
    }
    void Fill(PackSpawn p)
    {
        for (int i = 0; i < p.Members.Length; i++)
        {
            float a = MathF.Tau * i / p.Members.Length; var at = p.At + Angles.Forward(a) * 2.2f;
            AddEnemy(p.Members[i], p.Level, OnGround(at.X, at.Z), p.Id);
        }
        p.Empty = 0;
    }
    void Respawn()
    {
        if (Context.Tick % 60 != 0) return;
        foreach (var p in _packs)
        {
            bool alive = false, near = false;
            foreach (var a in Context.Actors) { if (a is Enemy e && e.Pack == p.Id) alive = true; if (a is Hero h && Vector3.Distance(h.Feet, p.At) < 45) near = true; }
            if (alive) p.Empty = 0; else if ((p.Empty += 1) > 40 && !near) Fill(p);
        }
    }
}

/// <summary>Experience for everyone near a defeated creature, and level-ups.</summary>
public sealed class RewardSystem : ISimSystem
{
    public void Step(SimContext ctx)
    {
        int count = ctx.Events.Count;
        for (int i = 0; i < count; i++)
        {
            if (ctx.Events[i] is not ActorDefeated d || ctx.Find(d.Actor) is not Enemy e) continue;
            foreach (var a in ctx.Actors)
                if (a is Hero h && (h.Alive || h.DownLeft > 0) && Vector3.Distance(h.Feet, e.Feet) < 60) Grant(ctx, h, Formulas.EnemyXp(e.Level) * (e.Kind.Rank == EnemyRank.Elite ? 5 : 1), e.Centre);
        }
    }
    public static void Grant(SimContext ctx, Hero h, int xp, Vector3 at)
    {
        if (h.Level >= Formulas.LevelCap) return;
        h.Xp += xp; ctx.Events.Add(new XpGained(ctx.Tick, h.Id, xp, at));
        while (h.Level < Formulas.LevelCap && h.Xp >= Formulas.XpToNext(h.Level))
        {
            h.Xp -= Formulas.XpToNext(h.Level); h.Level++; HeroStats.Refresh(h); h.Health = h.MaxHealth;
            if (h.Companion is { } m) m.Level = h.Level;
            ctx.Events.Add(new LevelledUp(ctx.Tick, h.Id, h.Level));
        }
        if (h.Level >= Formulas.LevelCap) h.Xp = 0;
    }
}
