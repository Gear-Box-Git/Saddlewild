using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.Models;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.After;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>Draws what there is to do for its own sake: races with their gates and rival riders, the bells that wake a dungeon again, and the bells, hoards and answers of the Far Reach.
/// It knows only what events have told it and what the land itself says, so it is the same for a host and a guest.</summary>
public sealed partial class AfterShow : Node3D
{
    const float Seen = 150;
    public static readonly Color[] Metal = [new("d3cee6"), new("d98a4e"), new("d6e2ee"), new("ffce4a")];
    static readonly Color[] Gold = [new("ffce4a"), new("fff1b8"), new("ffffff")], Teal = [new("80e5da"), new("d8fff6"), new("ffffff")], Copper = [new("e79a58"), new("c8743c"), new("ffce4a")];
    public required SimWorld World; public required Hero Hero; public required SoundBank Sound; public required CubeEffects Cubes; public required ChaseCamera Camera; public required Hud Hud; public required AfterCard Card; public required Func<Vector3, Node3D> Fire; public required Action<Vector3, Node3D> Douse;
    public AfterView View { get; } = new();
    public bool Racing => _racing is not null;
    IContentDb Db => World.Context.Content;
    string Said(string key) => Words.Of(Db, key);
    float _look, _time;

    public override void _Ready() => _beam = Beam(new("ffce4a"), 1.1f, 46);

    public void Refresh(float delta)
    {
        _time += delta; bool look = (_look -= delta) <= 0; if (look) _look = .25f; var me = Conv.View(Hero.Feet); float Away(System.Numerics.Vector2 p) => new Vector2(p.X - me.X, p.Y - me.Z).Length();
        Starts(look, Away); Tolls(look, Away, delta); Race(delta); Far(look, me); Tell(); Card.Refresh(delta);
    }

    // ---- where races begin ----

    sealed class Start { public required RaceDef Def; public Label3D? Name, Under; public int Had = -1; }
    List<Start>? _starts;
    void Starts(bool look, Func<System.Numerics.Vector2, float> away)
    {
        if (!look) return; _starts ??= [.. Db.All<RaceDef>().Select(r => new Start { Def = r })];
        foreach (var s in _starts)
        {
            float far = away(Db.Get<LocationDef>(s.Def.Start).Centre);
            if (far > Seen) { if (far > Seen + 30 && s.Name is not null) { s.Name!.QueueFree(); s.Under!.QueueFree(); (s.Name, s.Under, s.Had) = (null, null, -1); } continue; }
            var laid = RaceCourse.Prepare(World.Terrain, Db, s.Def); if (!laid.IsCompletedSuccessfully) continue; var c = laid.Result;
            if (s.Name is null) { AddChild(s.Name = Tag(Said(s.Def.NameKey), 88, new("ffffff"))); AddChild(s.Under = Tag("", 56, Gold[0])); s.Name.Position = Conv.View(c.Gates[0]) + Vector3.Up * 5.4f; s.Under.Position = Conv.View(c.Gates[0]) + Vector3.Up * 4.8f; }
            bool idle = View.Race is null; s.Name!.Visible = s.Under!.Visible = idle && far < 45; int had = Hero.Facts.Get(s.Def.MedalFact) * 1000000 + Hero.Facts.Get(s.Def.BestFact); if (had == s.Had) continue; s.Had = had;
            var medal = (Medal)Hero.Facts.Get(s.Def.MedalFact); s.Under.Text = AfterStory.BestOf(Hero.Facts, s.Def.BestFact) is { } best ? $"{(medal == Medal.None ? "Your best" : medal)}  {AfterCard.Clock(best / 100f)}" : $"Gold in {AfterCard.Clock(c.SecondsFor(Medal.Gold))}"; s.Under.Modulate = Metal[(int)medal];
        }
    }
    static Label3D Tag(string text, int px, Color c) => new() { Text = text, Font = Ui.Hud.Weight(650), FontSize = px, PixelSize = .0065f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = c, OutlineModulate = new("2a2350"), OutlineSize = 20 };

    // ---- a race under way ----

    sealed class Gate { public required int N; public required Node3D Root; public readonly List<BoxModel> Flags = []; public MultiMeshInstance3D? Hoop; public bool Next; }
    sealed class Rival { public required BoxModel Mount, Rider; public required Label3D Tag; public required Medal Medal; public required float Lane; public Vector3 Last; public float Speed, Yaw, Fade = -1; public bool Ahead, Set; }
    readonly List<Gate> _gates = []; readonly List<Rival> _rivals = []; MeshInstance3D _beam = null!; ContentId? _racing; RaceCourse? _course; int _passed = -1, _count = -1;

    float Clock => (World.Context.Tick - (float)View.Go) * SimConst.Dt;
    void Race(float delta)
    {
        if (View.Race != _racing) { Clear(); _racing = View.Race; if (_racing is { } id) _course = null; _count = 4; }
        if (_racing is not { } on) return; var def = Db.Get<RaceDef>(on);
        if (_course is null) { var laid = RaceCourse.Prepare(World.Terrain, Db, def); if (!laid.IsCompletedSuccessfully) return; _course = laid.Result; Line(def); }
        float t = Clock; int left = (int)MathF.Ceiling(-t); if (left != _count) { if (left is > 0 and <= 3 && left < _count) Sound.Play("race.count", .9f); if (left <= 0 && _count > 0) { Sound.Play("race.go"); Camera.Jolt(.15f); } _count = left; }
        if (_passed != View.Gate) { _passed = View.Gate; Gates(def); }
        foreach (var g in _gates) Fly(g, delta);
        foreach (var r in _rivals) Ride(r, def, t, delta);
    }
    void Clear()
    {
        foreach (var g in _gates) g.Root.QueueFree(); foreach (var r in _rivals) { r.Mount.QueueFree(); r.Tag.QueueFree(); } _gates.Clear(); _rivals.Clear(); _beam.Visible = false; _passed = -1; _course = null;
    }

    static float Turned(RaceCourse c, int gate)
    {
        float at = c.GateAlong[gate]; int i = 0; while (i < c.Along.Count - 1 && c.Along[i] < at) i++;
        return Angles.Of(c.Line[Math.Min(c.Line.Count - 1, i + 1)] - c.Line[Math.Max(0, i - 1)]);
    }
    /// <summary>The next gate stands out in gold with a light over it; the two behind it are there to be seen coming.</summary>
    void Gates(RaceDef def)
    {
        var c = _course!; foreach (var g in _gates.Where(g => g.N <= _passed || g.N > _passed + 3).ToList()) { g.Root.QueueFree(); _gates.Remove(g); }
        int last = c.Gates.Count - 1;
        for (int n = _passed + 1; n <= Math.Min(last, _passed + 3); n++) if (_gates.Find(g => g.N == n) is null) _gates.Add(Raise(def, c, n));
        foreach (var g in _gates) { bool next = g.N == _passed + 1; if (next == g.Next) continue; g.Next = next; foreach (var f in g.Flags) f.Redress(null); if (g.Hoop is { } h) Paint(h, next); }
        bool any = _passed < last; _beam.Visible = any; if (any) _beam.Position = Conv.View(c.Gates[_passed + 1]) + Vector3.Up * (def.UpAt(_passed, last) > 0 ? def.Wide + 24 : 23);
    }
    static readonly Dictionary<string, Color> Calm = new() { ["cloth"] = new("80e5da"), ["cloth_dark"] = new("4fc0b0") };
    const int HoopCubes = 28;
    Gate Raise(RaceDef def, RaceCourse c, int n)
    {
        var at = Conv.View(c.Gates[n]); float yaw = Turned(c, n); var root = new Node3D { Position = at, Rotation = new(0, yaw, 0) }; AddChild(root); var g = new Gate { N = n, Root = root };
        if (def.UpAt(n - 1, c.Gates.Count - 1) > 0)
        {
            var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = Vector3.One, Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } }, InstanceCount = HoopCubes };
            root.AddChild(g.Hoop = new() { Multimesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-10, -10, -10), new(20, 20, 20)) }); g.Hoop.Position = Vector3.Up; Paint(g.Hoop, false); return g;
        }
        foreach (int side in new[] { -1, 1 })
        {
            var off = new Vector3(side * def.Wide * .86f, 0, 0); var where = at + off.Rotated(Vector3.Up, yaw); float ground = World.Terrain.GroundAt(where.X, where.Z), sea = World.Terrain.WaterLevel; bool wet = ground < sea - .5f;
            var f = BoxModel.Create(wet ? "prop.race_buoy" : "prop.race_flag", Calm); root.AddChild(f); f.Position = off with { Y = (wet ? sea : ground) - at.Y }; g.Flags.Add(f);
        }
        return g;
    }
    static void Paint(MultiMeshInstance3D h, bool next) { for (int i = 0; i < HoopCubes; i++) h.Multimesh.SetInstanceColor(i, next ? Gold[i % 2] : new Color(Teal[0].Darkened(i % 2 * .12f))); }
    void Fly(Gate g, float delta)
    {
        for (int i = 0; i < g.Flags.Count; i++)
        {   // the cloth is two boards on hinges, which is as much as a flag made of boxes needs
            var f = g.Flags[i]; float t = _time * 3.4f + i * 1.3f + g.N; f.Skeleton!.SetBonePoseRotation(f.Skeleton.FindBone("flag"), new(Vector3.Up, .22f * MathF.Sin(t))); f.Skeleton.SetBonePoseRotation(f.Skeleton.FindBone("flag2"), new(Vector3.Up, .42f * MathF.Sin(t - 1.1f)));
            if (f.Position.Y + g.Root.Position.Y <= World.Terrain.WaterLevel + .01f && World.Terrain.GroundAt(f.GlobalPosition.X, f.GlobalPosition.Z) < World.Terrain.WaterLevel) f.Rotation = new(.07f * MathF.Sin(t * .5f), 0, .09f * MathF.Sin(t * .4f + 1));
        }
        if (g.Hoop is not { } h) return; float wide = 5.6f, beat = g.Next ? 1 + .05f * MathF.Sin(_time * 6) : .92f;
        for (int i = 0; i < HoopCubes; i++) { float a = Mathf.Tau * i / HoopCubes + _time * (g.Next ? .5f : .15f), s = i % 2 == 0 ? .62f : .44f; h.Multimesh.SetInstanceTransform(i, new(new Basis(Vector3.Back, a) * Basis.FromScale(Vector3.One * s), new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * wide * beat)); }
    }

    /// <summary>The three riders to beat, each on the kind of mount the race was made for. You can see through them, so that nobody swerves.</summary>
    void Line(RaceDef def)
    {
        string mount = "mount." + def.Mount.ToString().ToLowerInvariant(); var kinds = new[] { "hero.warden", "hero.fletcher", "hero.slipknife" };
        for (int i = 0; i < 3; i++)
        {
            var medal = (Medal)(i + 1); var m = BoxModel.Create(mount); var r = BoxModel.Create(kinds[i]); AddChild(m); m.AutoAdvance = r.AutoAdvance = false; m.Socket("saddle").AddChild(r); r.Animator!.Mounted = true; r.Animator.SetLocomotion("ride_idle");
            var tag = Tag(medal.ToString(), 60, Metal[i + 1]); AddChild(tag); _rivals.Add(new() { Mount = m, Rider = r, Tag = tag, Medal = medal, Lane = i switch { 0 => 3.4f, 1 => -3.4f, _ => 2 } });
        }
    }
    void Ride(Rival r, RaceDef def, float t, float delta)
    {
        var c = _course!; var (at, yaw) = c.Rival(r.Medal, t); var side = new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw)) * r.Lane * (r.Medal == Medal.Gold && t > 1 ? .4f : 1); var p = Conv.View(at) + side; float sea = World.Terrain.WaterLevel, ground = World.Terrain.GroundAt(p.X, p.Z); bool wet = ground < sea - .7f;
        bool aloft = def.Flown && t > 1.5f && t < c.SecondsFor(r.Medal) - 1 && at.Y > ground + 1.2f; p.Y = aloft ? at.Y : wet ? sea - (def.Mount == MountKind.Pondback ? .75f : 1.1f) : ground;
        if (!r.Set) (r.Last, r.Yaw, r.Set) = (p, yaw, true); float ease = 1 - MathF.Exp(-12 * delta); p.Y = Mathf.Lerp(r.Last.Y, p.Y, ease); float speed = delta > 0 ? new Vector2(p.X - r.Last.X, p.Z - r.Last.Z).Length() / delta : 0; r.Speed += (Math.Min(speed, 20) - r.Speed) * (1 - MathF.Exp(-6 * delta)); r.Last = p;
        r.Yaw = Mathf.LerpAngle(r.Yaw, yaw, 1 - MathF.Exp(-7 * delta)); r.Mount.Position = p; r.Mount.Rotation = new(0, r.Yaw, 0); var a = r.Mount.Animator!; string move = aloft ? "glide" : wet && a.Has("swim_fast") ? r.Speed > 1 ? "swim_fast" : "tread" : wet && a.Has("swim") ? "swim" : r.Speed > 7 ? "run" : r.Speed > 3.4f ? "trot" : r.Speed > .4f ? "walk" : "idle";
        a.SetLocomotion(move, aloft || wet ? 0 : r.Speed, .15f); r.Rider.Animator!.SetLocomotion(aloft ? "ride_air" : r.Speed > 6 ? "ride_run" : r.Speed > .7f ? "ride_walk" : "ride_idle"); a.Advance(delta); r.Rider.Animator.Advance(delta);
        var me = Conv.View(Hero.Feet); float near = p.DistanceTo(me), fade = near < 3.5f ? .8f : .45f; if (t > c.SecondsFor(r.Medal) + 1.5f) fade = 1; fade = MathF.Round(fade * 16) / 16; if (fade != r.Fade) { r.Fade = fade; r.Mount.Visible = r.Tag.Visible = fade < 1; r.Mount.SetFade(fade); r.Rider.SetFade(fade); }
        r.Tag.Position = p + Vector3.Up * 3.5f; r.Tag.Modulate = new(Metal[(int)r.Medal], Mathf.Clamp(near / 4 - .5f, 0, 1) * Mathf.Clamp(t * 1.5f, 0, 1)); r.Tag.OutlineModulate = new(r.Tag.OutlineModulate, r.Tag.Modulate.A);          // three side by side at the start would only cover each other
        bool ahead = c.GateAlong[Math.Min(_passed < 0 ? 0 : _passed, c.GateAlong.Count - 1)] < c.Length * Math.Clamp(t / c.SecondsFor(r.Medal), 0, 1); if (ahead != r.Ahead) { r.Ahead = ahead; if (near < 14 && t > 3) Sound.PlayAt("race.rival", p); }
    }

    // ---- bells that wake a dungeon again ----

    sealed class Toll { public required ReplayDef Def; public BoxModel? Model; public Label3D? Name; public float Swing, Speed; }
    List<Toll>? _tolls;
    void Tolls(bool look, Func<System.Numerics.Vector2, float> away, float delta)
    {
        _tolls ??= [.. Db.All<ReplayDef>().Select(r => new Toll { Def = r })];
        foreach (var b in _tolls)
        {
            if (look)
            {
                float far = away(b.Def.Bell); if (far < Seen && b.Model is null)
                {
                    var at = Conv.View(World.OnGround(b.Def.Bell.X, b.Def.Bell.Y)); AddChild(b.Model = BoxModel.Create("prop.toll_bell")); b.Model.Position = at; var to = Db.Get<LocationDef>(b.Def.Location).Centre - b.Def.Bell; b.Model.Rotation = new(0, Mathf.Atan2(-to.X, -to.Y), 0);
                    AddChild(b.Name = Tag("", 52, Metal[0])); b.Name.Position = at + Vector3.Up * 3.5f;
                }
                else if (far > Seen + 30 && b.Model is not null) { b.Model.QueueFree(); b.Name!.QueueFree(); (b.Model, b.Name) = (null, null); }
                if (b.Name is { } n) { n.Visible = far < 12 && !Ringing(b.Def.Id); int deep = Hero.Facts.Get(b.Def.TollFact); n.Text = !Hero.Facts.Has(b.Def.NeedsFact) ? "It keeps quiet, for now" : deep > 0 ? $"Rung {deep} deep" : "It remembers"; }
            }
            if (b.Model is not { } m) continue; if (MathF.Abs(b.Swing) + MathF.Abs(b.Speed) > .004f) { b.Speed += (-b.Swing * 22 - b.Speed * .9f) * delta; b.Swing += b.Speed * delta; m.Skeleton!.SetBonePoseRotation(m.Skeleton.FindBone("bell"), new(Vector3.Right, b.Swing)); }
        }
    }
    void Swing(ContentId replay) { if (_tolls?.Find(t => t.Def.Id == replay) is { Model: { } m } b) { b.Speed = 3.4f; Sound.PlayAt("far.bell", m.Position, .8f); Cubes.Ring(m.Position + Vector3.Up * 1.4f, 3, 26, Copper, .4f, .16f); } }

    // ---- the Far Reach ----

    sealed class Spot { public required FarSite Site; public Vector3 At; public BoxModel? Chest; public int Lid; public float Open, Speed; public Node3D? Fire; public float Pulse; }
    readonly Dictionary<(int, int), Spot> _spots = []; readonly List<(int, int)> _gone = []; MeshInstance3D? _call; FarSite? _seek; Vector3 _seekAt; int _deepest;
    void Far(bool look, Vector3 me)
    {
        if (!FarLand.Holds(me.X)) { if (_spots.Count > 0) { foreach (var s in _spots.Values) Drop(s); _spots.Clear(); } if (_call is not null) _call.Visible = false; _seek = null; return; }
        if ((World.Terrain.Generator as ReachGenerator)?.Layout(World.Terrain.Seed).Far is not { } land) return;
        if (look)
        {
            var (x, z) = FarLand.CellAt(me.X, me.Z);
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) if (x + i >= 0 && !_spots.ContainsKey((x + i, z + j)) && land.SiteOf(x + i, z + j) is var s && new Vector2(s.Centre.X - me.X, s.Centre.Y - me.Z).Length() < Seen) _spots[(x + i, z + j)] = Put(s);
            _gone.Clear(); foreach (var (k, s) in _spots) if (new Vector2(s.At.X - me.X, s.At.Z - me.Z).Length() > Seen + 30) _gone.Add(k); foreach (var k in _gone) { Drop(_spots[k]); _spots.Remove(k); }
            foreach (var (k, s) in _spots) if (s.Fire is null && s.Site.Kind == FarSiteKind.Bell && View.At(k.Item1, k.Item2) is { Phase: FarPhase.Done }) s.Fire = Fire(new(s.Site.Centre.X + FarReach.Fire.X, 0, s.Site.Centre.Y + FarReach.Fire.Y));
            var to = View.Seek(World.Terrain, Hero); if (to != _seek) { _seek = to; if (to is { } t) _seekAt = Conv.View(World.OnGround(t.Centre.X, t.Centre.Y)); }
            int league = land.League(me.X, me.Z); if (league > _deepest) { if (_deepest > 0) Hud.Banner($"League {league}", league == Hero.Facts.Get("far.league") + 1 && league > 1 ? "Further than you have ever been" : "The Far Reach"); _deepest = league; } _league = league;
        }
        _call ??= Beam(new("ffa81f"), 1.6f, 150, 1.9f); bool calls = _seek is not null && new Vector2(_seekAt.X - me.X, _seekAt.Z - me.Z).Length() > 45; _call.Visible = calls;
        // It grows with the distance, or half a mile away it would be thinner than a pixel.
        if (calls) { float off = new Vector2(_seekAt.X - me.X, _seekAt.Z - me.Z).Length(), wide = MathF.Max(1, off / 80), tall = MathF.Max(1, off / 400); _call.Scale = new(wide, tall, wide); _call.Position = _seekAt + Vector3.Up * 75 * tall; }
        foreach (var (k, s) in _spots)
        {
            float delta = (float)GetProcessDeltaTime(); if (View.At(k.Item1, k.Item2) is { Phase: FarPhase.Busy } && s.Site.Kind == FarSiteKind.Bell && (s.Pulse -= delta) < 0) { s.Pulse = 2.2f; Cubes.Ring(s.At + Vector3.Up * .3f, 9, 46, Copper, .3f, .2f); }
            if (s.Chest is null || s.Speed == 0) continue; s.Speed += 26 * delta; s.Open += s.Speed * delta; if (s.Open >= 1.95f) { s.Open = 1.95f; s.Speed *= -.3f; if (s.Speed > -.6f) s.Speed = 0; } s.Chest.Skeleton!.SetBonePoseRotation(s.Lid, new(Vector3.Right, s.Open));
        }
    }
    int _league;
    Spot Put(FarSite site)
    {
        var s = new Spot { Site = site, At = Conv.View(World.OnGround(site.Centre.X, site.Centre.Y)) }; if (site.Kind != FarSiteKind.Hoard) return s;
        bool had = View.At(site.CellX, site.CellZ) is { Taken: true }; AddChild(s.Chest = BoxModel.Create("prop.chest", null, had ? ["glow"] : [])); s.Chest.Position = s.At; s.Chest.Scale = Vector3.One * 1.25f; s.Chest.Rotation = new(0, Mathf.Pi, 0); s.Lid = s.Chest.Skeleton!.FindBone("lid"); if (had) s.Chest.Skeleton.SetBonePoseRotation(s.Lid, new(Vector3.Right, 1.95f)); return s;
    }
    void Drop(Spot s) { s.Chest?.QueueFree(); if (s.Fire is { } f) Douse(f.Position, f); }

    /// <summary>A soft pillar of light that thins out towards the sky.</summary>
    MeshInstance3D Beam(Color c, float wide, float tall, float strong = 1)
    {
        var fade = new GradientTexture2D { Width = 4, Height = 64, FillFrom = new(0, 0), FillTo = new(0, 1), Gradient = new() { Colors = [new(c, 0), new(c, .34f * strong), new(c, .5f * strong)], Offsets = [0, strong > 1 ? .5f : .75f, 1] } };
        var m = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = wide * .6f, BottomRadius = wide, Height = tall, RadialSegments = 8, Rings = 1, CapTop = false, CapBottom = false }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = fade, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true, DisableReceiveShadows = true, TextureRepeat = false } };
        AddChild(m); return m;
    }

    // ---- what the player is told ----

    /// <summary>What the Interact button would do here, if any of this is near enough.</summary>
    public string? Prompt()
    {
        if (View.Race is null && RaceSystem.Near(Db, Hero) is { } race) return $"Race the {Said(race.NameKey).Replace("The ", "", StringComparison.Ordinal)}";
        if (ReplaySystem.Near(Db, Hero) is { } r && !Ringing(r.Id)) return "Ring the bell";
        if (FarReach.Near(World.Terrain, Hero, FarReach.BellReach) is not { } s) return null; var known = View.At(s.CellX, s.CellZ);
        if (s.Kind == FarSiteKind.Bell) return known is null or { Phase: FarPhase.Quiet } ? "Ring the old bell" : null;
        return s.Kind == FarSiteKind.Hoard && known is { Phase: FarPhase.Done, Taken: false } && FarReach.Near(World.Terrain, Hero, FarReach.ChestReach) is not null ? "Open the hoard" : null;
    }
    bool Ringing(ContentId? replay = null) => View.Replay is { } r && (replay is null || r.Replay == replay) && World.Context.Tick - View.ReplayHeard < 600;

    void Tell()
    {
        var here = new System.Numerics.Vector2(Hero.Feet.X, Hero.Feet.Z);
        if (_racing is { } id && _course is { } c)
        {
            var def = Db.Get<RaceDef>(id); int last = c.Gates.Count - 1; Card.Race = new(Said(def.NameKey), Clock, View.Gate, last, c.SecondsFor(Medal.Gold), c.SecondsFor(Medal.Silver), c.SecondsFor(Medal.Bronze), Conv.View(c.Gates[Math.Min(last, View.Gate + 1)])); (Card.Run, Card.Far) = (null, null); return;
        }
        Card.Race = null;
        if (Ringing() && View.Replay is { } r && Db.Get<ReplayDef>(r.Replay) is { } d && System.Numerics.Vector2.Distance(d.Bell, here) < 280) { Card.Run = new(Said(Db.Get<LocationDef>(d.Location).NameKey), r.Toll, r.Level, r.Cleared, d.Packs.Count, r.Seconds + (World.Context.Tick - (float)View.ReplayHeard) * SimConst.Dt, d.Par * 60); Card.Far = null; return; }
        Card.Run = null; if (!FarLand.Holds(here.X)) { Card.Far = null; return; }
        var (x, z) = FarLand.CellAt(here.X, here.Y); var now = View.At(x, z); bool close = _spots.TryGetValue((x, z), out var spot) && spot.At.DistanceTo(Conv.View(Hero.Feet)) < 75;
        Card.Far = new(_league, close && spot!.Site.Kind == FarSiteKind.Bell && now is { Phase: FarPhase.Busy } ? (now.Wave, now.Waves) : null, _seek is null ? null : _seekAt, View.Answer is not null);
    }

    public void See(ISimEvent e)
    {
        View.Hear(e, Hero.Id);
        switch (e)
        {
            case RaceCalled c when c.Hero == Hero.Id: Hud.Banner(Said(Db.Get<RaceDef>(c.Race).NameKey), ""); break;
            case RaceGate g when g.Hero == Hero.Id && _course is { } way && g.Passed < way.Gates.Count:
                { Sound.Play("race.gate"); var at = Conv.View(way.Gates[g.Passed]); Cubes.Burst(at + Vector3.Up * 1.6f, Conv.View(Hero.Velocity) * .5f + Vector3.Up * 2, 22, 6, .16f, Gold, .4f); Camera.Kick(2.5f); break; }
            case RaceFinished f:
                string time = AfterCard.Clock(f.Hundredths / 100f); if (f.Hero != Hero.Id) { if (f.Place > 0) Hud.Caption($"{f.Name}: {time}", null); break; }
                Hud.Banner(f.Medal == Medal.None ? time : $"{f.Medal}!  {time}", f.Best ? "Your best yet" : f.Medal == Medal.None ? "Bronze was close. Ride again?" : ""); Sound.Play(f.Medal == Medal.None ? "race.home" : "race.medal"); var me = Conv.View(Hero.Feet) + Vector3.Up; Cubes.Burst(me, Vector3.Up * 5, f.Medal == Medal.None ? 16 : 60, 8, .18f, f.Medal == Medal.None ? Teal : [Metal[(int)f.Medal], Gold[1], Gold[2]], .4f, 1.4f); break;
            case RaceLeft l when l.Hero == Hero.Id: if (l.Why != "") { Hud.Banner("Race over", l.Why); Sound.Play("ui.back"); } break;
            case ReplayTold t when t.Cleared == 0 && t.Seconds == 0: Swing(t.Replay); Hud.Banner($"Toll {t.Toll}", $"{Said(Db.Get<LocationDef>(Db.Get<ReplayDef>(t.Replay).Location).NameKey)} remembers. Level {t.Level}"); break;
            case ReplayWon w when w.Hero == Hero.Id: Hud.Banner($"Toll {w.Toll} rung out", $"{AfterCard.Clock(w.Seconds, false)}{(w.Best ? ", your best yet" : "")}"); Sound.Play("race.medal"); break;
            case ReplayEnded { Won: false }: Hud.Banner("The bell falls quiet", "Everyone had gone"); break;
            case FarSiteTold s: Told(s); break;
            case FarPrize p when p.Hero == Hero.Id: Won(p); break;
            case FarRested r when r.Hero == Hero.Id: Hud.Banner("The old bell", "You will wake at this fire"); Cubes.Sparkle(Conv.View(Hero.Feet), 26, Gold); Sound.Play("ui.accept"); break;
        }
    }
    readonly Dictionary<(int, int), (FarPhase, int)> _heard = [];
    void Told(FarSiteTold s)
    {
        var was = _heard.GetValueOrDefault((s.X, s.Z)); _heard[(s.X, s.Z)] = (s.Phase, s.Wave); if (was == (s.Phase, s.Wave) || !_spots.TryGetValue((s.X, s.Z), out var spot)) return; float near = spot.At.DistanceTo(Conv.View(Hero.Feet)); if (near > 90) return;
        if (spot.Site.Kind == FarSiteKind.Bell && s.Phase == FarPhase.Busy)
        {
            if (s.Wave == 1) { Sound.PlayAt("far.bell", spot.At + Vector3.Up * 10); Camera.Jolt(.4f); Hud.Banner("The old bell wakes", "Stay by it until it is answered"); for (int k = 1; k <= 3; k++) Cubes.Ring(spot.At + Vector3.Up * .4f, 5 * k, 40, Copper, .4f, .26f); }
            Sound.PlayAt("far.wave", spot.At, .8f);
        }
        if (s.Phase == FarPhase.Quiet && was.Item1 == FarPhase.Busy && spot.Site.Kind == FarSiteKind.Bell) Hud.Banner("The bell falls quiet", "Ring it again when you are ready");
        if (s.Phase == FarPhase.Done && spot.Site.Kind == FarSiteKind.Hoard) { Hud.Banner("The hoard is free", ""); Sound.PlayAt("far.hoard", spot.At); Cubes.Burst(spot.At + Vector3.Up * .6f, Vector3.Up * 3, 20, 4, .14f, Gold, .4f); }
    }
    void Won(FarPrize p)
    {
        _look = 0;
        if (p.Kind == FarSiteKind.Bell) { Sound.Hush(9); Sound.Play("far.answer"); GetTree().CreateTimer(2.4).Timeout += () => { if (IsInstanceValid(this) && IsInsideTree()) Hud.Banner("Something answers", "Follow the light"); }; Cubes.Sparkle(Conv.View(Hero.Feet), 40, Teal); }
        else if (p.Kind == FarSiteKind.Echo) { Hud.Banner("The echo fades", $"League {p.League}"); Sound.Play("race.medal", .8f); }
        else if (_spots.TryGetValue((p.X, p.Z), out var s) && s.Chest is { } c) { s.Speed = 2; Sound.PlayAt("hit.block", c.Position, .5f); Sound.Play("ui.quest", .8f); Cubes.Burst(c.Position + Vector3.Up * .8f, Vector3.Up * 4, 44, 5, .15f, Gold, .4f, 1.1f); }
    }
}
