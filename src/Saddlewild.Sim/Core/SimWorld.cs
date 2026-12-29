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
    public TamingSystem Taming => _taming;
    public SimContext Context { get; }
    public VoxelWorld Terrain { get; }
    /// <summary>Time of day and weather.</summary>
    public WorldSky Sky => Context.Sky;
    /// <summary>What happened in the last tick. Cleared at the start of the next.</summary>
    public IReadOnlyList<ISimEvent> Events => Context.Events;
    public Saddlewild.Sim.Quests.QuestSystem Quests { get; }
    public TreasureSystem Treasure { get; }
    /// <summary>Races, dungeons rung awake again and the Far Reach.</summary>
    public After.AfterStory After { get; }
    public PassageSystem Passages { get; }
    public StableSystem Stable { get; }
    public MountKits Kits { get; }
    public IReadOnlyList<ActionDef> SkillsOf(HeroClass c) => _heroes.Kit(c).Skills;

    sealed class PackSpawn { public Vector3 At; public int Level; public IReadOnlyList<string> Members = []; public float Empty, Again = 40; public int Id; public PackDef? Def; public bool Asleep; /* rung awake again: the level asked for, and no coming back until it is over */ public int Rung; }

    public SimWorld(uint seed, IContentDb? content = null, IWorldGenerator? generator = null, string heroTuning = "tuning.hero")
    {
        content ??= ContentDb.Load();
        Terrain = new VoxelWorld(generator ?? new ReachGenerator(), seed, ReachGenerator.WaterCube * SimConst.CubeSize + 0.35f);
        Context = new() { World = Terrain, Content = content, Sky = new(seed, content), Random = new(seed), Loot = new(seed ^ 0x100715) };
        var combat = new CombatResolver(); Kits = new(content, combat); _heroes = new(content, combat, Kits, heroTuning);
        // Order is part of the contract: input and skills, mounts, enemies, friends, calming, taming, the second seat, stable, treasure, items, trades, loot, rewards, what comes after the story, passages, then quests.
        _systems = [_heroes, new MountSystem(Kits, combat), new EnemySystem(combat), new FriendSystem(), new CalmSystem(), _taming = new(content), new SecondSeat(), Stable = new(Kits), Treasure = new(content), new ItemSystem(), new TradeSystem(), new LootSystem(), new RewardSystem(), After = new(this), Passages = new(content), Quests = new(content)];
    }

    public void Step()
    {
        Context.Tick++; Context.Events.Clear();
        foreach (var a in Context.Actors) { a.PrevFeet = a.Feet; a.PrevYaw = a.Yaw; }
        foreach (var s in _systems) { if (s == After) Fallen(); s.Step(Context); }       // replays and quests want to hear of a cleared pack in the same tick
        Context.Commands.Clear(); Respawn(); Campfires();
    }

    /// <summary>For tests that put events in by hand: lets everything that answers to events have its turn.</summary>
    internal void Settle() { foreach (var s in _systems.SkipWhile(s => s is not LootSystem)) { if (s == After) Fallen(); s.Step(Context); } }

    public Vector3 OnGround(float x, float z) => new(x, Terrain.GroundAt(x, z) + 0.01f, z);

    public Hero AddHero(HeroClass kind, int level, Vector3 at, float yaw = 0)
    {
        var h = new Hero { Id = Context.NewId(), Def = new("hero." + kind.ToString().ToLowerInvariant()), Class = kind, Level = level, Campfire = at, LastSafe = at, Skills = new(Context.Content, kind) };
        h.MaxHealth = h.Health = Formulas.PlayerHealth(level); h.Place(at, yaw); h.AimYaw = yaw; h.Grounded = true; Inventory.Fresh(Context.Content, h); HeroStats.Refresh(h); Context.Actors.Add(h); return h;
    }

    public Mount AddMount(string def, Hero owner, Vector3 at, string? tuning = null)
    {
        var m = MountRules.Create(Context, new(def), owner.Level, at, owner.Yaw, tuning); m.Owner = owner; owner.Companion = m; Context.Actors.Add(m);
        var record = MountCare.Fresh(owner, m.Kind.Kind, MountRules.NewGuid(ref Context.Random)); m.Record = record.Id; owner.Stable.Add(record); MountCare.Refresh(owner, m); m.Health = m.MaxHealth = MountRules.HealthOf(m); return m;
    }

    /// <summary>Puts a mount from the hero's stable beside them, in place of any they have out.</summary>
    public Mount? BringOut(Hero h, MountRecord record)
    {
        if (MountRules.DefOf(Context.Content, record.Kind) is not { } kind) return null;
        if (h.Companion is { } old) { if (old.Rider is not null) return null; if (old.Passenger is { } friend) SecondSeat.SetDown(Context, friend); Context.Actors.Remove(old); }
        var m = MountRules.Create(Context, kind.Id, record.Level, h.Feet, h.Yaw); m.Owner = h; m.Record = record.Id; MountCare.Refresh(h, m); m.Health = m.MaxHealth = MountRules.HealthOf(m); h.Companion = m; Context.Actors.Add(m); MountSystem.BringClose(Context, m, h, 4); return m;
    }

    /// <summary>A wild mount that roams around a place and can be tamed.</summary>
    /// <summary>Every place in data/mounts where wild mounts live.</summary>
    public void AddWildFromData() => _taming.AddFromData(OnGround);
    public Mount AddWild(string mount, float x, float z, int level, int breed = 0) => _taming.AddHome(Context, mount, OnGround(x, z), level, breed: breed);
    /// <summary>A mount caught in a snare. Its guards must be beaten before it can be freed.</summary>
    public Mount AddRescue(string mount, float x, float z, int level, params string[] guards) => _taming.AddHome(Context, mount, OnGround(x, z), level, true, guards.Length == 0 ? 0 : AddPack(x, z, level, guards));
    /// <summary>A bush that gives mount food, by its forage id.</summary>
    public Forage AddForage(string kind, float x, float z) => _taming.AddBush(Context, kind, OnGround(x, z));

    /// <summary>Everything in data/forage: what can be gathered across the land.</summary>
    public void AddPatchesFromData()
    {
        foreach (var p in Context.Content.All<PatchDef>())
            for (int i = 0, tries = 0; i < p.Count && tries < 40; tries++)
            {
                // Sunflower steps: evenly spread, never on one another, and the same every time.
                var at = p.Centre + p.Radius * MathF.Sqrt((tries + 0.5f) / (p.Count * 1.6f)) * new Vector2(MathF.Cos(tries * 2.4f), MathF.Sin(tries * 2.4f)); var ground = OnGround(at.X, at.Y);
                if (ground.Y > Terrain.WaterLevel + 0.3f && !Terrain.Overlaps(ground + new Vector3(0, 0.05f, 0), 0.5f, 1.5f)) { AddForage(p.Forage.Value, at.X, at.Y); i++; }
            }
    }

    public Enemy AddEnemy(string def, int level, Vector3 at, int pack = 0)
    {
        return EnemySystem.Spawn(Context, Context.Content.Get<EnemyDef>(new(def)), level, at, pack, Context.Random.NextFloat() * MathF.Tau - MathF.PI);
    }

    /// <summary>A pack that comes back some time after it is beaten, once nobody is near.</summary>
    public int AddPack(float x, float z, int level, params string[] members)
    {
        var p = new PackSpawn { At = OnGround(x, z), Level = level, Members = members, Id = _packs.Count + 1 }; _packs.Add(p); Fill(p); return p.Id;
    }
    /// <summary>Adds every pack in data/world. They sleep until a hero comes near.</summary>
    public void AddPacksFromData(Func<PackDef, bool>? which = null)
    {
        foreach (var d in Context.Content.All<PackDef>()) if (which?.Invoke(d) ?? true) _packs.Add(new PackSpawn { At = OnGround(d.Centre.X, d.Centre.Y), Level = d.Level, Members = d.Members, Id = _packs.Count + 1, Def = d, Again = d.Again, Asleep = true, Empty = float.MaxValue });
    }
    /// <summary>The number creatures of a pack from data carry in Enemy.Pack.</summary>
    public int PackNumber(string id) => _packs.Find(p => p.Def?.Id.Value == id)?.Id ?? 0;

    void Fill(PackSpawn p)
    {
        Place(p.Members, p.Level, p.At, p.Id); p.Empty = 0; p.Asleep = false;
    }
    /// <summary>Puts a company of creatures in a ring about a point.</summary>
    internal void Place(IReadOnlyList<string> members, int level, Vector3 at, int pack)
    {
        for (int i = 0; i < members.Count; i++)
        {
            float a = MathF.Tau * i / members.Count; var kind = Context.Content.Get<EnemyDef>(new(members[i]));
            AddEnemy(members[i], level, Room(at + Angles.Forward(a) * (members.Count == 1 ? 0 : 2.2f), kind), pack);
        }
    }

    /// <summary>Everything in these packs is back at once, at one level, and stays down once beaten until Rest.</summary>
    internal void Rouse(IReadOnlyList<string> packs, int level)
    {
        foreach (var p in Named(packs)) { Context.Actors.RemoveAll(a => a is Enemy e && e.Pack == p.Id); p.Rung = level; p.Asleep = true; p.Empty = 0; }
    }
    /// <summary>The packs go back to their own ways. What still stands leaves.</summary>
    internal void Rest(IReadOnlyList<string> packs)
    {
        foreach (var p in Named(packs)) { Context.Actors.RemoveAll(a => a is Enemy { Alive: true } e && e.Pack == p.Id); p.Rung = 0; p.Asleep = false; p.Empty = 0; }
    }
    IEnumerable<PackSpawn> Named(IReadOnlyList<string> packs) => _packs.Where(p => p.Def is { } d && packs.Contains(d.Id.Value[5..]));
    /// <summary>The pack from data behind a number that creatures carry.</summary>
    internal ContentId? PackOf(int number) => number >= 1 && number <= _packs.Count ? _packs[number - 1].Def?.Id : null;
    /// <summary>The nearest standing room, so nothing starts inside a rock, a tree or a tent. On some seeds a stream or the tide runs through a pack's home:
    /// then those who walk start on its bank, and those who swim where it is deep enough.</summary>
    Vector3 Room(Vector3 at, EnemyDef kind)
    {
        float deep = Terrain.WaterLevel - 1.4f; Vector3? dry = null;
        for (int k = 0; k < (kind.Swims ? 513 : 257); k++)
        {
            var near = k == 0 ? at : at + Angles.Forward(k * MathF.Tau / 8) * (0.75f * ((k - 1) / 8 + 1)); near = OnGround(near.X, near.Z); if (k > 0 && MathF.Abs(near.Y - at.Y) > 6) continue;
            if (kind.Swims != near.Y < deep) { if (dry is null && !Terrain.Overlaps(near, kind.BodyHalfWidth, kind.BodyHeight)) dry = near; continue; }
            for (int i = 0; i < (k == 0 ? 8 : 3); i++) { if (!Terrain.Overlaps(near, kind.BodyHalfWidth, kind.BodyHeight)) return near; near.Y += SimConst.CubeSize; }
        }
        return dry ?? OnGround(at.X, at.Z);
    }

    /// <summary>Tells when the last of a pack has fallen. The young of a boss go when it does.</summary>
    void Fallen()
    {
        int n = Context.Events.Count;
        for (int i = 0; i < n; i++)
        {
            if (CalmSystem.Settled(Context, Context.Events[i]) is not { Pack: > 0 } e) continue;
            if (e.Boss) EnemySystem.Dismiss(Context, e);
            if (e.Pack <= _packs.Count && _packs[e.Pack - 1].Def is { } pack && !Context.Actors.Exists(a => a is Enemy { Alive: true } o && o.Pack == e.Pack)) Context.Events.Add(new PackCleared(Context.Tick, pack.Id));
        }
    }

    IReadOnlyList<SpotDef>? _fires;
    /// <summary>Whoever comes to a campfire will wake there.</summary>
    void Campfires()
    {
        if (Context.Tick % 15 != 0) return;
        _fires ??= [.. Context.Content.All<SpotDef>().Where(s => s.Kind == SpotKind.Campfire)];
        foreach (var a in Context.Actors)
            if (a is Hero { Alive: true, Grounded: true } h)
                foreach (var f in _fires)
                {
                    var by = new Vector2(h.Feet.X, h.Feet.Z) - f.Centre; if (by.LengthSquared() > 36 || Vector2.DistanceSquared(new(h.Campfire.X, h.Campfire.Z), f.Centre) < 49) continue;
                    var at = Terrain.StandingAt(f.Centre.X + 2.2f, f.Centre.Y + 1.4f); h.Campfire = at; Context.Events.Add(new CampfireLit(Context.Tick, h.Id, f.Id));
                }
    }
    void Respawn()
    {
        if (Context.Tick % 60 != 0) return;
        foreach (var p in _packs)
        {
            bool alive = false, busy = false; float near = float.MaxValue; int level = 0; bool ready = p.Def is not { } d0 || d0.Needs is null && d0.Unless is null && d0.From == 0;
            foreach (var a in Context.Actors) { if (a is Enemy e && e.Pack == p.Id) { alive = true; busy |= e.Mood != EnemyMood.Idle; } if (a is not Hero h) continue; float d = Vector3.Distance(h.Feet, p.At); if (d < near) (near, level) = (d, h.Level); if (!ready && d < 115) ready = h.Level >= p.Def!.From && (p.Def.Needs is not { } need || h.Facts.Has(need)) && !(p.Def.Unless is { } gone && h.Facts.Has(gone)); }
            if (alive) { p.Empty = 0; if (p.Def is not null && near > 190 && !busy) { Context.Actors.RemoveAll(a => a is Enemy e && e.Pack == p.Id); p.Asleep = true; } continue; }
            if (p.Asleep) { if (near < 115 && (ready || p.Rung > 0)) { if (p.Def is { } def) p.Level = p.Rung > 0 ? p.Rung : def.LevelFor(level); Fill(p); } }
            else if (p.Rung > 0) { }
            else if ((p.Empty += 1) > p.Again && near > 45) { if (p.Def is null) Fill(p); else p.Asleep = true; }
            else if (p.Def is { } gone && near < 45 && p.Empty > LateSeconds && (near > 10 || p.Empty > LateSeconds * 2) && Missed(gone, p.At)) p.Asleep = true;
        }
    }
    const float LateSeconds = 25;
    /// <summary>A friend beat this pack before somebody here came, and their quest still asks for it. They need not go away and wait.</summary>
    bool Missed(PackDef p, Vector3 at)
    {
        foreach (var a in Context.Actors) if (a is Hero { Alive: true } h && Vector3.Distance(h.Feet, at) < 45 && !h.Facts.Has("cleared." + p.Id.Value) && Saddlewild.Sim.Quests.QuestLog.AsksFor(Context.Content, p, h.Facts)) return true;
        return false;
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
            if (CalmSystem.Settled(ctx, ctx.Events[i]) is not { } e) continue; float worth = ctx.Events[i] is BeastCalmed ? CalmSystem.Worth : 1;
            foreach (var a in ctx.Actors)
                if (a is Hero h && (h.Alive || h.DownLeft > 0) && Vector3.Distance(h.Feet, e.Feet) < 60) Grant(ctx, h, (int)(Formulas.EnemyXp(h.RewardLevel(e.Level)) * worth) * Formulas.RankXp(e.Kind.Rank), e.Centre);
        }
    }
    public static void Grant(SimContext ctx, Hero h, int xp, Vector3 at)
    {
        if (h.Level >= Formulas.LevelCap) { MountCare.Learn(ctx, h, xp); return; }
        h.Xp += xp; ctx.Events.Add(new XpGained(ctx.Tick, h.Id, xp, at));
        while (h.Level < Formulas.LevelCap && h.Xp >= Formulas.XpToNext(h.Level))
        {
            h.Xp -= Formulas.XpToNext(h.Level); h.Level++; HeroStats.Refresh(h); h.Health = h.MaxHealth;
            ctx.Events.Add(new LevelledUp(ctx.Tick, h.Id, h.Level));
        }
        if (h.Level >= Formulas.LevelCap) h.Xp = 0;
        MountCare.Learn(ctx, h, xp);
    }
}
