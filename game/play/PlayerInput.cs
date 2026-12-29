using System;
using Godot;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game.Play;

/// <summary>Maps pad, keyboard and mouse to the simulation's buttons. What does what is in user://controls.json, changed in the settings.</summary>
public sealed partial class PlayerInput : Node
{
    const string Path = "user://controls.json";
    /// <summary>Who does what. Change it through <see cref="ControlMap.Bind"/>, then call <see cref="Save"/>.</summary>
    public ControlMap Map { get; } = new();
    Buttons _latched; float _downHeld; bool _downUsed;
    Vector2 _look;
    public bool UsingPad { get; private set; }
    public float MouseSpeed { get; set; } = 1; public float StickSpeed { get; set; } = 1; public bool InvertLook { get; set; } public bool SwapSticks { get; set; }
    /// <summary>False while a menu is open.</summary>
    public bool Active { get; set; } = true;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (FileAccess.FileExists(Path) && !Map.Read(FileAccess.GetFileAsString(Path))) GD.PushWarning("controls.json was not readable, using the usual controls");
    }
    public void Save() { using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Write); if (f is null) GD.PushWarning($"Could not save the controls: {FileAccess.GetOpenError()}"); else f.StoreString(Map.ToJson()); }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.4f or < -0.4f }) UsingPad = true;
        else if (e is InputEventKey or InputEventMouseButton || e is InputEventMouseMotion { Relative: var r } && r.Length() > 3) UsingPad = false;
        if (!Active) return;
        if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured) _look += m.Relative * 0.0024f * MouseSpeed;
        // Latch presses, so a tap between two ticks is never lost.
        if (!e.IsPressed() || e.IsEcho()) return;
        string code = CodeOf(e, out bool pad); if (code == "") return;
        foreach (var c in ControlMap.All) if (c.Button != 0 && Map.Code(c.Id, pad) == code && !(pad && Map.TapAndHold && c.Button is Buttons.Interact or Buttons.Potion)) _latched |= c.Button;
    }

    static readonly (string Code, JoyButton Button)[] PadButtons = [("A", JoyButton.A), ("B", JoyButton.B), ("X", JoyButton.X), ("Y", JoyButton.Y), ("LB", JoyButton.LeftShoulder), ("RB", JoyButton.RightShoulder), ("L3", JoyButton.LeftStick), ("R3", JoyButton.RightStick),
        ("UP", JoyButton.DpadUp), ("DOWN", JoyButton.DpadDown), ("LEFT", JoyButton.DpadLeft), ("RIGHT", JoyButton.DpadRight), ("VIEW", JoyButton.Back), (ControlMap.MenuPad, JoyButton.Start)];
    /// <summary>The name used in the control list for whatever was pressed, or empty.</summary>
    public static string CodeOf(InputEvent e, out bool pad)
    {
        pad = e is InputEventJoypadButton or InputEventJoypadMotion;
        switch (e)
        {
            case InputEventKey k: return OS.GetKeycodeString(k.PhysicalKeycode);
            case InputEventMouseButton m: return "Mouse" + (int)m.ButtonIndex;
            case InputEventJoypadButton j: foreach (var (code, b) in PadButtons) if (b == j.ButtonIndex) return code; return "";
            case InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft, AxisValue: > .5f }: return "LT";
            case InputEventJoypadMotion { Axis: JoyAxis.TriggerRight, AxisValue: > .5f }: return "RT";
            default: return "";
        }
    }
    static bool KeyDown(string code) => code != "" && (code.StartsWith("Mouse", StringComparison.Ordinal) ? Input.IsMouseButtonPressed((MouseButton)(code[5] - '0')) : Input.IsPhysicalKeyPressed(KeyOf(code)));
    static readonly System.Collections.Generic.Dictionary<string, Key> Keys = [];
    static Key KeyOf(string code) { if (!Keys.TryGetValue(code, out var k)) Keys[code] = k = OS.FindKeycodeFromString(code); return k; }
    static bool PadDown(string code)
    {
        if (code == "") return false; if (code == "LT") return Input.GetJoyAxis(0, JoyAxis.TriggerLeft) > .4f; if (code == "RT") return Input.GetJoyAxis(0, JoyAxis.TriggerRight) > .4f;
        foreach (var (c, b) in PadButtons) if (c == code) return Input.IsJoyButtonPressed(0, b); return false;
    }

    public Buttons Held()
    {
        if (!Active) { _latched = 0; return 0; }
        var b = _latched; _latched = 0;
        bool both = Map.TapAndHold;
        foreach (var c in ControlMap.All) if (c.Button != 0 && (KeyDown(Map.Code(c.Id, false)) || !(both && c.Button is Buttons.Interact or Buttons.Potion) && PadDown(Map.Code(c.Id, true)))) b |= c.Button;
        // One pad button for both: a tap interacts, a hold drinks. Beside a fallen friend, holding it helps them instead.
        if (both && HoldInteracts && PadDown(Map.Code("Interact", true))) { b |= Buttons.Interact; _downHeld = SimConst.Dt; _downUsed = true; }
        else if (both && PadDown(Map.Code("Interact", true))) { _downHeld += SimConst.Dt; if (_downHeld > 0.35f && !_downUsed) { b |= Buttons.Potion; _downUsed = true; } }
        else { if (_downHeld > 0 && !_downUsed) b |= Buttons.Interact; _downHeld = 0; _downUsed = false; }
        return b;
    }

    /// <summary>Set while there is something to hold the Interact button for.</summary>
    public bool HoldInteracts { get; set; }

    /// <summary>Stick or WASD, x right and y back, at most length one.</summary>
    public Vector2 Move()
    {
        if (!Active) return Vector2.Zero;
        var stick = Dead(SwapSticks ? RightStick : LeftStick, 0.18f);
        float K(string id, Key arrow) => KeyDown(Map.Code(id, false)) || Input.IsPhysicalKeyPressed(arrow) ? 1 : 0;
        var keys = new Vector2(K("Right", Key.Right) - K("Left", Key.Left), K("Back", Key.Down) - K("Forward", Key.Up));
        return (stick + keys).LimitLength(1);
    }
    static Vector2 LeftStick => new(Input.GetJoyAxis(0, JoyAxis.LeftX), Input.GetJoyAxis(0, JoyAxis.LeftY));
    static Vector2 RightStick => new(Input.GetJoyAxis(0, JoyAxis.RightX), Input.GetJoyAxis(0, JoyAxis.RightY));
    static Vector2 Dead(Vector2 v, float dead) { float l = v.Length(); return l < dead ? Vector2.Zero : v / l * Mathf.Min(1, (l - dead) / (0.95f - dead)); }

    /// <summary>Camera turn for this frame, in radians.</summary>
    public Vector2 Look(float delta)
    {
        var look = _look; _look = Vector2.Zero; if (!Active) return Vector2.Zero;
        var s = Dead(SwapSticks ? LeftStick : RightStick, 0.14f); s *= s.Length();
        look += new Vector2(s.X * 3.4f, s.Y * 2.3f) * delta * StickSpeed; if (InvertLook) look.Y = -look.Y; return look;
    }

    public string Label(Buttons b) => Face(Map.Code(b, UsingPad), UsingPad);
    /// <summary>How a button is written in a prompt.</summary>
    public static string Face(string code, bool pad) => pad || code == "" ? code : code switch
    {
        "Mouse1" => "LMB", "Mouse2" => "RMB", "Mouse3" => "MMB", "Mouse4" => "WHEEL UP", "Mouse5" => "WHEEL DOWN", "Escape" => "ESC", _ when code.StartsWith("Mouse", StringComparison.Ordinal) => "M" + (code[5] - '0' - 3), _ => code.Replace("Kp ", "Num "),
    };
    /// <summary>The menu this press opens: "Bag", "Skills", "Journal", "Map", "Menu", or null.</summary>
    public string? Opens(InputEvent e)
    {
        if (!e.IsPressed() || e.IsEcho()) return null; string code = CodeOf(e, out bool pad); if (code == "") return null; if (code == (pad ? ControlMap.MenuPad : ControlMap.MenuKey)) return "Menu";
        foreach (string id in (ReadOnlySpan<string>)["Bag", "Skills", "Journal", "Map"]) if (Map.Code(id, pad) == code) return id; return null;
    }
}
