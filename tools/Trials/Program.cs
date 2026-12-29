// Measures handling and balance of the first field with scripted players. Run: dotnet run -c Release --project tools/Trials
using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;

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
    var r = Enumerable.Range(0, 24).AsParallel().Select(s => Duel(t, s)).ToArray();
    Console.WriteLine($"{t,-32} {r.Sum(x => x.Hits) / (double)r.Sum(x => x.Swings),10:0%} {r.Average(x => x.Time),22:0.0} s");
}

Console.WriteLine("\nCLASSES (level 9), same packs    kill time, one on one");
foreach (var c in Enum.GetValues<HeroClass>()) { var r = Enumerable.Range(0, 16).AsParallel().Select(s => Duel("tuning.hero", s, c, true)).ToArray(); Console.WriteLine($"{c,-32} {r.Average(x => x.Time),22:0.0} s"); }
foreach (var c in Enum.GetValues<HeroClass>()) {
Console.WriteLine($"\n{c,-23}  player   player     wins   seconds   health lost   s per snapper");
foreach (bool foot in new[] { true, false }) foreach (float skill in new[] { 0.3f, 0.6f, 0.95f }) foreach (int pack in new[] { 1, 3, 4 })
{
    var r = Enumerable.Range(0, 16).AsParallel().Select(s => Fight(pack, skill, foot, s, c)).ToArray();
    Console.WriteLine($"{(foot ? "on foot" : "mounted")}, pack {pack} of {r[0].Size}    skill {skill:0.00} {r.Count(x => x.Won) / 16.0,8:0%} {r.Average(x => x.Time),8:0.0} {r.Average(x => x.Lost),12:0%} {r.Average(x => x.Time) / r[0].Size,12:0.0}");
} }

static float Speed(Actor a) => Angles.Flat(a.Velocity).Length();
static void Go(SimWorld w, Hero h, Vector2 move) { h.Input = new(w.Context.Tick, 0, move, 0, 0); w.Step(); }
static (SimWorld, Hero, Mount) Saddled(string tuning)
{
    var (w, h, m) = FirstField.Create(tuning: tuning, packs: false); MountSystem.Climb(w.Context, m, h); m.Place(w.OnGround(0, 25), 0); for (int i = 0; i < 10; i++) Go(w, h, default); return (w, h, m);
}
static (int Swings, int Hits, float Time) Duel(string tuning, int seed, HeroClass kind = HeroClass.Warden, bool skills = false)
{
    var (w, h, m) = FirstField.Create((uint)seed, packs: false, heroTuning: tuning, kind: kind); w.Context.Actors.Remove(m); h.Companion = null; var e = w.AddEnemy("enemy.snapper", 9, w.OnGround(0, -3), 1); e.Kind = e.Kind with { Attacks = [e.Kind.Attacks[0] with { Power = 0.001f }] };
    var bot = new FieldBot(w, h, 0.5f, (uint)seed + 1) { OnFootOnly = true, AimError = skills ? 0.3f : 0.7f }; int swings = 0, hits = 0, i = 0;
    for (; i < 60 * 60 && e.Alive; i++) { h.Input = bot.Next(); if (!skills) h.Input = h.Input with { Held = h.Input.Held & (Buttons.Attack | Buttons.Dodge) }; w.Step(); foreach (var x in w.Events) { if (x is ActionStarted a && a.Actor == h.Id) swings++; if (x is DamageDealt d && d.Hit.Target == e.Id) hits++; } }
    return (swings, hits, i / 60f);
}
static (bool Won, float Time, double Lost, int Size) Fight(int pack, float skill, bool foot, int seed, HeroClass kind)
{
    var (w, h, m) = FirstField.Create(kind: kind); if (foot) { w.Context.Actors.Remove(m); h.Companion = null; }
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
