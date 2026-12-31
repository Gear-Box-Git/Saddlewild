using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.Ui;
using Saddlewild.Game.World;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Net;

namespace Saddlewild.Game.Play;

/// <summary>Runs the first field: steps the rules, draws the result, and turns events into sound, cubes and numbers.
/// Recording: "-- --record folder first last every" lets the scripted player play one tick a frame and saves pictures.</summary>
public sealed partial class FieldGame : Node3D
{
    Friends _friends = null!; ISession _session = null!; Label? _waiting; bool _begun; SimWorld _world = null!; Hero _hero = null!; TerrainView _terrain = null!; SkyView _sky = null!; ChaseCamera _camera = null!; CubeEffects _cubes = null!; LootFlight _loot = null!; Hud _hud = null!; PlayerInput _input = null!; ScreenHost _menu = null!; SoundBank _sound = null!;
    public Options Options { get; init; } = new();
    readonly Dictionary<EntityId, ActorView> _views = []; readonly List<EntityId> _gone = []; ClassEffects _classes = null!; SeaView _sea = null!; readonly Dictionary<EntityId, Decal> _warnings = [];
    float _left, _time, _idleCall = 8, _fight; bool _paused, _wasLow; readonly float[] _wasCooling = new float[4];
    SoundBank.LoopHandle? _wind, _meadow, _river, _fire, _scrape; MeterCard _meter = null!; PlaceSignView _signs = null!; int _climbs;
    int _charges, _leaps, _calls, _swings; ImageTexture _ringArt = null!;
    FieldBot? _bot; string _folder = ""; int _first, _last, _every = 1, _frame, _settle; string _tour = "";
    RescueBot? _rescuer; ShoreBot? _swimmer; FlightBot? _flier; FlightView _flight = null!; TamingView _taming = null!; TreasureView _treasure = null!; AfterShow _after = null!;
    bool _trial; float _trail = 2.4f, _turned, _lastYaw; int _seen, _fights;
    readonly List<double> _frameTimes = []; bool _bench;

    static readonly Color[] Leafy = [new("b9cf4e"), new("a0c148"), new("9c6f3f"), new("7f5630")], Golden = [new("ffce4a"), new("fff0a0"), new("ffffff")], Sparks = [new("ffffff"), new("fff0a0"), new("ffce4a")], Blue = [new("8f9be8"), new("ffffff"), new("5b7be6")], Mending = [new("8fe39a"), new("d8ffd0"), new("ffffff")], Goo = [new("9ad13c"), new("c8ea6a"), new("6fa52a")];

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ReadArguments(); Online.ReadArguments(); PackForJourney(); _session = Online.Start(_story ? BeginStory : null); if (_session is NetClient guest && _store is { } store) guest.Kept += store.Put;
        if (_session.World is not null) { Begin(); return; }
        _waiting = new Label { Text = "Joining…", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; _waiting.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _waiting.AddThemeFontOverride("font", Hud.Weight(650)); _waiting.AddThemeFontSizeOverride("font_size", 46); AddChild(_waiting);
    }
    public override void _ExitTree() { LeaveStory(); UiKit.Sound = null; Options.Changed -= Option; GetViewport().Disable3D = false; Online.Finish(_session); KeepGuest(); _store?.Dispose(); }

    /// <summary>Another world: a friend's, or your own again. The scene starts afresh.</summary>
    void Leave(string? notice) { Online.Notice = notice; _begun = false; SetProcess(false); GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene); }

    void Begin()
    {
        _begun = true; _waiting?.QueueFree(); (_world, _hero) = (_session.World!, _session.Me!);
        if (_story && (_folder != "" || Online.Bot)) _reader = Reader(); else if (_folder != "" || _bench || _trial || Online.Bot) _bot = new(_world, _hero); if (_bot is not null && Online.Rescue) _rescuer = new(_world, _hero); if (_bot is not null && Online.Fly) _flier = new(_world, _hero); if (_bot is not null && Online.Shore) _swimmer = new(_world, _hero);
        AddChild(_sky = new()); _sky.Start(_world.Terrain.Seed, _world.Terrain.WaterLevel);
        AddChild(_terrain = new()); _terrain.Start(_world.Terrain.Generator, _world.Terrain.Seed);
        AddChild(_cubes = new()); _cubes.Start(_world.Terrain); AddChild(_loot = new());
        AddChild(_input = new()); AddChild(_camera = new() { Terrain = _world.Terrain, Near = .1f, Far = 2600, Fov = 62 }); _camera.MakeCurrent();
        AddChild(_sound = new SoundBank()); _sound.PlayTheme("marrow_ford"); _wind = _sound.StartLoop("wind.ride"); _meadow = _sound.StartLoop("amb.meadow"); _river = _sound.StartLoop("amb.river"); _fire = _sound.StartLoop("fire.trail"); _scrape = _sound.StartLoop("cragram.slide"); StartSky();
        var layer = new CanvasLayer(); AddChild(layer);
        var signs = _signs = new() { Hero = _hero, Camera = _camera, World = _world }; layer.AddChild(signs);
        layer.AddChild(_hud = new() { Hero = _hero, Input = _input, Camera = _camera, World = _world, Skills = _world.SkillsOf(_hero.Class) }); signs.Hud = _hud;
        var card = new TrustCard { Hero = _hero, Hud = _hud, World = _world.Context }; layer.AddChild(card); layer.AddChild(_meter = new() { Hero = _hero }); AddChild(_taming = new() { World = _world.Context, Hero = _hero, Hud = _hud, Card = card, Sound = _sound, Cubes = _cubes, Views = _views }); var wings = new WingCard { Hero = _hero, Hud = _hud }; layer.AddChild(wings); AddChild(_flight = new() { World = _world.Context, Hero = _hero, Card = wings, Sound = _sound, Cubes = _cubes, Camera = _camera, Views = _views }); AddChild(_treasure = new() { World = _world, Hero = _hero, Sound = _sound, Cubes = _cubes });
        var beyond = new AfterCard { Hero = _hero, Camera = _camera }; layer.AddChild(beyond); AddChild(_after = new() { World = _world, Hero = _hero, Sound = _sound, Cubes = _cubes, Camera = _camera, Hud = _hud, Card = beyond, Fire = Campfire, Douse = (at, n) => { _campfires.Remove(at + Vector3.Up * .25f); n.QueueFree(); } });
        UiKit.Sound = id => _sound.Play(id); _friends = MeetFriends(); layer.AddChild(_menu = new() { Input = _input, Options = Options, Friends = _friends, Book = new GameBook(_session) });
        MiniatureView.Prepare(_world.Terrain.Generator as Saddlewild.Sim.World.ReachGenerator ?? new(), _world.Terrain.Seed);
        _menu.Shown += Pause; _menu.Quit += () => GetTree().Quit(); _menu.Unstick += () => _session.Do(new Unstick()); Options.Changed += Option; Options.Announce();
        _sound.Caption += _hud.Caption;
        if (_story) OpenStory(layer);
        AddChild(_sea = new() { World = _world.Context, Sky = _sky, Land = _terrain, Cubes = _cubes, Sound = _sound, Views = _views });
        AddChild(_classes = new() { World = _world, Cubes = _cubes, Sound = _sound, Camera = _camera, View = id => _views.GetValueOrDefault(id) });
        layer.AddChild(_bossBar = new() { TextScale = () => _hud.TextScale }); _ringArt = RingArt(); Campfires();
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--second") >= 0) { _hero.Level = 10; Sim.Balance.Lab.SpendPoints(_hero); Sim.Balance.Lab.Equip(_hero, new(_hero.Class, null, 10, Sim.Balance.Kitted.Plain, Path: _hero.Class is Sim.Combat.HeroClass.Warden or Sim.Combat.HeroClass.Slipknife ? 0 : 1)); }        // to look at the other weapon of a class
        Sync(); _camera.Yaw = 0; _camera.Trail = _trail; Tour(); if (_bot is null) Input.MouseMode = Input.MouseModeEnum.Captured;
        if (Online.Notice is { } n) { _hud.Banner(n, ""); Online.Notice = null; }
    }

    void ReadArguments()
    {
        var a = OS.GetCmdlineUserArgs(); int i = Array.IndexOf(a, "--record");
        if (i >= 0 && a.Length > i + 4) { _folder = a[i + 1]; _first = int.Parse(a[i + 2], CultureInfo.InvariantCulture); _last = int.Parse(a[i + 3], CultureInfo.InvariantCulture); _every = int.Parse(a[i + 4], CultureInfo.InvariantCulture); if (a.Length > i + 5) _tour = a[i + 5]; }
        i = Array.IndexOf(a, "--camera-trial"); if (i >= 0) { _trial = true; _trail = float.Parse(a[i + 1], CultureInfo.InvariantCulture); _frameFights = a[i + 2] == "fight"; }
        _bench = Array.IndexOf(a, "--bench") >= 0; // Scripted checks use the practice field, unless they ask for the story.
        _story = Array.IndexOf(a, "--story") >= 0 || !Array.Exists(a, x => x is "--field" or "--class" or "--rescue" or "--shore" or "--fly" or "--bot" or "--bench" or "--record" or "--camera-trial");
    }

    /// <summary>Bold rings are striped black and white, so they show on any ground and to any eye.</summary>
    ImageTexture Ring => _hud.Marks ? _boldRing ??= BoldRing() : _ringArt; ImageTexture? _boldRing;
    static ImageTexture BoldRing()
    {
        var im = Image.CreateEmpty(256, 256, false, Image.Format.Rgba8);
        for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { var p = new Vector2(x - 127.5f, y - 127.5f); float d = p.Length() / 127.5f; bool light = Mathf.PosMod(p.Angle() / Mathf.Tau * 16, 1) < .5f; im.SetPixel(x, y, d > 1 ? new(0, 0, 0, 0) : d > .8f ? light ? Colors.White : new("1a1535") : d > .74f ? new("1a1535") : new(1, 1, 1, .22f)); }
        return ImageTexture.CreateFromImage(im);
    }

    static ImageTexture RingArt()
    {
        var im = Image.CreateEmpty(128, 128, false, Image.Format.Rgba8);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).Length() / 63.5f; float a = d > 1 ? 0 : d > .88f ? 1 : .3f + .22f * (((int)(d * 9)) % 2); im.SetPixel(x, y, new(1, .34f, .26f, a)); }
        return ImageTexture.CreateFromImage(im);
    }

    Node3D Campfire(Vector3 at)
    {
        var spot = new Node3D { Position = at with { Y = _world.Terrain.GroundAt(at.X, at.Z) } }; AddChild(spot);
        var wood = new StandardMaterial3D { AlbedoColor = new("62391f"), Roughness = 1 }; var stone = new StandardMaterial3D { AlbedoColor = new("8f9a86"), Roughness = 1 };
        for (int i = 0; i < 4; i++) spot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(.2f, .2f, 1.1f), Material = wood }, Position = new(0, .16f, 0), RotationDegrees = new(14, i * 45, 0) });
        for (int i = 0; i < 9; i++) { float t = Mathf.Tau * i / 9; spot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(.3f, .26f, .3f), Material = stone }, Position = new(MathF.Cos(t) * .85f, .1f, MathF.Sin(t) * .85f), RotationDegrees = new(0, i * 53, 0) }); }
        spot.AddChild(new OmniLight3D { Position = new(0, 1, 0), LightColor = new("ffb050"), LightEnergy = 1.4f, OmniRange = 6 }); _campfires.Add(spot.Position + Vector3.Up * .25f); return spot;
    }

    void Option(string key, float v)
    {
        switch (key)
        {
            case "volume": Sounds.Level("Master", v); break; case "music": Sounds.Level("Music", v); break; case "effects": Sounds.Level("Sfx", v); Sounds.Level("Ambience", v); break;
            case "look": _input.MouseSpeed = v; break; case "stick": _input.StickSpeed = v; break; case "sticks": _input.SwapSticks = v > .5f; break;
            case "text": _hud.TextScale = _meter.TextScale = _after.Card.TextScale = UiKit.Scale = v; if (_card is not null) _card.TextScale = _talk.TextScale = _end.TextScale = v; break;
            case "invert": _input.InvertLook = v > .5f; break;
            case "calm": UiKit.Calm = v > .5f; _camera.ReducedMotion = v > .5f; if (!_trial) _camera.Trail = v > .5f ? .8f : _trail; _cubes.Amount = v > .5f ? .5f : 1; break;
            case "marks": _hud.Marks = v > .5f; break; case "shake": _camera.Shake = v; break; case "soft": _softFlashes = v > .5f; ActorView.Brightness = _hud.Flash = v > .5f ? .35f : 1; break;
            case "nights": _sky.NightLight = v; _sky.Again(); break; case "haze": _sky.Haze = _weather.Amount = v; _sky.Again(); break;
            case "difficulty": _session.Do(new SetDifficulty((Difficulty)(int)MathF.Round(v))); break;
            case "captions": _hud.Captions = v > .5f; break; case "signs": _signs.On = v > .5f; break;
            case "full": if (_folder == "") Sounds.Window(v > .5f); break;
            case "vsync": if (DisplayServer.GetName() != "headless") DisplayServer.WindowSetVsyncMode(v > .5f ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); break;
        }
    }

    void OpenToFriends()
    {
        if (_session is not NetHost { IsOpen: false } host) return;
        bool open = Online.Open(host); _friends.IsOpen = open; _menu.Close(); _hud.Banner(open ? "Making an invite" : Online.Notice!, open ? "Asking your router to let friends in" : ""); Online.Notice = null;
    }

    Doorway? _told;
    /// <summary>Hands the player their invite once it is ready.</summary>
    void HandOutInvite()
    {
        if (Online.Door is not { } door) return; door.Tend(); if (!door.Ready || door == _told) return; _told = door;
        if (door.Invite is not { } invite) { _hud.Banner("Friends cannot join", "This computer has no network"); return; }
        DisplayServer.ClipboardSet(invite); GD.Print($"INVITE {invite} | {door.State}"); _hud.Banner("Invite copied. Paste it to your friends", door.State);
    }

    /// <summary>A menu opened or closed. Behind one that covers the view, the world is not drawn.</summary>
    void Pause(bool on, bool covers)
    {
        if (!_begun) return;
        _autosave?.Now(_hero); if (_card is not null) { _card.Visible = !on; _talk.Paused = on; }
        _paused = on; _hud.Visible = _bossBar.Visible = _taming.Card.Visible = _meter.Visible = _after.Card.Visible = !on; _input.Active = !on; Input.MouseMode = on ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured; GetViewport().Disable3D = on && covers; if (!on && _talk is { Open: true }) { _input.Active = false; Input.MouseMode = Input.MouseModeEnum.Visible; }
    }
    public override void _UnhandledInput(InputEvent e) { if (!_paused && _input.Opens(e) is { } id) _menu.Open(id); }
    public override void _Notification(int what) { if (what == NotificationApplicationFocusOut && _bot is null && !_paused && _menu is not null) _menu.Open("Menu"); }

    public override void _Process(double step)
    {
        float delta = MathF.Min((float)step, .1f); bool scripted = _folder != "";
        if (!_begun)
        {
            _left += delta; while (_left >= SimConst.Dt) { _session.Step(default); _left -= SimConst.Dt; }
            if (_session.State == SessionState.Ended) Leave(_session.Ended); else if (_session.World is not null) { _left = 0; Begin(); }
            return;
        }
        if (_session.State == SessionState.Ended) { Leave(_session.Ended); return; }
        if (scripted)
        {
            _terrain.Follow(Conv.View(_hero.Feet)); if (_terrain.Pending > 0 && _settle < 100000) { _settle++; if (_frame == 0) { RenderingServer.RenderLoopEnabled = false; return; } }
            delta = SimConst.Dt;
        }
        if (_trial) delta = SimConst.Dt;
        if (_bench) { _frameTimes.Add(step * 1000); if (_time > 20) { Report(); return; } }
        if (_paused && _session is NetHost { IsOpen: false }) { _hud.Refresh(delta); return; }          // a shared world does not wait
        float alpha = 1;
        // A recording hurries through the ticks between pictures, then steps one tick a frame just before each: a second for the first, a fifth after that.
        int calm = _frame < _first ? 60 : 12, due = _frame < _first ? _first : _first + ((_frame - _first) / _every + 1) * _every;
        for (int i = 0; scripted && _show is null && i < 19 && _frame < due - calm; i++) { Tick(); _frame++; if (_frame > _first) delta += SimConst.Dt; }
        for (int i = 0; _show is not null && i < 9 && _frame > 2 && !_show.Exists(f => f > _frame - 8 && f - _frame < 28); i++) { Tick(); _frame++; }          // and between moves
        _time += delta;
        if (scripted || _trial) Tick(); else { _left += delta * _session.Rate; int most = 6; while (_left >= SimConst.Dt && most-- > 0) { Tick(); _left -= SimConst.Dt; } if (most < 0) _left = 0; alpha = _left / SimConst.Dt; }

        var riding = _hero.Riding; foreach (var v in _views.Values) if (v.Actor is not Hero) v.Draw(alpha, delta);
        foreach (var v in _views.Values) if (v.Actor is Hero h) { v.SitOn(h.Riding is { } on && _views.TryGetValue(on.Id, out var seat) ? seat : null, h.Seat == 1); v.Draw(alpha, delta); }
        _classes.Draw(alpha, delta); var me = _views[_hero.Id];
        var look = _bot is null ? _input.Look(delta) : Vector2.Zero; if (_reader is not null) look = new(Mathf.Wrap(_camera.Yaw - _reader.CameraYaw, -Mathf.Pi, Mathf.Pi) * (1 - MathF.Exp(-6 * delta)), 0);
        if (_bot is not null && _show is null && !_trial && !_tour.StartsWith("cliff", StringComparison.Ordinal) && !_tour.StartsWith("chest", StringComparison.Ordinal)) { if (_swimmer is not null) _camera.Pitch += (_swimmer.CameraPitch - _camera.Pitch) * (1 - MathF.Exp(-5 * delta)); float off = Mathf.Wrap((_posed ?? _racer?.CameraYaw ?? (_beyond ? (float?)_beyondYaw : null) ?? _swimmer?.CameraYaw ?? _flier?.CameraYaw ?? _rescuer?.CameraYaw ?? _bot.CameraYaw) - _camera.Yaw, -Mathf.Pi, Mathf.Pi); look = new(-off * (1 - MathF.Exp(-6 * delta)), 0); }
        var calming = CalmBeside(); if ((_taming.Beside() ?? calming) is { } side && !_camera.ReducedMotion && (_bot is not null || look == Vector2.Zero)) { look = Vector2.Zero; _camera.Yaw = Mathf.LerpAngle(_camera.Yaw, side, 1 - MathF.Exp(-1.6f * delta)); }
        if (_story && (_talk.Open || _end.Showing)) look = new(TalkTurn(delta), 0);
        var at = riding is null ? me.Feet : _views[riding.Id].Feet;
        bool under = riding is not null && PondbackKit.Under(_world.Context, riding); _camera.Climbing = riding is { Doing: MountDoing.Climbing }; _camera.FreeLook = riding is { Doing: MountDoing.Diving }; float sea = _world.Terrain.WaterLevel; _camera.Waterline = !under && _world.Terrain.GroundAt(at.X, at.Z) < sea ? sea : null; _camera.Follow(at, Conv.View(_hero.Velocity), riding?.Yaw ?? _hero.Yaw, riding is not null, riding is { Charging: true }, look, delta, _frameFights && calming is null ? Foes() : null);
        _treasure.Refresh(delta); _flight.Refresh(delta); _after.Refresh(delta);
        foreach (var v in _views.Values) if (v.Actor is Mount { Wild: null }) v.KeepClearOf(v.Actor == riding ? _camera.Position + Vector3.Up * 99 : _camera.Position, me.Feet + Vector3.Up, _boss is { Alive: true, Height: < 3 } small && v.Actor != riding ? Conv.View(small.Feet) + Vector3.Up * 1.2f : null, delta);
        me.Visible = _camera.Reach > 1.5f; if (riding is not null) _views[riding.Id].Visible = me.Visible;          // pressed against a wall, see past yourself
        _terrain.Follow(at); _terrain.OpenLeaves(_camera.Reach); _sky.Follow(at, delta); DrawSky(at, delta); _sea.Draw(_camera.Position, delta); _cubes.Step(delta); _loot.Step(delta, at + Vector3.Up * 1.1f); Ambient(delta, at); _taming.Refresh(delta); Climbers(delta); Prompts(); DrawBoss(delta); DrawFoes(delta); _hud.Refresh(delta); _taming.Card.Hushed = _after.Card.Alone; _signs.Hushed = _taming.Card.Covers > 0 || _after.Card.Alone || _bossBar.Showing; if (_story) Follow(delta); _signs.Refresh(delta);
        HandOutInvite(); MindTrade(); if (scripted) Capture(); if (_trial) Judge(); if (Online.For > 0 && _time > Online.For) Tell();
    }

    /// <summary>The middle of the enemies fighting nearby, or nothing.</summary>
    Vector3? Foes()
    {
        var sum = Vector3.Zero; float weight = 0;
        foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true, Mood: EnemyMood.Fight } e) { float d = (e.Feet - _hero.Feet).Length(); if (d > 15) continue; float w = 1 / (d + 2); sum += Conv.View(e.Feet) * w; weight += w; }
        return weight > 0 ? sum / weight : null;
    }
    bool _frameFights = true; float? _posed; bool _charge;

    void Tick()
    {
        InputFrame input;
        if (_racer is not null || _beyond) input = Beyond(); else if (_foes > 0) input = ShowingFoes(); else if (_travel) input = Travelling(); else if (_show is not null) input = Showing(); else if (_reader is not null) { input = _reader.Next(); if (_session is NetClient) { foreach (var (_, c) in _world.Context.Commands) _session.Do(c); _world.Context.Commands.Clear(); } } else if (_bot is not null) input = _swimmer?.Next() ?? _flier?.Next() ?? _rescuer?.Next() ?? _bot.Next();
        else
        {
            var stick = _input.Move(); var turn = new Basis(Vector3.Up, _camera.Yaw) * new Vector3(stick.X, 0, stick.Y);
            input = new(_world.Context.Tick, _input.Held(), new(turn.X, turn.Z), _camera.Yaw, _camera.Pitch);
        }
        if (_tour.StartsWith("cliff", StringComparison.Ordinal)) input = Climbing();
        if (_charge && _world.Context.Actors.OfType<Enemy>().Where(e => e.Alive).MinBy(e => (e.Feet - _hero.Feet).LengthSquared()) is { } goal)
        {
            var to = new System.Numerics.Vector2(goal.Feet.X - _hero.Feet.X, goal.Feet.Z - _hero.Feet.Z); float far = to.Length(); _posed = MathF.Atan2(-to.X, -to.Y) + 1.15f; if (far < 5) _charge = false;
            input = new(_world.Context.Tick, far < 11 ? Buttons.Dodge : 0, to / MathF.Max(.1f, far), 0, 0);
        }
        if (_tour.StartsWith("meet.", StringComparison.Ordinal)) input = new(_world.Context.Tick, _world.Context.Tick is > 60 and < 66 ? Buttons.Interact : 0, default, _camera.Yaw, 0);
        if (_tour.StartsWith("chest", StringComparison.Ordinal)) input = new(_world.Context.Tick, _world.Context.Tick is > 150 and < 156 ? Buttons.Interact : 0, default, _camera.Yaw, 0);
        if (_story) input = Hold(input);
        Pressing(input);
        _session.Step(input); if (_session.State == SessionState.Ended) return;
        Sync();
        foreach (var e in _world.Events) { See(e); _sea.See(e); _taming.See(e); _treasure.See(e); _flight.See(e); SeeAfter(e); HearTrade(e); if (_story) Hear(e); }
        _autosave?.Step(_world, _hero);
    }

    void Sync()
    {
        foreach (var a in _world.Context.Actors)
        {
            if (a is Forage) continue;
            if (!_views.TryGetValue(a.Id, out var v))
            {
                _views[a.Id] = v = ActorView.Create(a, _world.Terrain); AddChild(v); var made = v; Watch(v);
                if (a is Hero or Mount) { v.Anim.Footfall += p => Step(made, p); v.Anim.Cue += c => { if (c == "stroke" && made.SpeedNow > .8f) _sound.PlayAt("water.stroke", made.Feet, made.Actor is Mount ? .8f : .4f); }; }
            }
            v.Ticked();
        }
        _gone.Clear(); foreach (var id in _views.Keys) if (_world.Context.Find(id) is null) _gone.Add(id);
        if (_gone.Count > 0) foreach (var v in _views.Values) if (v.Actor is Hero h && (h.Riding is null || _gone.Contains(h.Riding.Id))) v.SitOn(null);
        foreach (var id in _gone) { _views[id].QueueFree(); _views.Remove(id); }
        _classes.Ticked();
        _gone.Clear(); foreach (var (id, d) in _warnings) { if (_world.Context.Find(id) is Enemy { Attack: { } a } e && e.AttackTime < a.Windup) { float t = e.AttackTime / a.Windup; d.Modulate = new(1, 1, 1, .35f + t * .65f); float s = CombatResolver.ReachOf(e, a) * 2 * (.35f + .65f * MathF.Min(1, t * 1.6f)); d.Size = new(s, 4, s); } else _gone.Add(id); }
        foreach (var id in _gone) { _warnings[id].QueueFree(); _warnings.Remove(id); }
    }

    string Ground(Vector3 p) => p.Y < _world.Terrain.WaterLevel ? "water" : _world.Terrain.At(Mathf.FloorToInt(p.X * 2), Mathf.FloorToInt(p.Y * 2 - .5f), Mathf.FloorToInt(p.Z * 2)) switch { Sim.World.Cube.Stone or Sim.World.Cube.Masonry => "stone", Sim.World.Cube.Wood or Sim.World.Cube.Plank => "wood", _ => "grass" };
    void Step(ActorView v, Vector3 p)
    {
        bool mount = v.Actor is Mount; if (v.Actor is Mount { Doing: MountDoing.Climbing }) { Hoof(v, p); return; } if (!v.Actor.Grounded || v.SpeedNow < .5f) return; _sound.PlayAt((mount ? "step." + ActorView.Call(v.Actor, "") : "step.hero.") + Ground(p), p, mount ? 1 : .7f);
        if (v.SpeedNow > (mount ? 8 : 5)) _cubes.Puff(p, -Conv.View(v.Actor.Velocity) * .25f, mount ? 3 : 1, mount ? .15f : .09f);
    }

    // ---- what happened this tick ----

    bool Mine(EntityId id) => id == _hero.Id || id == _hero.Companion?.Id;
    /// <summary>How much of a jolt from something at this place reaches you, whoever caused it.</summary>
    float Near(EntityId by, Vector3 at) => Mine(by) ? 1 : Mathf.Clamp(1 - at.DistanceTo(Conv.View(_hero.Feet)) / 14, 0, .6f);

    void See(ISimEvent e)
    {
        var ctx = _world.Context; _classes.See(e, EventCodec.Subject(e) == _hero.Id);
        if (SeeFoes(e) || SeeBoss(e)) return;
        switch (e)
        {
            case ActionStarted a when _views.TryGetValue(a.Actor, out var v):
                v.Act(a.Action.Value, a.Windup);
                if (v.Actor is Hero) { if (_classes.Began(a, v)) { if (Mine(a.Actor)) _swings++; } else if (a.Action.Value.StartsWith("attack.", StringComparison.Ordinal)) { if (Mine(a.Actor)) _swings++; _sound.PlayAt("swing.mace", v.Feet, 1, a.Windup); } else if (a.Action.Value is not "skill.leap_off") _sound.PlayAt(a.Action.Value, v.Feet); }
                else if (v.Actor is Enemy { Attack: { } atk } foe) { _sound.PlayAt(atk.SoundKey, v.Feet, 1, a.Windup); if (atk is { ArcDegrees: >= 359, Style: AttackStyle.Strike }) Warn(foe, atk); SayAloud(foe, atk, v); }
                break;
            case DamageDealt d: Hit(d); break;
            case ActorDefeated d when _views.TryGetValue(d.Actor, out var v):
                if (v.Actor is Enemy dead) { _sound.PlayAt("hit.defeat", v.Feet); _sound.PlayAt(Voice(dead, "defeat"), v.Feet); _cubes.Burst(Conv.View(dead.Centre), Conv.View(dead.Velocity) * .5f, dead.Kind.Rank == EnemyRank.Normal ? 22 : 60, 6, .24f, Skin(dead), 0, 1.1f); _camera.Jolt((dead.Boss ? .5f : .18f) * Near(d.By, v.Feet)); }
                else if (!Mine(d.Actor)) { _sound.PlayAt("player.defeat", v.Feet); if (v.Actor is Hero friend) _hud.Banner($"{friend.Name} is knocked down", ""); }
                else { _sound.Play("player.defeat"); _hud.Banner("Knocked down", "You wake by the campfire with nothing lost"); }
                break;
            case XpGained x when Mine(x.Hero): _hud.Pop(Conv.View(x.At) + Vector3.Up * 1.1f, $"+{x.Amount} XP", "", new("ffce4a"), 34); _sound.Play("ui.xp"); break;
            case LootGained l when Mine(l.Hero): Loot(l); break;
            case LevelledUp l: if (Mine(l.Hero)) { _hud.Banner($"Level {l.Level}", l.Level == HeroSystem.GliderLevel ? "You can glide now. Jump again when high in the air" : l.Level == 10 ? $"Your {Words.Of(_world.Context.Content, _hero.Weapon.NameKey).ToLowerInvariant()} makes you a {Words.Of(_world.Context.Content, _world.Context.Content.Get<Saddlewild.Sim.Progression.SkillNodeDef>(_hero.Weapon.Path).NameKey)}" : "Stronger, tougher, fully healed"); _sound.Play("ui.level_up"); } _cubes.Ring(_views[l.Hero].Feet, 3, 40, Golden, .9f); _cubes.Sparkle(_views[l.Hero].Feet, 40, Golden); break;
            case Jumped j when _views.TryGetValue(j.Actor, out var v): _sound.PlayAt("player.jump", v.Feet, v.Actor is Mount ? .6f : 1); _cubes.Puff(v.Feet, Vector3.Zero, 6); break;
            case TookHold t when _views.TryGetValue(t.Hero, out var v): _sound.PlayAt("step.hero.stone", v.Feet, 1.3f); _cubes.Puff(v.Feet + Vector3.Up, Vector3.Zero, 5); break;
            case GliderOpened g when _views.TryGetValue(g.Hero, out var v): _sound.PlayAt("mount.leap_off", v.Feet, .7f); break;
            case ArmsTiring t when Mine(t.Hero): _sound.Play("ui.meter_low"); break;
            case Landed l when _views.TryGetValue(l.Actor, out var v) && v.Actor is not Enemy: _sound.PlayAt("player.land", v.Feet, Mathf.Clamp(l.Speed / 14, .3f, 1.3f)); _cubes.Puff(v.Feet, Vector3.Zero, (int)Mathf.Clamp(l.Speed, 4, 18), .15f); if (l.Speed > 13 && Mine(l.Actor)) _camera.Jolt(.16f); if (v.Actor is Mount && !v.Actor.Action.Running && v.SpeedNow < 6) v.Anim.PlayAction("land"); break;
            case Dodged d: _views[d.Actor].Dodge(); _sound.PlayAt("player.dodge", _views[d.Actor].Feet); _cubes.Puff(_views[d.Actor].Feet, -Conv.View(_views[d.Actor].Actor.Velocity) * .3f, 9); break;
            case ClimbBegan or ClimbEnded or GripLost: SeeClimb(e); break;
            case Skidded s: { var v = _views[s.Mount]; v.Anim.PlayAction("skid"); _cubes.Puff(v.Feet, Conv.View(v.Actor.Velocity) * .5f, 18, .18f); _sound.PlayAt("player.dodge", v.Feet, .8f); break; }
            case ChargeBegan c:
                {
                    var v = _views[c.Mount];
                    if (!c.Launched) { v.Anim.PlayAction("charge_windup", .15f, .01f, .05f); _sound.PlayAt(ActorView.Call(v.Actor, "charge"), v.Feet); if (Mine(c.Mount)) _charges++; }
                    else { v.Anim.StopAction(); if (Rider(c.Mount) is { Actor: Hero { Class: HeroClass.Warden } } lancer) lancer.Anim.PlayAction("couch"); _sound.PlayAt(((Mount)v.Actor).Kind.SaddleSkill.Value, v.Feet); if (v.Actor is Mount { Kind.Kind: MountKind.Emberjack }) _cubes.Flames(v.Feet, 26, .34f); if (Mine(c.Mount)) _camera.Jolt(.22f); }
                    break;
                }
            case ChargeEnded c: Rider(c.Mount)?.Anim.StopAction(); if (c.HitWall) { if (Mine(c.Mount)) _camera.Jolt(.4f); _sound.PlayAt("hit.block", _views[c.Mount].Feet); _cubes.Burst(_views[c.Mount].Feet + Vector3.Up, Vector3.Up * 2, 14, 4, .2f, Leafy); } break;
            case FireLaid f: _cubes.Flames(Conv.View(f.At), 5, .3f); break;
            case Shockwave s: Wave(s); break;
            case LeaptOff l: if (Mine(l.Player)) _leaps++; _views[l.Player].SitOn(null); _views[l.Player].Anim.PlayAction("leap_off"); _sound.PlayAt("mount.leap_off", _views[l.Player].Feet); _cubes.Puff(_views[l.Player].Feet, Vector3.Zero, 8); break;
            case MountCalled c: if (Mine(c.Hero)) { _calls++; _answer = .75f; } _sound.PlayAt("player.whistle", _views[c.Hero].Feet); if (!_views[c.Hero].Actor.Action.Running) _views[c.Hero].Anim.PlayAction("whistle"); break;
            case MountedUp m: _sound.PlayAt("mount.up", _views[m.Hero].Feet); _views[m.Hero].SitOn(_views[m.Mount], _views[m.Hero].Actor is Hero { Seat: 1 }); if (_views[m.Hero].Actor is Hero { Seat: 1 } mate && mate != _hero && m.Mount == _hero.Riding?.Id) _hud.Banner($"{mate.Name} is riding with you", ""); _views[m.Hero].Anim.PlayAction("mount_up"); if (m.Hero == _hero.Id) _seated = _time; _cubes.Puff(_views[m.Mount].Feet, Vector3.Zero, 8); break;
            case Spat s: if (_views.TryGetValue(s.From, out var spitter)) _sound.PlayAt(spitter.Actor is Enemy by && _sound.Has(Voice(by, "shoot")) ? Voice(by, "shoot") : "spitter.spit", spitter.Feet); break;
            case Splashed { Kind: "stone" } s: _cubes.Burst(Conv.View(s.At), Vector3.Up * 2, 14, 4, .16f, Rubble); _cubes.Puff(Conv.View(s.At), Vector3.Zero, 4, .12f); _sound.PlayAt("folk.stone", Conv.View(s.At)); break;
            case Splashed s: _cubes.Burst(Conv.View(s.At), Vector3.Up * 2, 16, 4, .17f, Splash); _sound.PlayAt("spitter.splat", Conv.View(s.At)); break;
            case Healed h: if (h.Why == "potion") { _sound.PlayAt("player.potion", _views[h.Actor].Feet); _views[h.Actor].Anim.PlayAction("drink"); } _cubes.Sparkle(_views[h.Actor].Feet, h.Why == "potion" ? 26 : 8, Mending); if (h.Amount >= 5) _hud.Pop(_views[h.Actor].Feet + Vector3.Up * 2, $"+{h.Amount}", "", new("8fe39a"), 30); break;
            case HeroReturned r: _views[r.Hero].SitOn(null); _views[r.Hero].Anim.StopAction(); _cubes.Sparkle(Conv.View(_views[r.Hero].Actor.Feet), 30, Golden); if (!Mine(r.Hero)) break; _camera.Snap(); if (r.Why != "defeated") _hud.Banner("Back on solid ground", ""); break;
            case HelpedUp r: _views[r.Hero].Anim.StopAction(); _cubes.Sparkle(Conv.View(_views[r.Hero].Actor.Feet), 30, Mending); _sound.PlayAt("player.potion", _views[r.Hero].Feet); break;
            case PackStirred p when _views.TryGetValue(p.Enemy, out var v): v.Anim.PlayAction("alert"); _sound.PlayAt(v.Actor is Enemy up ? Voice(up, "alert") : "snapper.alert", v.Feet); break;
            case MountMeterLow w when Mine(w.Mount): _sound.Play("ui.meter_low"); if (_hero.Riding is { Doing: MountDoing.Climbing } tiring) _sound.PlayAt(ActorView.Call(tiring, "tired"), Conv.View(tiring.Feet)); break;
            case Dived d when Mine(d.Mount): _dives++; break;
            case ShellRaised w when Mine(w.Mount): _walls++; break;
            case Refused r when Mine(r.Hero): _hud.Refuse(r.Why); _sound.Play("ui.back", .7f); break;
        }
    }
    float _answer;

    void Loot(LootGained l)
    {
        var def = _world.Context.Content.Get<ItemDef>(l.Item); string name = ItemLooks.Name(_world.Context.Content, def.NameKey); var colour = ItemLooks.Of(def, l.Rarity);
        _loot.Toss(def, l.Rarity, l.Count, Conv.View(l.At), () =>
        {
            var at = _views[_hero.Id].Feet; _sound.Play("ui.loot", def.Made ? 1 : .6f); _cubes.Sparkle(at, def.Made ? 14 : 3, [colour, new("ffffff")]);
            _lootLine = _time - _lootAt < .7f ? (_lootLine + 1) % 4 : 0; _lootAt = _time;       // several at once stand above each other
            _hud.Pop(at + Vector3.Up * (2.1f + _lootLine * .45f), def.Made || l.Count == 1 ? name : $"{name} ×{l.Count}", l.ToChest ? "sent to your chest" : def.Made ? ItemLooks.Name(_world.Context.Content, "rarity." + l.Rarity.ToString().ToLowerInvariant()) : "", colour.Lightened(.35f), def.Made ? 34 : 28);
        });
    }
    float _lootAt = -9; int _lootLine;

    void Warn(Enemy e, AttackDef a)
    {
        var d = new Decal { TextureAlbedo = Ring, Size = new(a.Range, 4, a.Range), Position = Conv.View(e.Feet) + Vector3.Up * .5f, AlbedoMix = 1, UpperFade = .1f, LowerFade = .1f, CullMask = 1 }; AddChild(d); if (_warnings.Remove(e.Id, out var old)) old.QueueFree(); _warnings[e.Id] = d;
    }

    ActorView? Rider(EntityId mount) => _world.Context.Find(mount) is Mount { Rider: { } r } ? _views.GetValueOrDefault(r.Id) : null;

    void Wave(Shockwave s)
    {
        var at = Conv.View(s.At); float near = at.DistanceTo(Conv.View(_hero.Feet)) < 3 ? 1 : Near(EntityId.None, at); if (_classes.Wave(s, near)) return;
        switch (s.Kind)
        {
            case "skill.talon_drop": break;      // FlightView draws it
            case "skill.leap_off": _cubes.Ring(at, s.Radius, 44, Leafy, 0, .3f); _cubes.Burst(at, Vector3.Up * 3, 18, 5, .24f, Leafy); _sound.PlayAt("mount.leap_hit", at); _camera.Jolt(.5f * near); _camera.Kick(6 * near); break;
            case "skill.quake": _cubes.Ring(at, s.Radius, 64, Leafy, 0, .38f); _cubes.Ring(at, s.Radius * .6f, 24, Golden, .7f, .2f); _camera.Jolt(.6f * near); _camera.Kick(7 * near); break;
            case "skill.crack": _cubes.Ring(at, s.Radius, 30, Leafy, 0, .34f); _cubes.Burst(at, Vector3.Up * 6, 22, 4, .3f, Golden); _sound.PlayAt("mount.leap_hit", at); _camera.Jolt(.3f * near); break;
            case "skill.rally": _cubes.Ring(at, s.Radius, 40, Golden, .9f, .18f); _cubes.Sparkle(at, 30, Golden); break;
            default: _cubes.Ring(at, s.Radius, 50, Leafy, 0, .34f); _sound.PlayAt("bruiser.slam", at); _camera.Jolt(Mathf.Clamp(1 - at.DistanceTo(Conv.View(_hero.Feet)) / 14, 0, .6f)); break;
        }
    }

    void Hit(DamageDealt d)
    {
        if (!_views.TryGetValue(d.Hit.Target, out var v)) return;
        var at = Conv.View(d.At); var push = Conv.View(v.Actor.Velocity) * .35f;
        if (v.Actor is Hero h)
        {
            float felt = Mine(h.Id) ? 1 : 0;
            if (d.Hit.Blocked) { _sound.PlayAt("hit.block", at); v.Anim.PlayAction("brace_hit"); _cubes.Burst(at + Conv.View(h.Forward) * .7f, Vector3.Up, 12, 5, .12f, Blue, .8f, .4f); _camera.Jolt(.12f * felt); _hud.Pop(at + Vector3.Up, "Blocked", "", new("8f9be8"), 26); if (h.Bracing) v.Anim.PlayAction("brace"); return; }
            if (felt > 0) _hud.Hurt(); v.Flash(); _camera.Jolt(.34f * felt); _sound.PlayAt("player.hurt", at); if (h.StaggerLeft > 0 || !h.Action.Running) v.Anim.PlayAction("hurt"); _cubes.Burst(at, push, 7, 4, .13f, [new("ff6b6b"), new("ffffff")]); _hud.Pop(at + Vector3.Up, "\u2212" + d.Hit.Damage, "", new("ff8a8a"), 28); return;
        }
        if (v.Actor is not Enemy foe) return;
        if (d.Hit.Blocked) { _sound.PlayAt("hit.block", at); _cubes.Burst(at + Conv.View(foe.Forward) * foe.HalfWidth, Vector3.Up, 10, 5, .12f, Shield, .6f, .4f); _hud.Pop(at + Vector3.Up * .7f, d.Hit.Damage.ToString(), "guarded", Blue[0], 28); return; }
        bool burn = d.Source == DamageSource.Mount && d.Hit.Damage < _hero.Level * 2 && !d.Hit.Staggered && !d.Hit.Killed, heavy = d.Source is DamageSource.SaddleSkill or DamageSource.LeapOff or DamageSource.Ambush || foe.Tumbling, shot = _world.Context.Find(d.Hit.Attacker) is Hero by && _world.SkillsOf(by.Class)[1].Far;
        v.Flash(foe.Boss ? .3f : burn ? .5f : 1); string word = d.Source switch { DamageSource.SaddleSkill => _world.Context.Find(d.Hit.Attacker) is Hero rider ? Winged(rider) ? "talons" : rider.Riding is { Kind.Kind: MountKind.Cragram } ? "headbutt" : "charge" : "charge", DamageSource.LeapOff => "leap", DamageSource.Mount when !burn => "bite", DamageSource.Ambush => "ambush", _ => "" };
        _hud.Pop(at + Vector3.Up * .7f, d.Hit.Damage.ToString(), burn ? "" : word, burn ? new("ff9a56") : new("ffe14f"), (burn ? 24 : heavy ? 64 : 40) * (Mine(d.Hit.Attacker) ? 1 : .6f));
        if (burn) { _cubes.Flames(at, 3, .16f); return; }
        float stop = heavy ? .085f : d.Hit.Killed ? .07f : .045f; v.Freeze(stop); if (!shot && d.Source is (DamageSource.Basic or DamageSource.ClassSkill or DamageSource.Ambush)) _views.GetValueOrDefault(d.Hit.Attacker)?.Freeze(stop);
        _sound.PlayAt(heavy ? "hit.heavy" : "hit.flesh", at); if (d.Source == DamageSource.SaddleSkill && word == "charge") _sound.PlayAt("skill.charge.hit", at); if (word == "headbutt") { _sound.PlayAt("skill.headbutt.hit", at); _cubes.Ring(at, 1.6f, 18, Rock, 0, .18f); _camera.Kick(5 * Near(d.Hit.Attacker, at)); }
        _cubes.Burst(at, push, heavy ? 20 : 9, heavy ? 7 : 5, heavy ? .22f : .16f, Skin(foe)); _cubes.Burst(at, Vector3.Zero, heavy ? 8 : 4, 7, .1f, Sparks, 1.2f, .3f);
        if (Mine(d.Hit.Attacker)) { _camera.Jolt(heavy ? .26f : .1f); _camera.Kick(heavy ? 3.5f : 1); } if (!d.Hit.Killed) { _sound.PlayAt(Voice(foe, "hurt"), at); if (d.Hit.Staggered) v.Anim.PlayAction("hurt"); }
    }

    void Ambient(float delta, Vector3 at)
    {
        float speed = new Vector2(_hero.Velocity.X, _hero.Velocity.Z).Length(); bool ride = _hero.Riding is not null; bool near = false;
        foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true, Mood: EnemyMood.Fight or EnemyMood.Alert }) near = true;
        _fight = Mathf.MoveToward(_fight, near ? 1 : 0, delta * (near ? 1.4f : .35f)); _sound.SetMusic(ride ? Mathf.Clamp(speed / 13, 0, 1) : 0, BossMusic(_fight));
        if (_wind is not null) _wind.Volume = _sea.Under ? 0 : Mathf.Clamp((speed - 5) / 12, 0, 1); if (_fire is not null) _fire.Volume = Mathf.Clamp(_world.Context.Hazards.Count / 10f, 0, 1);
        if (_river is not null) _river.Volume = Mathf.Clamp(1 - (_world.Terrain.GroundAt(at.X + 12, at.Z) - _world.Terrain.WaterLevel) / 3, 0, _sea.Under ? 0 : .7f);
        if (_answer > 0 && (_answer -= delta) <= 0 && _hero.Companion is { } pal) _sound.PlayAt(ActorView.Call(pal, "answer"), Conv.View(pal.Feet));
        if ((_idleCall -= delta) < 0) { _idleCall = 9 + GD.Randf() * 10; if (_hero.Companion is { } m) _sound.PlayAt(ActorView.Call(m, "idle"), Conv.View(m.Feet)); foreach (var a in _world.Context.Actors) if (a is Enemy { Mood: EnemyMood.Idle } e && (e.Feet - _hero.Feet).Length() < 40) { _sound.PlayAt(Voice(e, "idle"), Conv.View(e.Feet)); break; } }
        for (int i = 0; i < 4; i++) { if (_wasCooling[i] > 0 && _hero.Cooldowns[i] <= 0 && _hud.Skills[i].Cooldown > 4) _sound.Play("ui.skill_ready", .7f); _wasCooling[i] = _hero.Cooldowns[i]; }
        if ((_flame += delta) > .07f) { _flame = 0; foreach (var fire in _campfires) if (at.DistanceTo(fire) < 60) _cubes.Flames(fire, 1, .26f); int n = _world.Context.Hazards.Count; for (int i = 0; i < n; i++) if ((_flicker + i) % 5 == 0) _cubes.Flames(Conv.View(_world.Context.Hazards[i].At), 1, .22f); _flicker++; }
        bool low = _hero.Alive && _hero.Health < _hero.MaxHealth * .3f; if (low && !_wasLow) _sound.Play("ui.meter_low"); _wasLow = low;
        if (_hero.RallyLeft > 0 && _flicker % 6 == 0 && _flame == 0) _cubes.Sparkle(at, 2, Golden);
    }
    float _flame; int _flicker;

    /// <summary>A returning character is not taught again what it has already done.</summary>
    bool Untaught(string did) => !_story || !_hero.Facts.Has("did." + did);
    bool FoeNear() { foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true } && (a.Feet - _hero.Feet).LengthSquared() < 45 * 45) return true; return false; }

    /// <summary>Teaches in play: one idea at a time, gone once it has been done.</summary>
    static bool Winged(Hero h) => h.Riding is { Kind.Wingbeats: > 0 };
    void Prompts()
    {
        Craft();
        (_hud.Prompt, _hud.Prompt2, _hud.PromptButton, _hud.PromptButton2) = (null, null, 0, 0); void Show(string a, Buttons b, string? c = null, Buttons d = 0) => (_hud.Prompt, _hud.PromptButton, _hud.Prompt2, _hud.PromptButton2) = (a, b, c, d);
        bool ride = _hero.Riding is not null; _input.HoldInteracts = !_hero.Alive;
        if (!_hero.Alive) { if (_hero.Help > 0) Show("Hold on, you are being helped up", 0); else if (_hero.DownLeft > 0) Show($"A friend can help you up. {MathF.Ceiling(_hero.DownLeft):0}", 0, "Hold to go to the campfire", Buttons.Interact); return; }
        foreach (var a in _world.Context.Actors) if (a is Hero fallen && FriendSystem.CanHelp(_hero, fallen)) { _input.HoldInteracts = true; Show($"Hold to help {fallen.Name} up", Buttons.Interact); return; }
        if (_hero.Climbing) { Show("Jump away", Buttons.Jump, "Let go", Buttons.Dodge); return; }
        if (_hero.Gliding) { Show("Fold the glider", Buttons.Jump); return; }
        if (_after.Racing) { if (!ride && _hero.Companion is not null) Show("Whistle, and get back on", Buttons.Whistle); return; }          // nothing else matters just now
        if (_story && Ask() is { } ask) { Show(ask, Buttons.Interact); return; }
        if (Humming(_hero)) Show("Keep still", 0); else if ((CalmPrompt() ?? _taming.Prompt() ?? _treasure.Prompt() ?? _after.Prompt() ?? PassagePrompt()) is { } offer) Show(offer, Buttons.Interact); else if (SecondSeat.Near(_world.Context, _hero) is { Owner: { } friend }) Show($"Ride with {friend.Name}", Buttons.Interact); else if (Seaside(ride) is { } sea) Show(sea.Say, sea.Press, sea.Also, sea.Press2); else if (!ride && _calls < 1 && _hero.Companion is not null) Show($"Whistle for your {_hero.Companion.Kind.Kind}", Buttons.Whistle); else if (Winged(_hero) && _flight.Drops < 2 && FoeNear() && _world.Kits.Of(_hero.Riding!).Ready(_hero.Riding!)) Show("Look at one and drop, talons first", Buttons.Dodge); else if (ride && _hero is { Seat: 0, Riding: { InWater: false, Kind.Kind: MountKind.Emberjack or MountKind.Cragram } } && _charges < 2 && Untaught("saddle_hit") && FoeNear()) Show(_hero.Riding is { Kind.Kind: MountKind.Cragram } ? "Headbutt the strongest one" : "Charge through them", Buttons.Dodge); else if (_climbs < 2 && Untaught("climb") && CliffAhead()) Show("Run into the cliff to climb it", 0); else if (Winged(_hero) && _flight.Beats < 3) Show("Beat your wings", Buttons.Jump); else if (ride && _leaps < 2 && Untaught("leap_off") && FoeNear()) Show("Leap off into a heavy hit", Buttons.Skill2, "Swing from the saddle", Buttons.Attack);
        else if (!ride && _leaps > 0 && _calls < 3 && _hero.Companion is not null && _fight < .1f) Show("Whistle, even while running", Buttons.Whistle); else if (!ride && _swings < 4 && _fight > .5f) Show("Attack", Buttons.Attack, "Dodge", Buttons.Dodge);
        else if (_hero.Health < _hero.MaxHealth * .4f && _hero.Potions > 0) Show("Drink a potion", Buttons.Potion);
        else if (_flight.Hint() is { } hint) Show(hint, 0);
        else if (Maker() is { } make) { Show(make, Buttons.Interact); _offered = _bot is null && _reader is null; }
    }

    int _dives, _walls;
    /// <summary>What to do on a turtle, taught once each.</summary>
    (string Say, Buttons Press, string? Also, Buttons Press2)? Seaside(bool ride)
    {
        if (!ride || _hero.Riding is not { Kind.Kind: MountKind.Pondback } m) return null;
        if (_hero.Seat == 1) return _time - _seated < 6 ? ("Hop off", Buttons.Whistle, "Leap off", Buttons.Skill2) : null;
        if (m.Doing == MountDoing.Diving) return _dives < 3 ? ("Look up or down to steer", 0, "Rise", Buttons.Jump) : null;
        if (m.InWater && !m.Grounded && _dives < 2) return ("Dive", Buttons.Jump, null, 0);
        return _walls < 2 && m.Doing != MountDoing.Shelled && FoeNear() ? ("Hold to raise the Shell Wall", Buttons.Dodge, null, 0) : null;
    }
    float _seated = -99;

    // ---- recordings and measurements ----

    void Capture()
    {
        _frame++; if (_frame % 60 == 0) GD.Print($"frame {_frame} at {Time.GetTicksMsec()} ms, {Engine.GetFramesDrawn()} drawn");
        // Only draw the frames that are kept, plus one before each. Needs no --fixed-fps, because a recording steps one tick a frame.
        if (_show is not null) { RenderingServer.RenderLoopEnabled = _show.Contains(_frame) || _show.Contains(_frame + 1); if (_show.Contains(_frame)) CallDeferred(nameof(Save), _frame); if (_frame > _show[^1]) GetTree().Quit(); return; }
        int next = _frame < _first ? _first : _first + ((_frame - _first) / _every + 1) * _every; RenderingServer.RenderLoopEnabled = next - _frame <= 1 || (_frame >= _first && (_frame - _first) % _every == 0);
        if (_frame >= _first && (_frame - _first) % _every == 0) CallDeferred(nameof(Save), _frame);
        if (_frame > _last) GetTree().Quit();
    }
    async void Save(int frame)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SaveJpg($"{_folder}/{frame:00000}.jpg", .92f);
    }
    /// <summary>With nobody touching the camera, how often is the nearest fighting enemy in view, and how much does the view swing?</summary>
    void Judge()
    {
        _turned += MathF.Abs(Mathf.Wrap(_camera.Yaw - _lastYaw, -Mathf.Pi, Mathf.Pi)); _lastYaw = _camera.Yaw; Enemy? near = null; float gap = 14;
        if (_hero.Riding is not null) foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true, Mood: EnemyMood.Fight } e && (e.Feet - _hero.Feet).Length() < gap) { gap = (e.Feet - _hero.Feet).Length(); near = e; }
        if (near is not null) { _fights++; if (_camera.IsPositionInFrustum(Conv.View(near.Centre))) _seen++; }
        if (_time < 90) return;
        GD.Print(FormattableString.Invariant($"CAMERA trail {_trail}, frames fights {_frameFights}: nearest enemy in view {_seen / (float)Math.Max(1, _fights):0%} of {_fights} mounted fighting ticks, view turned {_turned / _time * 57.3f:0} degrees a second")); GetTree().Quit();
    }

    /// <summary>Recordings can start somewhere other than the campfire: "pack3", "boss", "river", "cubes", "chest", "chest4", "menu", "fly", "skills", "saddle", "calm", "foes", "travel", "cliff", "cliff.side", "cliff.slide", "cliff.moss" and "cliff.butt" (the Cragram), a person such as "npc.oakum" (with --story), or a pack in data/world such as "hare_warren.1".</summary>
    void Tour()
    {
        if (_tour == "travel") { StartTravel(); return; } if (TourAfter()) return;
        if (_tour.StartsWith("cliff", StringComparison.Ordinal)) StartRam(); else if (_tour is "skills" or "saddle") StartShow(_tour == "saddle"); else if (_tour is "calm" or "foes") StartFoes(_tour == "calm");
        else if (_tour.StartsWith("pack", StringComparison.Ordinal))
        {
            _bot!.Pack = int.Parse(_tour[4..], CultureInfo.InvariantCulture); foreach (var a in _world.Context.Actors) if (a is Enemy e && e.Pack == _bot.Pack) { Go(e.Home.X + 6, e.Home.Z + 26); return; }
        }
        else if (_tour == "river") { for (float x = 10; x < 120; x += 1) if (_world.Terrain.GroundAt(x, 20) < _world.Terrain.WaterLevel) { Go(x - 14, 20); _bot!.Pack = -1; _camera.Yaw = -1.0f; _hud.Visible = false; return; } }
        else if (_tour == "boss")
        {
            var def = _world.Context.Content.Get<PackDef>(new("pack.snapper_hollow.boss")); _bot!.Pack = _world.PackNumber(def.Id.Value); Go(def.Centre.X, def.Centre.Y + 17);
        }
        else if (_tour == "cubes")
        {   // a weapon with a full set of cubes, to see one in the hand
            var mine = _hero.Items!; foreach (var m in Enum.GetValues<CubeMaterial>()) mine.Add(ItemIds.Cubes[m], 8);
            for (int n = 0; n < 32; n++) { var w = mine.Worn(Slots.Weapon)!; var at = new SimRandom((ulong)n * 7 + 1); for (int tries = 0; tries < 4000; tries++) if (mine.Do(new PlaceCube(w.Uid, new((sbyte)at.Range(-6, 6), (sbyte)at.Range(9, 24), (sbyte)at.Range(-6, 6), (CubeMaterial)(n % 4)))) is null) break; }
            HeroStats.Refresh(_hero);
        }
        else if (_tour.StartsWith("chest", StringComparison.Ordinal))
        {
            var c = _world.Treasure.All[_tour.Length > 5 ? int.Parse(_tour[5..], CultureInfo.InvariantCulture) : 0]; var at = _world.Treasure.PlaceOf(_world.Context, c); float s = MathF.Sin(c.Yaw), k = MathF.Cos(c.Yaw); Go(at.X - s * 1.5f, at.Z - k * 1.5f); _hero.Place(_hero.Feet with { Y = at.Y + .05f }, c.Yaw + MathF.PI); _bot!.Pack = -1; _camera.Yaw = c.Yaw + 4.0f;
        }
        else if (_tour.StartsWith("npc.", StringComparison.Ordinal)) { var n = _world.Context.Content.Get<Sim.Quests.NpcDef>(new(_tour)); var at = Sim.Quests.TalkSystem.PlaceOf(_world.Context, n); float y = n.Facing(_world.Context.Content); Go(at.X - MathF.Sin(y) * 3, at.Z - MathF.Cos(y) * 3); _camera.Yaw = y + MathF.PI; }
        else if (_tour.StartsWith("ride.", StringComparison.Ordinal))
        {   // "ride.-20,40,90": in the saddle at a spot, looking a way in degrees, 0 north and 90 west
            var n = _tour[5..].Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray(); float turn = Mathf.DegToRad(n[2]); Go(n[0], n[1]); _hero.Yaw = turn; if (_hero.Companion is { } pal) { pal.Yaw = turn; pal.Rider = _hero; _hero.Riding = pal; } _bot!.Pack = -1; _camera.Yaw = turn; _posed = turn;
        }
        else if (_tour == "charge")
        {   // ridden straight through a pack, seen from the side as in the concept
            foreach (var a in _world.Context.Actors) if (a is Enemy e && e.Pack == 0) { Go(e.Home.X, e.Home.Z + 17); break; }
            if (_hero.Companion is { } pal) { pal.Rider = _hero; _hero.Riding = pal; } _bot!.Pack = -1; _charge = true; _camera.Yaw = 1.15f;
        }
        else if (_tour == "menu") _menu.Open("Menu");
        else if (_tour.StartsWith("meet.", StringComparison.Ordinal)) { var at = TalkSystem.PlaceOf(_world.Context, _world.Context.Content.Get<NpcDef>(new("npc." + _tour[5..]))); Go(at.X, at.Z + 2.4f); _reader = null; }
        else if (_world.PackNumber("pack." + _tour) is > 0 and var den) { var def = _world.Context.Content.Get<PackDef>(new("pack." + _tour)); _bot!.Pack = den; if (def.Needs is { } need) _hero.Facts.Add(need, 1); _hero.Level = Math.Max(_hero.Level, def.Level); HeroStats.Refresh(_hero); _hero.Health = _hero.MaxHealth; bool narrow = _tour.Contains("roof") || _tour.Contains("sewer"); Go(def.Centre.X + (narrow ? 11 : 0), def.Centre.Y + (narrow ? 0 : def.Location.Value == "location.copperhold_keep" ? 11 : 18)); }
        void Go(float x, float z) { _hero.Place(_world.OnGround(x, z), 0); _hero.Companion?.Place(_world.OnGround(x + 2, z), 0); foreach (var v in _views.Values) v.Ticked(); }
    }

    /// <summary>For checks: says who shared the world, keeps a picture if asked, and stops.</summary>
    async void Tell()
    {
        SetProcess(false); var heroes = new List<Hero>(); foreach (var a in _world.Context.Actors) if (a is Hero h && _views.ContainsKey(h.Id)) heroes.Add(h);
        GD.Print(FormattableString.Invariant($"SHARED {(heroes.Count > 1 ? "OK" : "ALONE")}: {string.Join(", ", heroes.ConvertAll(h => $"{h.Name} at {h.Feet.X:0},{h.Feet.Z:0} level {h.Level}"))}; ping {_session.PingMs} ms"));
        if (Online.Picture is { } path) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SaveJpg(path, .92f); }
        GetTree().Quit(heroes.Count > 1 ? 0 : 1);
    }

    void Report()
    {
        var t = _frameTimes.GetRange(Math.Min(60, _frameTimes.Count), Math.Max(0, _frameTimes.Count - 60)); t.Sort(); double P(double p) => t.Count == 0 ? 0 : t[(int)(p * (t.Count - 1))];
        GD.Print(FormattableString.Invariant($"BENCH frames {t.Count} median {P(.5):0.0} ms, 99% {P(.99):0.0} ms, worst {P(1):0.0} ms, over 25 ms: {t.FindAll(x => x > 25).Count}, draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}")); GetTree().Quit();
    }
}
