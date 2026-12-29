// Measures handling and balance of the first field with scripted players. Run: dotnet run -c Release --project tools/Trials
using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Progression;
using Saddlewild.Sim.Items;

var north = new Vector2(0, -1);
Console.WriteLine("RIDING                    0-12 m/s   90° turn (speed kept)   about-turn, room used   slalom    body sideways");
foreach (string t in new[] { "tuning.ride.emberjack" })
{
    var (w, h, m) = Saddled(t); float start = 0; while (Speed(m) < 12 && start < 6) { Go(w, h, north); start += SimConst.Dt; }
    float turn = 0, low = 99; while (MathF.Abs(Angles.Wrap(m.Yaw + MathF.PI / 2)) > 0.17f && turn < 4) { Go(w, h, new(1, 0)); turn += SimConst.Dt; low = MathF.Min(low, Speed(m)); }
    (w, h, m) = Saddled(t); for (int i = 0; i < 150; i++) Go(w, h, north);
    var at = m.Feet; float back = 0, room = 0; while (m.Velocity.Z < 11 && back < 5) { Go(w, h, -north); back += SimConst.Dt; room = MathF.Max(room, Vector3.Distance(at, m.Feet)); }
    (w, h, m) = Saddled(t); var origin = m.Feet; float time = 0, side = 0; int n = 0;
    for (int gate = 1; gate <= 6; gate++)
    {
        var goal = origin + new Vector3(gate % 2 == 0 ? 5 : -5, 0, -11 * gate);
        while (Angles.Flat(goal - m.Feet).Length() > 2 && time < 40) { var d = Angles.FlatUnit(goal - m.Feet, m.Forward); Go(w, h, new(d.X, d.Z)); time += SimConst.Dt; if (Speed(m) > 3) { side += MathF.Abs(Angles.Wrap(Angles.Of(m.Velocity) - m.Yaw)); n++; } }
    }
    Console.WriteLine($"{t,-24} {start,6:0.00} s {turn,10:0.00} s ({low / 13,4:0%}) {back,16:0.00} s, {room,4:0.0} m {time,10:0.0} s {side / n * 57.3f,12:0.0}°");
}

Console.WriteLine("\nSWING AIM, stick up to 40° off   swings that hit   snapper kill time, one on one");
foreach (string t in new[] { "tuning.hero" })
{
    var r = Enumerable.Range(0, 24).AsParallel().Select(s => Duel(t, s, -2)).ToArray();
    Console.WriteLine($"{t,-32} {r.Sum(x => x.Hits) / (double)r.Sum(x => x.Swings),10:0%} {r.Average(x => x.Time),22:0.0} s");
}

Console.WriteLine("\nCLASSES (level 9), same packs    kill time, one on one");
foreach (var c in Enum.GetValues<HeroClass>()) { var r = Enumerable.Range(0, 16).AsParallel().Select(s => Duel("tuning.hero", s, -2, c, true)).ToArray(); Console.WriteLine($"{c,-32} {r.Average(x => x.Time),22:0.0} s"); }
foreach (var c in Enum.GetValues<HeroClass>()) {
Console.WriteLine($"\n{c,-23}  player   player     wins   seconds   health lost   s per snapper");
foreach (bool foot in new[] { true, false }) foreach (float skill in new[] { 0.3f, 0.6f, 0.95f }) foreach (int pack in new[] { 1, 3, 4 })
{
    var r = Enumerable.Range(0, 16).AsParallel().Select(s => Fight(pack, skill, foot, s, c)).ToArray();
    Console.WriteLine($"{(foot ? "on foot" : "mounted")}, pack {pack} of {r[0].Size}    skill {skill:0.00} {r.Count(x => x.Won) / 16.0,8:0%} {r.Average(x => x.Time),8:0.0} {r.Average(x => x.Lost),12:0%} {r.Average(x => x.Time) / r[0].Size,12:0.0}");
} }

Console.WriteLine("\nSKILL POINTS, level 20: damage a second against sturdy snappers, compared with no points spent");
foreach (var c in Enum.GetValues<HeroClass>())
{
    float Dps(bool ranks, int path, int foes) => Enumerable.Range(0, 8).AsParallel().Average(s => Output(c, ranks, path, foes, s));
    float one = Dps(false, -1, 1), four = Dps(false, -1, 4); string Row(bool ranks, int path) => $"{Dps(ranks, path, 1) / one - 1,6:+0%;-0%} /{Dps(ranks, path, 4) / four - 1,5:+0%;-0%}"; var b = new SkillBook(ContentDb.Load(), c); var paths = b.Nodes.Where(n => n.Column == SkillColumn.Path).Select(n => n.Id.Value[5..]).ToArray();
    Console.WriteLine($"{c,-12} (one foe / four)   all ranks {Row(true, -1)}   {paths[0]} {Row(false, 0)}   {paths[1]} {Row(false, 1)}   ranks and {paths[0]} {Row(true, 0)}   ranks and {paths[1]} {Row(true, 1)}");
}

Console.WriteLine("\nWEAPON CUBES, 32 of one kind   one snapper, attacks only    pack of 5 on foot    pack of 5 mounted");
foreach (int kind in new[] { -1, 0, 1, 2, 3 })
{
    float one = Enumerable.Range(0, 24).AsParallel().Average(s => Duel("tuning.hero", s, kind).Time), foot = Enumerable.Range(0, 24).AsParallel().Average(s => Fight(3, 0.6f, true, s, kind: kind).Time), ride = Enumerable.Range(0, 24).AsParallel().Average(s => Fight(3, 0.6f, false, s, kind: kind).Time);
    Console.WriteLine($"{(kind < 0 ? "none" : ((CubeMaterial)kind).ToString()),-32} {one,18:0.0} s {foot,20:0.0} s {ride,18:0.0} s");
}

Console.WriteLine("\nMOTHER SNAPPER, level 7, careful player    on foot: wins, seconds, health lost    mounted");
foreach (var c in Enum.GetValues<HeroClass>())
{
    string Line(bool foot) { var r = Enumerable.Range(0, 12).AsParallel().Select(s => Boss(7, 0.8f, foot, s, c)).ToArray(); var won = r.Where(x => x.Won).ToArray(); return $"{won.Length / 12.0,8:0%} {(won.Length == 0 ? 0 : won.Average(x => x.Time)),8:0} s {r.Average(x => x.Lost),8:0%}"; }
    Console.WriteLine($"{c,-40} {Line(true)}      {Line(false)}");
}

/// Only the count and material of cubes matter to the rules once they are placed.
static void Load(Hero h, int kind)
{
    if (kind < 0) return; var i = h.Items!; var w = i.Worn(Slots.Weapon)! with { Cubes = [.. Enumerable.Range(0, 32).Select(n => new WeaponCube((sbyte)n, 0, 0, (CubeMaterial)kind))] };
    i.Load([w], i.Equipped, []); HeroStats.Refresh(h);
}
Console.WriteLine("\nMOTHER SNAPPER            player     wins   seconds to win   health lost   topples   into walls");
foreach (int level in new[] { 6, 7 }) foreach (bool foot in new[] { true, false }) foreach (float skill in new[] { 0.3f, 0.6f, 0.95f })
{
    var r = Enumerable.Range(0, 12).AsParallel().Select(s => Boss(level, skill, foot, s)).ToArray(); var won = r.Where(x => x.Won).ToArray();
    Console.WriteLine($"level {level} {(foot ? "on foot" : "mounted")}    skill {skill:0.00} {won.Length / 12.0,8:0%} {won.Select(x => x.Time).DefaultIfEmpty().Average(),12:0} {r.Average(x => x.Lost),16:0%} {r.Average(x => x.Topples),9:0.0} {r.Average(x => x.Walls),9:0.0}");
}

Console.WriteLine("\nVALLEY PACKS (Warden of their level, no cubes)   on foot: wins   seconds   health lost      mounted: wins   seconds   health lost");
foreach (string id in new[] { "haywain_start.1", "millers_rise.1", "reedbank_camp.1", "reedbank_camp.2", "hare_warren.1", "bandit_weir.1", "bandit_weir.2", "southwater_landing.1" })
{
    var f = Enumerable.Range(0, 12).AsParallel().Select(s => Valley(id, 0.6f, true, s)).ToArray(); var m = Enumerable.Range(0, 12).AsParallel().Select(s => Valley(id, 0.6f, false, s)).ToArray();
    Console.WriteLine($"{id,-44} {f.Count(x => x.Won) / 12.0,12:0%} {f.Average(x => x.Time),9:0} {f.Average(x => x.Lost),13:0%} {m.Count(x => x.Won) / 12.0,18:0%} {m.Average(x => x.Time),9:0} {m.Average(x => x.Lost),13:0%}");
}

static float Speed(Actor a) => Angles.Flat(a.Velocity).Length();
static void Go(SimWorld w, Hero h, Vector2 move) { h.Input = new(w.Context.Tick, 0, move, 0, 0); w.Step(); }
static (SimWorld, Hero, Mount) Saddled(string tuning)
{
    var (w, h, m) = FirstField.Create(tuning: tuning, packs: false); MountSystem.Climb(w.Context, m, h); m.Place(w.OnGround(0, 25), 0); for (int i = 0; i < 10; i++) Go(w, h, default); return (w, h, m);
}
static (int Swings, int Hits, float Time) Duel(string tuning, int seed, int kind, HeroClass c = HeroClass.Warden, bool skills = false)
{
    var (w, h, m) = FirstField.Create((uint)seed, packs: false, heroTuning: tuning, kind: c); w.Context.Actors.Remove(m); h.Companion = null; Load(h, kind); var e = w.AddEnemy("enemy.snapper", 9, w.OnGround(0, -3), 1); e.Kind = e.Kind with { Attacks = [e.Kind.Attacks[0] with { Power = 0.001f }] };
    var bot = new FieldBot(w, h, kind == -2 ? 0.5f : 0.95f, (uint)seed + 1) { OnFootOnly = true, AimError = skills ? 0.3f : 0.7f }; int swings = 0, hits = 0, i = 0;
    for (; i < 60 * 60 && e.Alive; i++) { h.Input = bot.Next(); if (!skills) h.Input = h.Input with { Held = h.Input.Held & (Buttons.Attack | Buttons.Dodge) }; w.Step(); foreach (var x in w.Events) { if (x is ActionStarted a && a.Actor == h.Id) swings++; if (x is DamageDealt d && d.Hit.Target == e.Id) hits++; } }
    return (swings, hits, i / 60f);
}
static float Output(HeroClass c, bool ranks, int path, int foes, int seed)
{
    var (w, h, m) = FirstField.Create((uint)seed, packs: false, kind: c); w.Context.Actors.Remove(m); h.Companion = null; h.Level = 20; HeroStats.Refresh(h); h.Health = h.MaxHealth; var b = h.Skills!; b.Respec();
    if (ranks) foreach (var n in b.Nodes.Take(4)) while (b.Raise(n.Id, 20) is null) { } if (path >= 0) b.Raise(b.Nodes.Where(n => n.Column == SkillColumn.Path).ElementAt(path).Id, 20);
    for (int i = 0; i < foes; i++) { var e = w.AddEnemy("enemy.snapper", 20, w.OnGround(i * 2 - 3, -4 - i % 2), 1); e.MaxHealth = e.Health = 10_000_000; }
    var bot = new FieldBot(w, h, 0.8f, (uint)seed + 1) { OnFootOnly = true, AimError = 0.3f, Pack = 1 }; long dealt = 0;
    for (int i = 0; i < 60 * 60; i++) { h.Health = h.MaxHealth; h.Input = bot.Next(); w.Step(); foreach (var x in w.Events) if (x is DamageDealt d && d.Hit.Attacker == h.Id) dealt += d.Hit.Damage; }
    return dealt / 60f;
}
static (bool Won, float Time, double Lost, int Size) Fight(int pack, float skill, bool foot, int seed, HeroClass c = HeroClass.Warden, int kind = -1)
{
    var (w, h, m) = FirstField.Create(kind: c); Load(h, kind); if (foot) { w.Context.Actors.Remove(m); h.Companion = null; }
    int size = w.Context.Actors.Count(a => a is Enemy e && e.Pack == pack); var first = w.Context.Actors.OfType<Enemy>().First(e => e.Pack == pack);
    h.Place(w.OnGround(first.Home.X + 8, first.Home.Z + 24), 0); m.Place(w.OnGround(first.Home.X + 10, first.Home.Z + 24), 0);
    foreach (var e in w.Context.Actors.OfType<Enemy>().Where(e => e.Pack != pack).ToArray()) w.Context.Actors.Remove(e);
    var bot = new FieldBot(w, h, skill, (uint)seed * 31 + 7) { Pack = pack, OnFootOnly = foot, AimError = 0.3f }; double lost = 0; int t = 0;
    for (int i = 0; i < 60 * 180; i++)
    {
        h.Input = bot.Next(); w.Step(); if (w.Context.Actors.Any(a => a is Enemy { Mood: EnemyMood.Fight })) t++;
        foreach (var x in w.Events) if (x is DamageDealt d && d.Hit.Target == h.Id) lost += d.Hit.Damage / (double)h.MaxHealth;
        if (!h.Alive) return (false, t / 60f, lost, size); if (!w.Context.Actors.Any(a => a is Enemy { Alive: true })) return (true, t / 60f, lost, size);
    }
    return (false, t / 60f, lost, size);
}
static (bool Won, float Time, double Lost, int Topples, int Walls) Boss(int level, float skill, bool foot, int seed, HeroClass c = HeroClass.Warden)
{
    var w = new SimWorld(FirstField.Seed); w.AddPacksFromData(); int pack = w.PackNumber("pack.snapper_hollow.boss"); var h = w.AddHero(c, level, w.OnGround(20, -340)); if (!foot) w.AddMount("mount.emberjack", h, w.OnGround(24, -340));
    for (int i = 0; i < 61; i++) { h.Place(w.OnGround(20, -340), 0); w.Step(); } w.Context.Actors.RemoveAll(a => a is Enemy e && e.Pack != pack); h.Health = h.MaxHealth; h.Place(w.OnGround(20, -372), 0);
    var her = w.Context.Actors.OfType<Enemy>().Single(); var bot = new FieldBot(w, h, skill, (uint)seed * 7 + 3) { Pack = pack, OnFootOnly = foot, AimError = 0.3f }; double lost = 0; int t = 0, topples = 0, walls = 0;
    for (; t < 60 * 600 && h.Alive && her.Alive; t++)
    {
        h.Input = bot.Next(); w.Step();
        foreach (var x in w.Events) { if (x is DamageDealt d && d.Hit.Target == h.Id) lost += d.Hit.Damage / (double)h.MaxHealth; if (x is Toppled p) { if (p.Seconds > 3.3f) walls++; else topples++; } }
    }
    return (!her.Alive, t / 60f, lost, topples, walls);
}
static (bool Won, float Time, double Lost) Valley(string id, float skill, bool foot, int seed)
{
    var w = new SimWorld(FirstField.Seed); w.AddPacksFromData(p => p.Id.Value == "pack." + id); var def = w.Context.Content.Get<Saddlewild.Sim.Content.PackDef>(new("pack." + id)); var town = w.Context.Content.Get<Saddlewild.Sim.World.LocationDef>(new("location.marrow_ford")).Centre; var way = def.Centre + Vector2.Normalize(town - def.Centre) * 22; var at = Clear(w, way);      // coming from town
    var h = w.AddHero(HeroClass.Warden, def.Level, at); if (!foot) w.AddMount("mount.emberjack", h, at + new Vector3(2, 0, 0)); for (int i = 0; i < 61 && !w.Context.Actors.Any(a => a is Enemy); i++) w.Step();
    var bot = new FieldBot(w, h, skill, (uint)seed * 13 + 5) { Pack = w.PackNumber(def.Id.Value), OnFootOnly = foot, AimError = 0.3f }; double lost = 0; int t = 0;
    for (int i = 0; i < 60 * 240; i++)
    {
        h.Input = bot.Next(); w.Step(); if (w.Context.Actors.Any(a => a is Enemy { Mood: EnemyMood.Fight })) t++;
        foreach (var x in w.Events) if (x is DamageDealt d && d.Hit.Target == h.Id) lost += d.Hit.Damage / (double)h.MaxHealth;
        if (!h.Alive) return (false, t / 60f, lost); if (!w.Context.Actors.Any(a => a is Enemy { Alive: true })) return (true, t / 60f, lost);
    }
    return (false, t / 60f, lost);
}
static Vector3 Clear(SimWorld w, Vector2 at) { for (int k = 0; ; k++) { var p = w.OnGround(at.X + k % 7 - 3, at.Y + k / 7 - 3); if (k > 48 || !w.Terrain.Overlaps(p, 0.5f, 2)) return p; } }
