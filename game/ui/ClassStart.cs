using System;
using System.Linq;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.Play;
using Saddlewild.Game.World;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Ui;

/// <summary>"Choose who you are": four heroes on plinths at the edge of a real wood in the Reach, with a card for each.</summary>
public sealed partial class ClassStart : Node3D
{
    static readonly (HeroClass Kind, string Icon, string About)[] Choices = [(HeroClass.Warden, "brace", "Shield, with mace or sword. Holds the line"), (HeroClass.Fletcher, "bow", "Bow or crossbow. Fights from far off"), (HeroClass.Stormhand, "staff", "Staff or storm lantern. Lightning and healing"), (HeroClass.Slipknife, "blades", "Twin blades or sickle. In and out fast")];
    static readonly string[] Cheers = ["rally", "hawkeye", "staff_1", "blades_1"];
    /// <summary>Where the plinths stand. Chosen for level ground with trees close behind.</summary>
    static readonly Vector2 Spot = new(292, 72);
    const float Apart = 1.78f;

    /// <summary>The level of whoever was last played in each class, and who was played last of all.</summary>
    public System.Collections.Generic.IReadOnlyDictionary<HeroClass, int> Saved { get; init; } = new System.Collections.Generic.Dictionary<HeroClass, int>(); public HeroClass First { get; init; }
    public event Action<HeroClass>? Picked; public Options Options { get; init; } = new(); public bool Ready0 => _land.Pending == 0;
    readonly StandardMaterial3D _gold = Flat("f2bd3c"), _stone = Flat("cbbf9f"); readonly MeshInstance3D[] _tops = new MeshInstance3D[4]; readonly Models.BoxModel[] _heroes = new Models.BoxModel[4]; readonly bool[] _able = new bool[4]; readonly Card[] _cards = new Card[4];
    TerrainView _land = null!; SkyView _sky = null!; PlayerInput _input = null!; PromptBar _prompts = null!; Control _ui = null!; ColorRect _veil = null!; Label _note = null!; ScreenHost _settings = null!; int _at; float _noteLeft, _leaving = -1; Vector2 _builtFor; Camera3D _eye = null!; SoundBank _sound = null!;
    static StandardMaterial3D Flat(string c) => new() { AlbedoColor = new(c), Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled };

    public override void _Ready()
    {
        ScreenHost.Keys(); _at = Math.Max(0, Array.FindIndex(Choices, c => c.Kind == First));         var content = ContentDb.Load(); for (int i = 0; i < 4; i++) _able[i] = ClassSkills.Slots[Choices[i].Kind].All(s => content.Has<ActionDef>(new(s)));
        var reach = new ReachGenerator(); float ground = (reach.SurfaceCube(FirstField.Seed, Mathf.FloorToInt(Spot.X * 2), Mathf.FloorToInt(Spot.Y * 2)) + 1) * .5f; var at = new Vector3(Spot.X, ground, Spot.Y);
        AddChild(_sky = new()); _sky.Start(FirstField.Seed, ReachGenerator.WaterCube * SimConst.CubeSize + .35f); AddChild(_land = new()); _land.Start(reach, FirstField.Seed); _land.Follow(at); for (int i = 0; i < 80; i++) _sky.Follow(at, 0);
        for (int i = 0; i < 4; i++)
        {
            var spot = new Node3D { Position = at + new Vector3((i - 1.5f) * Apart, 0, 0) }; AddChild(spot);
            spot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(1.42f, .8f, 1.42f), Material = Flat("8b9484") }, Position = new(0, -.18f, 0) }); spot.AddChild(_tops[i] = new MeshInstance3D { Mesh = new BoxMesh { Size = new(1.44f, .1f, 1.44f) }, Position = new(0, .26f, 0) });
            var h = _heroes[i] = UiKit.Hero(Choices[i].Kind); h.Position = new(0, .31f, 0); h.RotationDegrees = new(0, 180 + (i - 1.5f) * -9, 0); spot.AddChild(h); h.Animator!.SetLocomotion("idle");
        }
        AddChild(_eye = new() { Near = .1f, Far = 2600, Fov = 33 }); _eye.LookAtFromPosition(at + new Vector3(0, 1.6f, 7.5f), at + new Vector3(0, .8f, 0)); _eye.MakeCurrent();
        AddChild(_sound = new()); _sound.PlayTheme("marrow_ford"); UiKit.Sound = id => _sound.Play(id); AddChild(_input = new()); var layer = new CanvasLayer(); AddChild(layer); layer.AddChild(_ui = new()); _ui.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // Text size, captions and difficulty can be set before anything has to be read or fought.
        layer.AddChild(_settings = new() { Input = _input, Options = Options, Book = null!, Only = "Settings" }); _settings.Shown += (on, _) => { _ui.Visible = !on; if (!on) Build(); };
        layer.AddChild(_veil = new() { Color = UiKit.Indigo, MouseFilter = Control.MouseFilterEnum.Ignore }); _veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); Input.MouseMode = Input.MouseModeEnum.Visible;
        Options.Changed += Option; Options.Announce();
    }
    public override void _ExitTree() { Options.Changed -= Option; UiKit.Sound = null; }
    void Option(string key, float v)
    {
        switch (key) { case "volume": Sounds.Level("Master", v); break; case "music": Sounds.Level("Music", v); break; case "effects": Sounds.Level("Sfx", v); Sounds.Level("Ambience", v); break; case "text": UiKit.Scale = v; break; case "calm": UiKit.Calm = v > .5f; break; case "full": Sounds.Window(v > .5f); break; }
    }

    void Build()
    {
        foreach (var c in _ui.GetChildren()) { _ui.RemoveChild(c); c.QueueFree(); } var size = _builtFor = _ui.Size; _ui.AddChild(UiKit.Title("Choose who you are", 56, true).At(44, 36)); Card.Quiet = true;
        float wide = (size.X - 88 - 3 * 18) / 4, tall = 156 * MathF.Max(1, UiKit.Scale);
        for (int i = 0; i < 4; i++)
        {
            int n = i; var (kind, icon, about) = Choices[i]; var c = _cards[i] = new Card(new(wide, tall), UiKit.Indigo, 20, 20); c.At(44 + i * (wide + 18), size.Y - 40 - tall); c.Size = new(wide, tall);
            var words = UiKit.Column(4); var row = UiKit.Row(14); row.AddChild(UiKit.Icon(icon, 48)); row.AddChild(UiKit.Say(kind.ToString(), 32)); words.AddChild(row); words.AddChild(UiKit.Say(!_able[i] ? about + ". Not ready to play yet" : Saved.TryGetValue(kind, out int level) ? $"Level {level}. Carry on where you left off" : about, 24, null, true, true)); if (!_able[i]) words.Modulate = new(1, 1, 1, .72f); c.Body.AddChild(words); c.Chosen += () => Stand(n); c.Pressed += Pick; _ui.AddChild(c);
        }
        _ui.AddChild(_prompts = new()); _prompts.Asked += a => { if (a == Act.Other) _settings.Open("Settings"); else Pick(); }; _ui.AddChild(_note = UiKit.Title("", 28, true)); _cards[_at].GrabFocus(); Stand(_at); Card.Quiet = false;
    }
    void Stand(int n)
    {
        if (_at != n && !UiKit.Calm) _heroes[n].Animator!.PlayAction(Cheers[n]); _at = n; for (int i = 0; i < 4; i++) _tops[i].MaterialOverride = i == n ? _gold : _stone;
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (_settings.Visible || _leaving >= 0 || !e.IsPressed() || e.IsEcho()) return;
        if (e is InputEventJoypadButton { ButtonIndex: JoyButton.Y or JoyButton.Start } or InputEventKey { PhysicalKeycode: Key.R or Key.Escape }) { GetViewport().SetInputAsHandled(); _settings.Open("Settings"); }
    }
    /// <summary>Shows a class as chosen, for pictures.</summary>
    public void Choose(int n) => _cards[n].GrabFocus();
    void Pick()
    {
        if (_leaving >= 0) return; if (!_able[_at]) { _note.Text = $"The {Choices[_at].Kind} is not ready to play yet"; _noteLeft = 2.5f; UiKit.Sound?.Invoke("ui.back"); return; }
        UiKit.Sound?.Invoke("ui.level_up"); _heroes[_at].Animator!.PlayAction("cheer"); _leaving = 0;
    }
    public override void _Process(double step)
    {
        float d = (float)step; _land.Follow(new(Spot.X, 0, Spot.Y)); if (_ui.Size != _builtFor && !_settings.Visible) Build(); if (_prompts is null) return; _prompts.Show(_input.UsingPad, (Act.Accept, Saved.ContainsKey(Choices[_at].Kind) ? "Carry on" : "Begin"), (Act.Other, "Settings")); _prompts.Position = new(_ui.Size.X - 44 - _prompts.Size.X, 34);
        _noteLeft -= d; _note.Visible = _noteLeft > 0; _note.ResetSize(); _note.Position = new((_ui.Size.X - _note.Size.X) / 2, _cards[0].Position.Y - 60);
        float veil = _veil.Color.A; if (_leaving >= 0) { _leaving += d; veil = Mathf.Clamp((_leaving - .9f) * 3, 0, 1); if (_leaving > 1.35f) { Picked?.Invoke(Choices[_at].Kind); return; } } else if (Ready0) veil = Mathf.MoveToward(veil, 0, d * 2.5f); _veil.Color = new(UiKit.Indigo, veil);
    }
}

/// <summary>Loudness and window choices, shared by the start screen and the game.</summary>
public static class Sounds
{
    static readonly System.Collections.Generic.Dictionary<string, float> Own = [];
    /// <summary>Sets a bus as a share of the level it was mixed at.</summary>
    public static void Level(string bus, float share)
    {
        int i = AudioServer.GetBusIndex(bus); if (i < 0) return; if (!Own.TryGetValue(bus, out float own)) Own[bus] = own = AudioServer.GetBusVolumeDb(i); AudioServer.SetBusVolumeDb(i, share <= .01f ? -80 : own + Mathf.LinearToDb(share));
    }
    public static void Window(bool full)
    {
        if (DisplayServer.GetName() == "headless") return; var want = full ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed; var now = DisplayServer.WindowGetMode(); if (now != want && !(want == DisplayServer.WindowMode.Windowed && now == DisplayServer.WindowMode.Maximized)) DisplayServer.WindowSetMode(want);
    }
}
