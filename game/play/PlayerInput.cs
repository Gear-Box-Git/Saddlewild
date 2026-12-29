using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game.Play;

/// <summary>Maps pad, keyboard and mouse to the simulation's buttons. Every binding can be replaced from user://controls.json.</summary>
public sealed partial class PlayerInput : Node
{
    public sealed record Binding(Buttons Button, string Name, JoyButton Pad, JoyAxis Trigger, string Keys);
    static Binding Pad(Buttons b, string name, JoyButton pad, string keys) => new(b, name, pad, JoyAxis.Invalid, keys);

    public static readonly Binding[] Defaults =
    [
        Pad(Buttons.Jump, "Jump", JoyButton.A, "Space"), Pad(Buttons.Attack, "Attack", JoyButton.X, "Mouse1"),
        Pad(Buttons.Skill1, "Defence skill", JoyButton.Y, "Mouse2"), Pad(Buttons.Skill2, "Second skill / Leap off", JoyButton.B, "Q"),
        Pad(Buttons.Skill3, "Third skill", JoyButton.RightShoulder, "E"), new(Buttons.Skill4, "Fourth skill", JoyButton.Invalid, JoyAxis.TriggerRight, "R"),
        Pad(Buttons.Dodge, "Dodge / Charge", JoyButton.LeftShoulder, "Shift"), new(Buttons.AltSkill, "Second skill while riding", JoyButton.Invalid, JoyAxis.TriggerLeft, "F"),
        Pad(Buttons.Whistle, "Whistle / Step off", JoyButton.DpadUp, "V"), Pad(Buttons.SwapPrev, "Last mount", JoyButton.DpadLeft, "Z"), Pad(Buttons.SwapNext, "Next mount", JoyButton.DpadRight, "X"),
        Pad(Buttons.Interact, "Interact", JoyButton.DpadDown, "G"), Pad(Buttons.Potion, "Potion", JoyButton.Invalid, "1"), Pad(Buttons.Walk, "Walk", JoyButton.LeftStick, "Ctrl"),
    ];

    readonly Dictionary<Buttons, string> _keys = Defaults.ToDictionary(d => d.Button, d => d.Keys);
    Buttons _latched; float _downHeld; bool _downUsed;
    Vector2 _look;
    public bool UsingPad { get; private set; }
    public float MouseSpeed { get; set; } = 1; public float StickSpeed { get; set; } = 1; public bool InvertLook { get; set; }
    /// <summary>False while a menu is open.</summary>
    public bool Active { get; set; } = true;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        const string path = "user://controls.json";
        if (!FileAccess.FileExists(path)) return;
        try
        {
            foreach (var (name, key) in JsonSerializer.Deserialize<Dictionary<string, string>>(FileAccess.GetFileAsString(path)) ?? [])
                if (Enum.TryParse<Buttons>(name, out var b) && _keys.ContainsKey(b)) _keys[b] = key;
        }
        catch (JsonException e) { GD.PushWarning($"controls.json was not readable, using the usual controls: {e.Message}"); }
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.4f or < -0.4f }) UsingPad = true;
        else if (e is InputEventKey or InputEventMouseButton || e is InputEventMouseMotion { Relative: var r } && r.Length() > 3) UsingPad = false;
        if (!Active) return;
        if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured) _look += m.Relative * 0.0024f * MouseSpeed;
        // Latch presses, so a tap between two ticks is never lost.
        if (!e.IsPressed() || e.IsEcho()) return;
        foreach (var d in Defaults)
            if (e is InputEventJoypadButton j && j.ButtonIndex == d.Pad && d.Pad != JoyButton.Invalid || e is InputEventKey k && KeyIs(k, _keys[d.Button]) || e is InputEventMouseButton mb && _keys[d.Button] == "Mouse" + (int)mb.ButtonIndex)
                if (d.Button != Buttons.Interact || e is not InputEventJoypadButton) _latched |= d.Button;
    }

    static bool KeyIs(InputEventKey e, string name) => OS.GetKeycodeString(e.PhysicalKeycode) == name;
    static bool Down(string key) => key.StartsWith("Mouse", StringComparison.Ordinal) ? Input.IsMouseButtonPressed((MouseButton)int.Parse(key[5..])) : Input.IsPhysicalKeyPressed(OS.FindKeycodeFromString(key));

    public Buttons Held()
    {
        if (!Active) { _latched = 0; return 0; }
        var b = _latched; _latched = 0;
        foreach (var d in Defaults)
        {
            bool on = Down(_keys[d.Button]) || d.Pad != JoyButton.Invalid && d.Button != Buttons.Interact && Input.IsJoyButtonPressed(0, d.Pad) || d.Trigger != JoyAxis.Invalid && Input.GetJoyAxis(0, d.Trigger) > 0.4f;
            if (on) b |= d.Button;
        }
        // D-pad down: a tap interacts, a hold drinks.
        if (Input.IsJoyButtonPressed(0, JoyButton.DpadDown)) { _downHeld += SimConst.Dt; if (_downHeld > 0.35f && !_downUsed) { b |= Buttons.Potion; _downUsed = true; } }
        else { if (_downHeld > 0 && !_downUsed) b |= Buttons.Interact; _downHeld = 0; _downUsed = false; }
        return b;
    }

    /// <summary>Stick or WASD, x right and y back, at most length one.</summary>
    public Vector2 Move()
    {
        if (!Active) return Vector2.Zero;
        var stick = Dead(new(Input.GetJoyAxis(0, JoyAxis.LeftX), Input.GetJoyAxis(0, JoyAxis.LeftY)), 0.18f);
        static float K(Key a, Key b) => (Input.IsPhysicalKeyPressed(a) || Input.IsPhysicalKeyPressed(b)) ? 1 : 0;
        var keys = new Vector2(K(Key.D, Key.Right) - K(Key.A, Key.Left), K(Key.S, Key.Down) - K(Key.W, Key.Up));
        return (stick + keys).LimitLength(1);
    }
    static Vector2 Dead(Vector2 v, float dead) { float l = v.Length(); return l < dead ? Vector2.Zero : v / l * Mathf.Min(1, (l - dead) / (0.95f - dead)); }

    /// <summary>Camera turn for this frame, in radians.</summary>
    public Vector2 Look(float delta)
    {
        var look = _look; _look = Vector2.Zero; if (!Active) return Vector2.Zero;
        var s = Dead(new(Input.GetJoyAxis(0, JoyAxis.RightX), Input.GetJoyAxis(0, JoyAxis.RightY)), 0.14f); s *= s.Length();
        look += new Vector2(s.X * 3.4f, s.Y * 2.3f) * delta * StickSpeed; if (InvertLook) look.Y = -look.Y; return look;
    }

    public string Label(Buttons b)
    {
        if (!UsingPad) return _keys[b] switch { "Mouse1" => "LMB", "Mouse2" => "RMB", "Mouse3" => "MMB", var k => k };
        return b switch { Buttons.Jump => "A", Buttons.Attack => "X", Buttons.Skill1 => "Y", Buttons.Skill2 => "B", Buttons.Skill3 => "RB", Buttons.Skill4 => "RT", Buttons.Dodge => "LB", Buttons.AltSkill => "LT", Buttons.Whistle => "UP", Buttons.Potion => "DOWN", _ => "?" };
    }
}
