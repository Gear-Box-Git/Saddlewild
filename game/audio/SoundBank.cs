using Godot;
using System;
using System.Collections.Generic;

namespace Saddlewild.Game.Audio;

/// <summary>Plays every sound in res://audio/manifest.json by id. Add one to the scene tree (an autoload works) and call it from
/// whatever turns simulation events into effects. It knows nothing about the simulation. See tools/audio/README.md for the ids.</summary>
public partial class SoundBank : Node
{
    private sealed class Entry
    {
        public string Id = "";
        public AudioStream[] Takes = [];
        public StringName Bus = "Sfx";
        public float Jitter, Range, Tell;
        public bool Loop;
        public string Caption = "";
        public int Last = -1;
        public ulong LastPlayedMs;
    }

    /// <summary>A running loop. Set Volume (0..1) and Pitch at any time, for example from riding speed.</summary>
    public sealed class LoopHandle
    {
        internal Node Player = null!;
        internal float Gain, Target = 1f;
        internal bool Stopping, Told;
        internal string Caption = "";
        public float Volume { get => Target; set => Target = Math.Clamp(value, 0f, 1f); }
        public float Pitch { get; set; } = 1f;
    }

    private const int WorldVoices = 32, FlatVoices = 12;
    private const ulong SameSoundGapMs = 25;        // a pack hit on one tick is one loud sound, not eight stacked copies
    private const float Silent = 0.0001f;
    private static readonly string[] LayerOrder = ["bed", "lead", "ride", "fight"];

    private readonly Dictionary<string, Entry> _sounds = [];
    private readonly Dictionary<string, AudioStreamSynchronized> _themes = [];
    private readonly AudioStreamPlayer3D[] _world = new AudioStreamPlayer3D[WorldVoices];
    private readonly AudioStreamPlayer[] _flat = new AudioStreamPlayer[FlatVoices];
    private readonly ulong[] _worldStart = new ulong[WorldVoices], _flatStart = new ulong[FlatVoices];
    private readonly List<LoopHandle> _loops = [];
    private readonly HashSet<string> _reported = [];
    private readonly Random _random = new();        // cosmetic only: never touches the simulation's SimRandom
    private readonly float[] _layerGain = new float[4];
    private readonly Func<int, bool> _worldBusy, _flatBusy;        // kept, so that playing a sound allocates nothing
    private AudioStreamPlayer _music = null!;
    private AudioStreamSynchronized? _theme;
    private float _ride, _fight, _themeGain = 1f;
    private string? _next;

    /// <summary>Raised with text such as "[snapper winds up]". The position is null for sounds that are not in the world.</summary>
    public event Action<string, Vector3?>? Caption;

    public IEnumerable<string> Ids => _sounds.Keys;

    public SoundBank() { _worldBusy = i => _world[i].Playing; _flatBusy = i => _flat[i].Playing; }

    public override void _ExitTree()
    {
        _music.Stop(); _music.Stream = null; _theme = null;
        foreach (var p in _world) p.Stop();
        foreach (var p in _flat) p.Stop();
        foreach (var h in _loops) if (IsInstanceValid(h.Player)) h.Player.QueueFree();
        _loops.Clear();
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddBus("Music", -6f); AddBus("Sfx", 0f); AddBus("Ui", 0f); AddBus("Ambience", -3f);
        if (AudioServer.GetBusEffectCount(0) == 0) AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1f });
        for (int i = 0; i < WorldVoices; i++) AddChild(_world[i] = new AudioStreamPlayer3D());
        for (int i = 0; i < FlatVoices; i++) AddChild(_flat[i] = new AudioStreamPlayer());
        AddChild(_music = new AudioStreamPlayer { Bus = "Music" });
        Load();
    }

    private static void AddBus(string name, float db)
    {
        if (AudioServer.GetBusIndex(name) >= 0) return;
        AudioServer.AddBus();
        int i = AudioServer.BusCount - 1;
        AudioServer.SetBusName(i, name); AudioServer.SetBusVolumeDb(i, db); AudioServer.SetBusSend(i, "Master");
    }

    private void Load()
    {
        // Loaded as a resource, not as a file, so it is also found inside an exported .pck.
        var root = GD.Load<Json>("res://audio/manifest.json").Data.AsGodotDictionary();
        foreach (var (key, value) in root["sounds"].AsGodotDictionary())
        {
            var d = value.AsGodotDictionary();
            var files = d["files"].AsStringArray();
            var e = new Entry
            {
                Id = key.AsString(), Bus = d["bus"].AsString(), Jitter = d["jitter"].AsSingle(), Range = d["range"].AsSingle(),
                Tell = d["tell"].AsSingle(), Loop = d["loop"].AsBool(), Caption = d["caption"].AsString(), Takes = new AudioStream[files.Length],
            };
            for (int i = 0; i < files.Length; i++) e.Takes[i] = Stream(files[i], e.Loop);
            _sounds.Add(e.Id, e);
        }
        foreach (var (key, value) in root["music"].AsGodotDictionary())
        {
            var layers = value.AsGodotDictionary()["layers"].AsGodotDictionary();
            var sync = new AudioStreamSynchronized { StreamCount = LayerOrder.Length };
            for (int i = 0; i < LayerOrder.Length; i++) sync.SetSyncStream(i, Stream(layers[LayerOrder[i]].AsString(), true));
            _themes.Add(key.AsString(), sync);
        }
    }

    private static AudioStreamOggVorbis Stream(string file, bool loop)
    {
        var s = GD.Load<AudioStreamOggVorbis>("res://audio/" + file);
        s.Loop = loop;
        return s;
    }

    /// <summary>Plays without a place in the world: interface sounds, or the local player's own.</summary>
    public void Play(string id, float gain = 1f)
    {
        if (Pick(id) is not { } e) return;
        int v = Voice(_flatStart, _flatBusy);
        var p = _flat[v];
        p.Stream = Take(e); p.Bus = e.Bus; p.VolumeDb = Mathf.LinearToDb(Math.Max(gain, Silent)); p.PitchScale = Jittered(e);
        p.Play();
        if (e.Caption != "") Caption?.Invoke(e.Caption, null);
    }

    /// <summary>Plays at a point. For a wind-up, pass its length in seconds: the warning is stretched so it peaks as the blow lands.</summary>
    public void PlayAt(string id, Vector3 at, float gain = 1f, float windup = 0f)
    {
        if (Pick(id) is not { } e) return;
        if (e.Range <= 0f) { Play(id, gain); return; }
        int v = Voice(_worldStart, _worldBusy);
        var p = _world[v];
        p.Stream = Take(e); p.Bus = e.Bus; p.VolumeDb = Mathf.LinearToDb(Math.Max(gain, Silent));
        p.PitchScale = windup > 0f && e.Tell > 0f ? Math.Clamp(e.Tell / windup, 0.5f, 2f) : Jittered(e);
        Shape(p, e);
        p.GlobalPosition = at;
        p.Play();
        if (e.Caption != "" && Heard(at, e.Range)) Caption?.Invoke(e.Caption, at);
    }

    /// <summary>Starts a loop that fades in and follows a node, or plays everywhere if the sound has no range.</summary>
    public LoopHandle? StartLoop(string id, Node3D? follow = null)
    {
        if (!Find(id, out var e)) return null;
        var h = new LoopHandle();
        if (follow is not null && e.Range > 0f)
        {
            var p = new AudioStreamPlayer3D { Stream = Take(e), Bus = e.Bus, VolumeDb = -80f };
            Shape(p, e);
            follow.AddChild(p); p.Play(); h.Player = p;
        }
        else
        {
            var p = new AudioStreamPlayer { Stream = Take(e), Bus = e.Bus, VolumeDb = -80f };
            AddChild(p); p.Play(); h.Player = p;
        }
        h.Caption = e.Caption; _loops.Add(h);
        return h;
    }

    public void StopLoop(LoopHandle? handle) { if (handle is not null) handle.Stopping = true; }

    public bool Has(string id) => _sounds.ContainsKey(id);
    public bool HasTheme(string name) => _themes.ContainsKey(name);

    /// <summary>Fades the present theme out, then starts another.</summary>
    public void FadeTo(string name) => _next = name;

    /// <summary>Starts a region's theme from its first bar. Null stops the music.</summary>
    public void PlayTheme(string? name)
    {
        _next = null; _themeGain = 1f; _music.VolumeDb = 0f;
        _music.Stop();
        _theme = name is null ? null : _themes[name];
        if (_theme is null) return;
        for (int i = 0; i < LayerOrder.Length; i++) { _layerGain[i] = LayerTarget(i); _theme.SetSyncStreamVolume(i, Mathf.LinearToDb(Math.Max(_layerGain[i], Silent))); }
        _music.Stream = _theme;
        _music.Play();
    }

    /// <summary>Lets the music sink away for this many seconds, then brings it back softly.</summary>
    public void Hush(float seconds) => _hush = seconds;
    private float _hush, _hushed = 1f;

    /// <summary>How hard the rider is going and how dangerous things are, each 0..1. Call as often as you like; changes are smoothed.</summary>
    public void SetMusic(float ride, float fight) { _ride = Math.Clamp(ride, 0f, 1f); _fight = Math.Clamp(fight, 0f, 1f); }

    private float LayerTarget(int layer) => layer switch { 0 => 1f, 1 => 1f - 0.45f * _fight, 2 => _ride, _ => _fight };

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (_next is not null)
        {
            _themeGain -= dt / 0.7f;
            if (_themeGain <= 0f) PlayTheme(_next); else _music.VolumeDb = Mathf.LinearToDb(_themeGain);
        }
        else if (_hush > 0f || _hushed < 1f)
        {
            _hush -= dt; _hushed = Mathf.MoveToward(_hushed, _hush > 0f ? 0f : 1f, dt / (_hush > 0f ? 0.5f : 4f));
            _music.VolumeDb = Mathf.LinearToDb(Math.Max(_hushed, Silent));
        }
        if (_theme is not null)
            for (int i = 0; i < LayerOrder.Length; i++)
            {
                float target = LayerTarget(i);
                if (_layerGain[i] == target) continue;
                _layerGain[i] = Mathf.MoveToward(_layerGain[i], target, dt / (target > _layerGain[i] ? 0.8f : 2.5f));   // in quickly, out gently
                _theme.SetSyncStreamVolume(i, Mathf.LinearToDb(Math.Max(_layerGain[i], Silent)));
            }
        for (int i = _loops.Count - 1; i >= 0; i--)
        {
            var h = _loops[i];
            if (!IsInstanceValid(h.Player)) { _loops.RemoveAt(i); continue; }       // the node it followed is gone
            h.Gain = Mathf.MoveToward(h.Gain, h.Stopping ? 0f : h.Target, dt / 0.25f);
            // A loop is told of when it can first be heard, not when it is made ready.
            if (h.Gain > .2f && !h.Told) { h.Told = true; if (h.Caption != "") Caption?.Invoke(h.Caption, h.Player is Node3D at ? at.GlobalPosition : null); } else if (h.Gain < .04f) h.Told = false;
            if (h.Stopping && h.Gain <= 0f) { h.Player.QueueFree(); _loops.RemoveAt(i); continue; }
            float db = Mathf.LinearToDb(Math.Max(h.Gain, Silent)), pitch = Math.Clamp(h.Pitch, 0.25f, 4f);
            if (h.Player is AudioStreamPlayer3D w) { w.VolumeDb = db; w.PitchScale = pitch; }
            else if (h.Player is AudioStreamPlayer f) { f.VolumeDb = db; f.PitchScale = pitch; }
        }
    }

    private static void Shape(AudioStreamPlayer3D p, Entry e) { p.MaxDistance = e.Range; p.UnitSize = Math.Max(4f, e.Range * 0.2f); }

    private bool Heard(Vector3 at, float range) => GetViewport().GetCamera3D() is { } c && c.GlobalPosition.DistanceSquaredTo(at) <= range * range;

    private bool Find(string id, out Entry e)
    {
        if (_sounds.TryGetValue(id, out e!)) return true;
        if (_reported.Add(id)) GD.PushWarning($"No sound called '{id}'");
        return false;
    }

    private Entry? Pick(string id)
    {
        if (!Find(id, out var e)) return null;
        ulong now = Time.GetTicksMsec();
        if (e.LastPlayedMs != 0 && now - e.LastPlayedMs < SameSoundGapMs) return null;
        e.LastPlayedMs = now;
        return e;
    }

    /// <summary>A random take, never the same one twice running.</summary>
    private AudioStream Take(Entry e)
    {
        int count = e.Takes.Length;
        int i = count == 1 ? 0 : e.Last < 0 ? _random.Next(count) : (e.Last + 1 + _random.Next(count - 1)) % count;
        e.Last = i;
        return e.Takes[i];
    }

    private float Jittered(Entry e) => 1f + e.Jitter * (2f * _random.NextSingle() - 1f);

    /// <summary>A free voice, or the one that has been playing longest.</summary>
    private static int Voice(ulong[] started, Func<int, bool> playing)
    {
        int best = 0;
        for (int i = 0; i < started.Length; i++)
        {
            if (!playing(i)) { best = i; break; }
            if (started[i] < started[best]) best = i;
        }
        started[best] = Time.GetTicksUsec();
        return best;
    }
}
