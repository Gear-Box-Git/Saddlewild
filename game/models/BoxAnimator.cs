using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Saddlewild.Game.Models;

/// <summary>Plays clips on a <see cref="BoxModel"/>: one for how it moves, and one action over the top. Makes no garbage per frame.</summary>
public sealed class BoxAnimator
{
    struct Pose(int n)
    {
        public readonly Quaternion[] Rot = new Quaternion[n];
        public readonly Vector3[] Pos = new Vector3[n], Scale = new Vector3[n];
        public readonly void CopyTo(in Pose o) { Rot.CopyTo(o.Rot, 0); Pos.CopyTo(o.Pos, 0); Scale.CopyTo(o.Scale, 0); }
    }

    readonly BoxModel _model;
    readonly Skeleton3D _skeleton;
    readonly AnimData _data;
    readonly int _bones;
    readonly Vector3[] _rest, _restScale;
    readonly bool[] _upper;
    readonly int[] _drag, _lids;
    readonly int _chest, _head, _root;
    readonly Pose _base, _baseFrom, _act, _actFrom, _out;

    AnimData.Clip _move, _action = null!;
    float _moveTime, _moveRate = 1, _moveSpeed, _moveFade = 1, _moveFadeTime;
    float _actTime, _actWeight, _actFade = 1, _actFadeTime, _lower, _blinkIn = 2;
    float _windup, _active, _recovery;
    bool _acting;
    uint _rand;

    internal BoxAnimator(BoxModel model, AnimData data)
    {
        (_model, _data, _skeleton) = (model, data, model.Skeleton!);
        var bones = model.Data.Bones;
        _bones = bones.Length;
        _rest = [.. bones.Select(b => b.Parent >= 0 ? b.Pivot - bones[b.Parent].Pivot : b.Pivot)];
        _restScale = [.. bones.Select(b => b.Scale)];
        _upper = new bool[_bones];
        for (int i = 0; i < _bones; i++) _upper[i] = Array.IndexOf(model.Data.Upper, bones[i].Name) >= 0 || (bones[i].Parent >= 0 && _upper[bones[i].Parent]);
        int Find(string name) => Array.FindIndex(bones, b => b.Name == name);
        (_chest, _head, _root) = (Find("chest"), Find("head"), Find("body"));
        _drag = [.. model.Data.Drag.Select(Find)];
        _lids = model.Data.Blink is { } lid ? [.. Enumerable.Range(0, _bones).Where(i => bones[i].Name.StartsWith(lid, StringComparison.Ordinal))] : [];
        (_base, _baseFrom, _act, _actFrom, _out) = (new(_bones), new(_bones), new(_bones), new(_bones), new(_bones));
        _move = data.Clips.TryGetValue("idle", out var idle) ? idle : data.Clips.Values.First();
        _rand = (uint)model.GetInstanceId() | 1;
        if (_move.Name == "idle") _moveTime = Random() * _move.Length;    // so a pack does not breathe as one
        foreach (var pose in (ReadOnlySpan<Pose>)[_base, _baseFrom, _act, _actFrom, _out]) Sample(_move, _moveTime, pose);   // never blend from an unset pose
    }

    /// <summary>Footfalls, swings, strikes and calls, named in the clip: "step", "swing", "hit", "whistle"...</summary>
    public event Action<string>? Cue;
    /// <summary>A foot touches down; gives the point on the sole in world space. Raised as well as the "step" cue.</summary>
    public event Action<Vector3>? Footfall;
    /// <summary>0 freezes the pose for hit-stop; 1 is normal.</summary>
    public float TimeScale { get; set; } = 1;
    /// <summary>In the saddle every action stays above the hips.</summary>
    public bool Mounted { get; set; }
    public string Locomotion => _move.Name;
    /// <summary>The action playing now, or null.</summary>
    public string? Action => _acting ? _action.Name : null;
    public IEnumerable<string> Clips => _data.Clips.Keys;
    public bool Has(string clip) => _data.Clips.ContainsKey(clip);
    /// <summary>The clip's own timings in seconds, for a preview or a default.</summary>
    public (float Windup, float Active, float Recovery) Timing(string clip) { var c = _data.Clips[clip]; return (c.Active, c.Recover - c.Active, c.Length - c.Recover); }

    float _aimYaw, _aimPitch, _roll, _pitch, _turn, _turnNow, _rollNow, _pitchNow;
    /// <summary>Turns the chest and head towards a target, in radians from straight ahead.</summary>
    public void SetAim(float yaw, float pitch) => (_aimYaw, _aimPitch) = (Mathf.Clamp(yaw, -1.9f, 1.9f), Mathf.Clamp(pitch, -1.1f, 1.1f));
    /// <summary>Tilts the whole body about its feet, in radians: roll is positive to the left, pitch is positive nose up, for turns and slopes.
    /// turnRate is yaw in radians a second, which the tail trails.</summary>
    public void SetLean(float roll, float pitch = 0, float turnRate = 0) => (_roll, _pitch, _turn) = (roll, pitch, turnRate);

    /// <summary>Call every frame or on change. Clips with a stride are paced so planted feet hold still at this speed. A speed below zero plays the steps backwards.</summary>
    public void SetLocomotion(string clip, float speed = 0, float fade = .12f)
    {
        var c = _data.Clips[clip];
        if (c != _move)
        {
            _base.CopyTo(_baseFrom);
            // Between gaits, carry on from the same foot.
            _moveTime = _move.Stride > 0 && c.Stride > 0 ? _moveTime / _move.Length * c.Length : 0;
            (_move, _moveFade, _moveFadeTime) = (c, fade > 0 ? 0 : 1, fade);
        }
        _moveSpeed = speed;
        _moveRate = c.Stride > 0 ? speed * c.Length / c.Stride : 1;
    }

    /// <summary>Starts an action. Give the simulation's three phase lengths and the clip is stretched to match, so what you see is what hits.
    /// Leave them out to use the clip's own. Looping clips run until <see cref="StopAction"/>.</summary>
    public void PlayAction(string clip, float windup = -1, float active = -1, float recovery = -1, float fade = .06f)
    {
        var c = _data.Clips[clip];
        if (_actWeight > 0) { _act.CopyTo(_actFrom); (_actFade, _actFadeTime) = (fade > 0 ? 0 : 1, fade); }
        else (_actFade, _lower) = (1, LowerTarget(c));
        if (fade <= 0) _actWeight = 1;
        (_action, _actTime, _acting) = (c, 0, true);
        (_fadeIn, _windup, _active, _recovery) = (fade, windup, active, recovery);
        foreach (var p in _model.Props) if (p.Animator is { } a && a.Has(clip)) a.PlayAction(clip, windup, active, recovery, 0);
    }
    float _fadeIn = .06f;

    public void StopAction()
    {
        _acting = false;
        foreach (var p in _model.Props) p.Animator?.StopAction();
    }

    public void Advance(float delta)
    {
        float dt = delta * TimeScale;
        float before = _moveTime;
        _moveTime += dt * _moveRate;
        if (_actWeight < .5f || _lower < .5f) Fire(_move, before, _moveTime);
        _moveTime = _move.Loop ? Wrap(_moveTime, _move.Length) : Math.Min(_moveTime, _move.Length);
        Sample(_move, _moveTime, _base);
        if (_moveFade < 1)
        {
            _moveFade = Math.Min(1, _moveFade + dt / _moveFadeTime);
            Blend(_baseFrom, _base, Smooth(_moveFade), _base);
        }
        _base.CopyTo(_out);

        if (_acting)
        {
            before = _actTime;
            _actTime += dt * ActionRate();
            Fire(_action, before, _actTime);
            if (_action.Loop) _actTime = Wrap(_actTime, _action.Length);
            else if (_actTime >= _action.Length) { _actTime = _action.Length; _acting = false; }
        }
        _actWeight = Mathf.MoveToward(_actWeight, _acting ? 1 : 0, dt / (_acting ? Math.Max(_fadeIn, .001f) : .14f));
        if (_actWeight > 0)
        {
            Sample(_action, _actTime, _act);
            if (_actFade < 1)
            {
                _actFade = Math.Min(1, _actFade + dt / _actFadeTime);
                Blend(_actFrom, _act, Smooth(_actFade), _act);
            }
            _lower = Mathf.MoveToward(_lower, LowerTarget(_action), dt / .12f);
            float w = Smooth(_actWeight);
            for (int i = 0; i < _bones; i++) BlendBone(_out, _act, _upper[i] ? w : w * _lower, _out, i);
        }
        Extras(dt);
        for (int i = 0; i < _bones; i++)
        {
            _skeleton.SetBonePosePosition(i, _rest[i] + _out.Pos[i]);
            _skeleton.SetBonePoseRotation(i, _out.Rot[i]);
            _skeleton.SetBonePoseScale(i, _out.Scale[i]);
        }
        for (int i = 0; i < _stepped; i++)
        {
            var ankle = _model.Data.Bones[_steps[i]].Pivot;
            Footfall?.Invoke(_skeleton.GlobalTransform * (_skeleton.GetBoneGlobalPose(_steps[i]) * new Vector3(0, -ankle.Y, 0)));
        }
        _stepped = 0;
    }

    /// <summary>Poses the movement clip at a fraction of its length, for previews and portraits.</summary>
    public void Seek(float fraction) { _moveTime = fraction * _move.Length * .9999f; _blinkIn = 9; Advance(0); }
    /// <summary>Poses the current action at a fraction of its length and holds it there.</summary>
    public void SeekAction(float fraction) { _actTime = fraction * _action.Length * .9999f; _actWeight = _actFade = 1; _blinkIn = 9; Advance(0); }

    float LowerTarget(AnimData.Clip c) => Mounted || c.Mask == Mask.Upper || (c.Mask == Mask.Auto && MathF.Abs(_moveSpeed) > .4f) ? 0 : 1;

    /// <summary>Clip seconds per real second in the current phase.</summary>
    float ActionRate()
    {
        var c = _action;
        if (c.Active < 0) return _windup > 0 && !c.Loop ? c.Length / (_windup + Math.Max(0, _active) + Math.Max(0, _recovery)) : 1;
        if (_actTime < c.Active) return _windup > 0 ? c.Active / _windup : 1;
        if (_actTime < c.Recover) return _active > 0 ? (c.Recover - c.Active) / _active : 1;
        return _recovery > 0 ? (c.Length - c.Recover) / _recovery : 1;
    }

    void Extras(float dt)
    {
        float k = 1 - MathF.Exp(-10 * dt);
        _rollNow += (_roll - _rollNow) * k;
        _pitchNow += (_pitch - _pitchNow) * k;
        _turnNow += (_turn - _turnNow) * k * .6f;
        if (_root >= 0 && (MathF.Abs(_rollNow) > .0005f || MathF.Abs(_pitchNow) > .0005f))
        {
            var tilt = new Quaternion(Vector3.Back, _rollNow) * new Quaternion(Vector3.Right, _pitchNow);
            _out.Pos[_root] = tilt * (_rest[_root] + _out.Pos[_root]) - _rest[_root];
            _out.Rot[_root] = tilt * _out.Rot[_root];
        }
        if (_drag.Length > 0 && MathF.Abs(_turnNow) > .001f)
        {
            var swing = new Quaternion(Vector3.Up, Mathf.Clamp(-_turnNow * .16f, -.45f, .45f));
            foreach (int i in _drag) _out.Rot[i] = swing * _out.Rot[i];
        }
        if (_aimYaw != 0 || _aimPitch != 0)
        {
            if (_chest >= 0) _out.Rot[_chest] = Turn(.7f) * _out.Rot[_chest];
            if (_head >= 0) _out.Rot[_head] = Turn(_chest >= 0 ? .3f : .6f) * _out.Rot[_head];
        }
        _blinkIn -= dt;
        if (_blinkIn < -.12f) _blinkIn = 1.6f + 3.4f * Random();
        if (_blinkIn < 0) foreach (int i in _lids) _out.Scale[i] = Vector3.One;
    }
    Quaternion Turn(float part) => new Quaternion(Vector3.Up, _aimYaw * part) * new Quaternion(Vector3.Right, _aimPitch * part);

    readonly int[] _steps = new int[8];
    int _stepped;

    void Fire(AnimData.Clip c, float from, float to)
    {
        if (to < from) (from, to) = (to, from); if (to == from) return;          // walking backwards down a cliff
        foreach (var (t, name, foot) in c.Events)
        {
            // A loop is checked a whole length ahead, so an event at the seam fires once.
            if ((t > from && t <= to) || (from == 0 && t == 0) || (c.Loop && (t + c.Length > from && t + c.Length <= to || t - c.Length > from && t - c.Length <= to)))
            {
                if (foot >= 0 && _stepped < _steps.Length) _steps[_stepped++] = foot;
                Cue?.Invoke(name);
            }
        }
    }

    void Sample(AnimData.Clip c, float t, in Pose into)
    {
        Array.Fill(into.Rot, Quaternion.Identity);
        Array.Clear(into.Pos);
        _restScale.CopyTo(into.Scale, 0);
        foreach (var track in c.Tracks)
        {
            var v = track.At(t);
            if (track.Part == 'r') into.Rot[track.Bone] = Quaternion.FromEuler(v).Normalized();
            else if (track.Part == 'p') into.Pos[track.Bone] = v * _model.Data.Unit;
            else into.Scale[track.Bone] = v;
        }
    }

    void Blend(in Pose a, in Pose b, float w, in Pose into) { for (int i = 0; i < _bones; i++) BlendBone(a, b, w, into, i); }
    static void BlendBone(in Pose a, in Pose b, float w, in Pose into, int i)
    {
        if (w <= 0 || w >= 1) { var s = w <= 0 ? a : b; (into.Rot[i], into.Pos[i], into.Scale[i]) = (s.Rot[i], s.Pos[i], s.Scale[i]); return; }
        into.Rot[i] = a.Rot[i].Slerp(b.Rot[i], w).Normalized();     // Godot rejects even slight drift
        into.Pos[i] = a.Pos[i].Lerp(b.Pos[i], w);
        into.Scale[i] = a.Scale[i].Lerp(b.Scale[i], w);
    }

    static float Smooth(float u) => u * u * (3 - 2 * u);
    static float Wrap(float t, float length) => t - MathF.Floor(t / length) * length;
    float Random() { _rand ^= _rand << 13; _rand ^= _rand >> 17; _rand ^= _rand << 5; return (_rand & 0xffffff) / 16777216f; }
}

public enum Mask : byte { Auto, Full, Upper }

/// <summary>One animation file. Clips are shared by every model on the same rig.</summary>
public sealed class AnimData
{
    public sealed class Track
    {
        public required int Bone { get; init; }
        public required char Part { get; init; }
        public required float[] Times { get; init; }
        public required char[] Eases { get; init; }
        public required Vector3[] Values { get; init; }

        public Vector3 At(float t)
        {
            int last = Times.Length - 1;
            if (last == 0 || t <= Times[0]) return Values[0];
            if (t >= Times[last]) return Values[last];
            int lo = 0, hi = last;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (Times[mid] <= t) lo = mid; else hi = mid; }
            return Values[lo].Lerp(Values[hi], Ease(Eases[hi], (t - Times[lo]) / (Times[hi] - Times[lo])));
        }

        static float Ease(char kind, float u)
        {
            switch (kind)
            {
                case 'l': return u;
                case 'i': return u * u;
                case 'o': return 1 - (1 - u) * (1 - u);
                case 'e': float v = u - 1; return 1 + 2.9f * v * v * v + 1.9f * v * v;
                default: return u * u * (3 - 2 * u);
            }
        }
    }

    public sealed class Clip
    {
        public required string Name { get; init; }
        public required float Length { get; init; }
        public required bool Loop { get; init; }
        public required Mask Mask { get; init; }
        /// <summary>Metres covered by one loop; 0 when the clip does not travel.</summary>
        public required float Stride { get; init; }
        /// <summary>End of the wind-up and end of the strike, in clip seconds; -1 when the clip has no phases.</summary>
        public required float Active { get; init; }
        public required float Recover { get; init; }
        public required (float Time, string Name, int Foot)[] Events { get; init; }
        public required Track[] Tracks { get; init; }
    }

    static readonly Dictionary<string, AnimData?> Loaded = [];
    public required IReadOnlyDictionary<string, Clip> Clips { get; init; }

    public static AnimData? Load(string rig)
    {
        if (Loaded.TryGetValue(rig, out var done)) return done;
        if (ModelData.ReadText($"res://models/{rig}.anim.json") is not { } text) return Loaded[rig] = null;
        using var doc = JsonDocument.Parse(text);
        var r = doc.RootElement;
        if (r.GetProperty("format").GetInt32() != 1) throw new InvalidOperationException($"{rig}: unknown animation format");
        var bones = r.GetProperty("bones").EnumerateArray().Select(b => b.GetString()!).ToList();
        return Loaded[rig] = new AnimData { Clips = r.GetProperty("clips").EnumerateObject().ToDictionary(c => c.Name, c => Read(c.Name, c.Value, bones)) };
    }

    static Clip Read(string name, JsonElement c, List<string> bones)
    {
        float Get(string key, float missing) => c.TryGetProperty(key, out var v) ? v.GetSingle() : missing;
        var tracks = new List<Track>();
        foreach (var bone in c.GetProperty("tracks").EnumerateObject())
            foreach (var part in bone.Value.EnumerateObject())
            {
                var keys = part.Value.EnumerateArray().ToArray();
                char p = part.Name[0];
                tracks.Add(new Track
                {
                    Bone = bones.IndexOf(bone.Name), Part = p,
                    Times = [.. keys.Select(k => k[0].GetSingle())],
                    Eases = [.. keys.Select(k => k[1].GetString()![0])],
                    Values = [.. keys.Select(k => ModelData.Vec(k, 2) * (p == 'r' ? Mathf.Pi / 180 : 1))],
                });
            }
        return new Clip
        {
            Name = name, Length = c.GetProperty("length").GetSingle(), Loop = c.GetProperty("loop").GetBoolean(),
            Mask = Enum.Parse<Mask>(c.GetProperty("mask").GetString()!, true),
            Stride = Get("stride", 0), Active = Get("active", -1), Recover = Get("recover", -1),
            Events = [.. c.GetProperty("events").EnumerateArray().Select(e => (e[0].GetSingle(), e[1].GetString()!, e.GetArrayLength() > 2 ? bones.IndexOf(e[2].GetString()!) : -1))],
            Tracks = [.. tracks],
        };
    }
}
