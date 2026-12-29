using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>The smith's bench: turn the weapon and put cubes on it one at a time. The pad moves a ghost cube over the weapon; the mouse points at it.</summary>
public sealed partial class SmithyScreen : Screen
{
    static readonly Color[] Colours = [.. Enum.GetValues<CubeMaterial>().Select(ItemLooks.Of)];
    static readonly string[] Names = ["Skysteel", "Copper", "Oak", "Saddle gold"], Does = ["faster attacks", "more damage", "skills return sooner", "stronger while riding"];
    static CubeMaterial _use; static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Up, Vector3I.Down, Vector3I.Back, Vector3I.Forward];
    ItemInstance? _weapon; WeaponShape? _shape; int _version; Stage _stage = null!; Node3D _spin = null!, _cell = null!; BoxModel _model = null!; MeshInstance3D _ghost = null!; StandardMaterial3D _ghostInk = null!; float _unit, _turn = .5f, _wanted = .5f, _time, _held; bool _mouse, _dragged, _settle = true;
    readonly HashSet<Vector3I> _placed = [], _open = []; Vector3I _at; Vector3I? _under; Vector3I _low, _high; readonly List<(Control Whole, Label Count)> _kinds = []; VBoxContainer _facts = null!;

    public override void Build()
    {
        MouseFilter = MouseFilterEnum.Pass; AddChild(UiKit.Backdrop()); AddChild(_stage = new()); _stage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(UiKit.Title("The smithy").At(44, 36));
        _weapon = Book.Items.Worn(Slots.Weapon); _shape = _weapon is null ? null : Book.Items.ShapeOf(_weapon);
        if (_shape is null) { var words = UiKit.Column(6); words.AddChild(UiKit.Say("Nothing on the bench", 32, UiKit.Gold)); words.AddChild(UiKit.Say("Hold a weapon first, then bring it here to put cubes on it.", 24, null, true, true)); AddChild(UiKit.Panel(28).With(words).At(44, 130, 620)); return; }
        float wide = MathF.Max(1, UiKit.Scale * .9f); var left = UiKit.Column(8); left.AddChild(UiKit.Say("Add cubes", 24)); AddChild(UiKit.Panel(16).With(left).At(44, 130, 298 * wide + 32));
        for (int i = 0; i < 4; i++)
        {
            int n = i; var c = new Card(new(298 * wide, 66 * MathF.Max(1, UiKit.Scale)), UiKit.Dim, 9, 6) { FocusMode = FocusModeEnum.None }; var row = UiKit.Row(14); var chip = new Panel { CustomMinimumSize = new(44, 44), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter }; var s = UiKit.Box(Colours[i], 0); s.BorderColor = Colours[i].Darkened(.25f); s.BorderWidthBottom = 7; chip.AddThemeStyleboxOverride("panel", s);
            var words = UiKit.Column(-4); words.Alignment = BoxContainer.AlignmentMode.Center; words.AddChild(UiKit.Say(Names[i], 23)); words.AddChild(UiKit.Say(Does[i], 18, UiKit.Soft)); var count = UiKit.Say("", 25); row.AddChild(chip); row.AddChild(words.Wide()); row.AddChild(count); c.Body.AddChild(row); c.Pressed += () => Pick(n); left.AddChild(c); _kinds.Add((c, count));
        }
        AddChild(UiKit.Panel(24, hug: true).With(_facts = UiKit.Column(7)).At(Size.X - 44 - 400 * MathF.Max(1, UiKit.Scale * .92f), 130, 400 * MathF.Max(1, UiKit.Scale * .92f))); Bench(); Refresh();
    }

    void Bench()
    {
        _stage.Look(new(0, 1.5f, -4.9f), new(0, 1.18f, 0), 30);
        var tile = Image.CreateEmpty(2, 2, false, Image.Format.Rgb8); tile.SetPixel(0, 0, new("453a78")); tile.SetPixel(1, 1, new("453a78")); tile.SetPixel(1, 0, new("3b3169")); tile.SetPixel(0, 1, new("3b3169"));
        _stage.View.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(16, 5.4f), Material = new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(tile), TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, Uv1Scale = new(40, 13.5f, 1), Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled } }, Position = new(0, .12f, -1.2f) });
        _model = ItemLooks.Build(Book.Items.Def(_weapon!)!, []); _unit = _model.Data.Unit; var (lo, hi) = (Vector3.One * 99, Vector3.One * -99); foreach (var b in _model.Data.Boxes) { lo = lo.Min(b.At); hi = hi.Max(b.At + b.Size); }
        (_low, _high) = ((Vector3I)(lo / _unit).Floor() - Vector3I.One * 12, (Vector3I)(hi / _unit).Ceil() + Vector3I.One * 12);
        // Seen from the front, so the tip points up and to the right.
        var hold = new Node3D { Position = new(0, 1.32f, 0), RotationDegrees = new(0, 0, 44), Scale = Vector3.One * (2.05f / MathF.Max(1.1f, hi.Y - lo.Y)) }; _stage.View.AddChild(hold); hold.AddChild(_spin = new()); _model.Position = -(lo + hi) / 2; _spin.AddChild(_model); _model.AddChild(_cell = new());
        _ghostInk = new() { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, EmissionEnabled = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }; _cell.AddChild(_ghost = new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One * _unit * 1.06f, Material = _ghostInk }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // A white frame round the cell, so it can be found whatever is behind it.
        var white = new StandardMaterial3D { AlbedoColor = UiKit.White, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }; float h = _unit * .56f, w = _unit * .1f;
        for (int a = 0; a < 3; a++) for (int i = 0; i < 4; i++) { var size = Vector3.One * w; size[a] = h * 2 + w; var at = Vector3.Zero; at[(a + 1) % 3] = (i & 1) == 0 ? h : -h; at[(a + 2) % 3] = (i & 2) == 0 ? h : -h; _cell.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = white }, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        _spin.Rotation = new(0, _turn, 0);
    }

    bool Filled(Vector3I c) => _placed.Contains(c) || _shape!.Cells.Contains(new(c.X, c.Y, c.Z));
    static WeaponCube Cube(Vector3I c, CubeMaterial m) => new((sbyte)c.X, (sbyte)c.Y, (sbyte)c.Z, m);

    void Refresh()
    {
        _weapon = Book.Items.Find(_weapon!.Uid)!; _version = Book.Items.Version; _placed.Clear(); foreach (var c in _weapon.Cubes) _placed.Add(new(c.X, c.Y, c.Z)); _model.SetCubes(_weapon.Cubes.Select(c => (new Vector3I(c.X, c.Y, c.Z), Colours[(int)c.Material])));
        // Every empty cell that touches the weapon or a cube, and that a hand or string does not need.
        _open.Clear(); for (int x = _low.X; x < _high.X; x++) for (int y = _low.Y; y < _high.Y; y++) for (int z = _low.Z; z < _high.Z; z++) { var c = new Vector3I(x, y, z); if (Filled(c) || !_shape!.CanHold(new(x, y, z))) continue; foreach (var s in Sides) if (Filled(c + s)) { _open.Add(c); break; } }
        Pick((int)_use, true); foreach (var c in _facts.GetChildren()) { _facts.RemoveChild(c); c.QueueFree(); } var face = ItemFace.Of(Book, _weapon);
        _facts.AddChild(UiKit.Say(face.Name, 34, null, true, true)); _facts.AddChild(UiKit.Say($"Level {_weapon.Level}. {_weapon.Cubes.Count} of {Formulas.MaxWeaponCubes} cubes", 20)); BagScreen.Bars(_facts, _weapon, Book.Level); _facts.AddChild(UiKit.Say("Works in every region.", 22, new("ffe27a")));
    }
    void Pick(int n, bool quiet = false)
    {
        _use = (CubeMaterial)n; if (!quiet) Sound("ui.move");
        for (int i = 0; i < 4; i++) { int have = Book.Items.Count(ItemIds.Cubes[(CubeMaterial)i]); ((Card)_kinds[i].Whole).Marked = i == n; _kinds[i].Count.Text = have.ToString(); _kinds[i].Count.Modulate = new(1, 1, 1, have > 0 ? 1 : .45f); }
    }

    Vector3 Middle(Vector3I c) => (new Vector3(c.X, c.Y, c.Z) + Vector3.One * .5f) * _unit;
    Vector2 OnScreen(Vector3I c) => _stage.Eye.UnprojectPosition(_model.GlobalTransform * Middle(c));
    /// <summary>Whether anything stands between the cell and the eye.</summary>
    bool Seen(Vector3I c)
    {
        var from = new Vector3(c.X, c.Y, c.Z) + Vector3.One * .5f; var way = (_model.GlobalTransform.AffineInverse() * _stage.Eye.GlobalPosition / _unit - from).Normalized() * .4f;
        for (int i = 1; i < 90; i++) { var p = from + way * i; var q = (Vector3I)p.Floor(); if (q != c && Filled(q)) return false; } return true;
    }
    IEnumerable<Vector3I> Spots => _open.Concat(_placed);

    /// <summary>Goes to the nearest cell in that direction on the screen.</summary>
    bool Go(Vector2 way)
    {
        var from = OnScreen(_at); Vector3I? best = null; float least = float.MaxValue; var seen = new List<(float, Vector3I)>();
        foreach (var c in Spots) { if (c == _at) continue; var d = OnScreen(c) - from; float along = d.Dot(way), across = MathF.Abs(d.Cross(way)); if (along < 6 || across > along * 1.2f) continue; seen.Add((along + across * 2.2f, c)); }
        seen.Sort((a, b) => a.Item1.CompareTo(b.Item1)); foreach (var (score, c) in seen) if (score < least && Seen(c)) { best = c; break; }
        if (best is not { } to) return false; _at = to; _under = null; Sound("ui.move"); return true;
    }
    /// <summary>After a turn, stay near the same place on the screen.</summary>
    void Settle(Vector2 near) { float least = float.MaxValue; var best = _at; foreach (var c in Spots) { float d = OnScreen(c).DistanceTo(near); if (d < least && Seen(c)) (least, best) = (d, c); } _at = best; _under = null; }

    void PointAt(Vector2 mouse)
    {
        var inv = _model.GlobalTransform.AffineInverse(); var from = inv * _stage.Eye.ProjectRayOrigin(mouse) / _unit; var to = inv * (_stage.Eye.ProjectRayOrigin(mouse) + _stage.Eye.ProjectRayNormal(mouse) * 12) / _unit; var step = (to - from).Normalized() * .12f; int most = (int)(from.DistanceTo(to) / .12f); Vector3I last = default; bool any = false;
        for (int i = 0; i < most; i++) { var c = (Vector3I)(from + step * i).Floor(); if (any && c == last) continue; if (c.X < _low.X || c.Y < _low.Y || c.Z < _low.Z || c.X > _high.X || c.Y > _high.Y || c.Z > _high.Z) { (last, any) = (c, true); continue; } if (Filled(c)) { if (any && _open.Contains(last)) _at = last; _under = _placed.Contains(c) ? c : null; return; } (last, any) = (c, true); }
        _under = null;
    }

    Vector3I? ToRemove => _placed.Contains(_at) ? _at : _under;
    void Put()
    {
        if (_weapon is null) return; if (_placed.Contains(_at)) { Host.Say("There is a cube there already"); return; } if (!Tell(Book.Ask(new PlaceCube(_weapon.Uid, Cube(_at, _use))), "hit.block")) return; var put = _at; Refresh();
        // Step outward, ready for the next one.
        if (!_mouse) { var near = OnScreen(put); Settle(near); }
    }
    bool Take() { if (_weapon is null || ToRemove is not { } c) return false; if (Tell(Book.Ask(new RemoveCube(_weapon.Uid, (sbyte)c.X, (sbyte)c.Y, (sbyte)c.Z)))) { _under = null; Refresh(); if (!_open.Contains(_at)) Settle(OnScreen(_at)); } return true; }

    public override bool Do(Act act)
    {
        if (_weapon is null) return false;
        switch (act)
        {
            case Act.Accept: Put(); return true;
            case Act.Back: return Take();
            case Act.Extra: _wanted += Mathf.Pi / 4; Sound("ui.move"); return true;
            case Act.Other: Pick(((int)_use + 1) % 4); return true;
            default: return false;
        }
    }
    public override bool Grab(InputEvent e)
    {
        if (_weapon is null) return false;
        switch (e)
        {
            case InputEventMouseMotion m: _mouse = true; if ((m.ButtonMask & MouseButtonMask.Middle) != 0) { _wanted = _turn += m.Relative.X * .01f; _dragged = true; } else if (Free(m.Position)) PointAt(m.Position); return false;
            case InputEventMouseButton { Pressed: true } b when Free(b.Position):
                PointAt(b.Position); if (b.ButtonIndex == MouseButton.Left) Put(); else if (b.ButtonIndex == MouseButton.Right) Take(); else if (b.ButtonIndex == MouseButton.WheelUp) Pick(((int)_use + 3) % 4); else if (b.ButtonIndex == MouseButton.WheelDown) Pick(((int)_use + 1) % 4); else return false; return true;
            case InputEventKey { Pressed: true, Echo: false } k when k.PhysicalKeycode is >= Key.Key1 and <= Key.Key4: Pick((int)(k.PhysicalKeycode - Key.Key1)); return true;
        }
        foreach (var (name, way) in new[] { ("ui_left", Vector2.Left), ("ui_right", Vector2.Right), ("ui_up", Vector2.Up), ("ui_down", Vector2.Down) }) if (e is not InputEventJoypadMotion && e.IsActionPressed(name, true)) { _mouse = false; Go(way); return true; }
        return e is InputEventJoypadMotion;
    }
    /// <summary>Not over a panel or a button.</summary>
    bool Free(Vector2 at) => at.X > 440 && at.X < Size.X - 460 && at.Y > 90 && at.Y < Size.Y - 110;

    public override void _Process(double step)
    {
        if (_weapon is null || _shape is null) return; if (_version != Book.Items.Version) { if (Book.Items.Worn(Slots.Weapon)?.Uid != _weapon.Uid) { Host.Rebuild(); return; } Refresh(); }        // loot from a friend's fight
        float d = (float)step; _time += d; var before = OnScreen(_at); bool turning = MathF.Abs(_wanted - _turn) > .002f;
        float stick = Godot.Input.GetJoyAxis(0, JoyAxis.RightX); if (MathF.Abs(stick) > .2f) { _wanted = _turn += stick * 2.6f * d; turning = true; }
        _turn = UiKit.Calm ? _wanted : Mathf.Lerp(_turn, _wanted, 1 - MathF.Exp(-12 * d)); _spin.Rotation = new(0, _turn, 0); if (_settle || (turning || _dragged) && !_mouse) { if (_settle) before = new(Size.X * .52f, Size.Y * .42f); if (_settle || !Seen(_at)) Settle(before); _settle = false; _dragged = false; }
        var move = new Vector2(Godot.Input.GetJoyAxis(0, JoyAxis.LeftX), Godot.Input.GetJoyAxis(0, JoyAxis.LeftY)); if (move.Length() < .5f) _held = 0; else if ((_held -= d) <= 0) { _mouse = false; Go(move.Normalized()); _held = .16f; }
        bool on = _placed.Contains(_at); _cell.Position = Middle(_at); float beat = UiKit.Calm ? .6f : .55f + .2f * MathF.Sin(_time * 6); bool may = on || Book.Items.WhyNot(new PlaceCube(_weapon.Uid, Cube(_at, _use))) is null; _ghostInk.AlbedoColor = new(on ? UiKit.White : may ? Colours[(int)_use].Lightened(.2f) : UiKit.Red, on ? beat * .7f : beat); _ghost.Scale = Vector3.One * (on ? 1.12f : 1);
    }
    public override (Act, string)[] Prompts() => _weapon is null ? [(Act.Back, "Close")] : [(Act.Accept, "Place"), (Act.Back, ToRemove is null ? "Leave" : "Remove"), (Act.Extra, "Turn"), (Act.Other, "Next cube")];
}
