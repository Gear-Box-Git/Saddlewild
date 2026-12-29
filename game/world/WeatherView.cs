using System;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.World;

/// <summary>What falls and drifts round the camera: rain and its splashes, snow, dust, autumn leaves, and fireflies at night.
/// All of it moves on the graphics card. This class only keeps a small map of the ground for it, a few cells a frame.</summary>
public sealed partial class WeatherView : Node3D
{
    const int Cells = 64, PerFrame = 128; const float Cell = SimConst.CubeSize, Sky = 26;
    sealed class Layer { public MultiMeshInstance3D Drawn = null!; public ShaderMaterial Look = null!; public Vector3 Moved, Box; public float Share = -1; }
    Layer _rain = null!, _splash = null!, _snow = null!, _dust = null!, _leaves = null!, _flies = null!; VoxelWorld _land = null!;
    readonly float[] _tops = new float[Cells * Cells]; readonly byte[] _bytes = new byte[Cells * Cells * 4]; Image _map = null!; ImageTexture _ground = null!; int _turn;
    /// <summary>1 is all of it. Less keeps the view clearer for those who want that.</summary>
    public float Amount { get; set; } = 1;

    public void Start(VoxelWorld land)
    {
        _land = land; Array.Fill(_tops, -1000); Buffer.BlockCopy(_tops, 0, _bytes, 0, _bytes.Length); _map = Image.CreateFromData(Cells, Cells, false, Image.Format.Rf, _bytes); _ground = ImageTexture.CreateFromImage(_map);
        _rain = Make(1500, new(28, 16, 28), new(.022f, .62f, .022f), new("d3e8f4a0"), new("aecbe08c")); _splash = Make(260, new(20, 1, 20), new(.075f, .075f, .075f), new("e6f3faf0"), new("bfdcecf0")); _splash.Look.SetShaderParameter("splash", true);
        _snow = Make(1100, new(28, 16, 28), new(.075f, .075f, .075f), new("ffffff"), new("e3ecf6"), .35f); _dust = Make(800, new(30, 12, 30), new(.2f, .045f, .045f), new("e2a468c0"), new("c9824cb0"), .3f);
        _leaves = Make(130, new(30, 14, 30), new(.15f, .04f, .11f), new("f09a2c"), new("c94f20"), .8f); _flies = Make(110, new(30, 8, 30), new(.07f, .07f, .07f), new("f3ff8a"), new("ffe27a"), 1.1f); _flies.Look.SetShaderParameter("low", 1.7f); _flies.Look.SetShaderParameter("blink", true);
    }

    Layer Make(int count, Vector3 box, Vector3 size, Color a, Color b, float sway = 0)
    {
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/falling.gdshader") }; foreach (var (k, v) in new (string, Variant)[] { ("box", box), ("size", size), ("colour", a), ("other", b), ("sway", sway), ("ground", _ground), ("span", Cells * Cell) }) look.SetShaderParameter(k, v);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new BoxMesh { Size = Vector3.One, Material = look }, InstanceCount = count };
        for (int i = 0; i < count; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new(count, 0, 0, 0)); }
        var l = new Layer { Look = look, Box = box, Drawn = new() { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-9000, -500, -9000), new(18000, 2000, 18000)), Visible = false } }; AddChild(l.Drawn); return l;
    }

    /// <param name="leaves">How much of an autumn wood this is, 0 to 1.</param>
    /// <param name="night">0 by day, 1 at night.</param>
    public void Follow(Vector3 eye, in Weather w, float leaves, float night, float delta)
    {
        float dry = 1 - MathF.Max(w.Rain, w.Snow), wind = 1 + w.Wind * 5;
        Move(_rain, w.Rain * Amount, eye, new(wind * .7f, -17, wind * .3f), delta); Move(_splash, w.Rain * Amount, eye, Vector3.Zero, delta); Move(_snow, w.Snow * Amount, eye, new(wind * .5f, -1.7f, wind * .25f), delta);
        Move(_dust, w.Dust * Amount, eye, new(11, -.5f, 3), delta); Move(_leaves, leaves * dry * (.35f + .65f * w.Wind) * (Amount < 1 ? .5f : 1), eye, new(wind * .6f, -1.1f, wind * .3f), delta); Move(_flies, night * dry * (1 - w.Dust), eye, new(.15f, 0, .1f), delta);
        // The colours of day would glow in the dark.
        float dim = 1 - .62f * night; foreach (var l in (ReadOnlySpan<Layer>)[_rain, _splash, _snow, _dust, _leaves]) if (l.Drawn.Visible && MathF.Abs(dim - _dim) > .01f) Shade(dim);
        if (_rain.Drawn.Visible || _snow.Drawn.Visible || _dust.Drawn.Visible || _leaves.Drawn.Visible || _flies.Drawn.Visible) Feel(eye);
    }
    float _dim = 1;
    void Shade(float dim)
    {
        _dim = dim; void Set(Layer l, string a, string b) { foreach (var (k, c) in new[] { ("colour", new Color(a)), ("other", new Color(b)) }) l.Look.SetShaderParameter(k, new Color(c.R * dim, c.G * dim, MathF.Min(1, c.B * (dim + (1 - dim) * .25f)), c.A)); }
        Set(_rain, "d3e8f4a0", "aecbe08c"); Set(_splash, "e6f3faf0", "bfdcecf0"); Set(_snow, "ffffff", "e3ecf6"); Set(_dust, "e2a468c0", "c9824cb0"); Set(_leaves, "f09a2c", "c94f20");
    }

    static void Move(Layer l, float share, Vector3 eye, Vector3 speed, float delta)
    {
        l.Drawn.Visible = share > .01f; if (!l.Drawn.Visible) return;
        var m = l.Moved + speed * delta; l.Moved = new(Mathf.PosMod(m.X, l.Box.X), Mathf.PosMod(m.Y, l.Box.Y), Mathf.PosMod(m.Z, l.Box.Z));
        l.Look.SetShaderParameter("eye", eye); l.Look.SetShaderParameter("moved", l.Moved); if (MathF.Abs(share - l.Share) > .005f) { l.Share = share; l.Look.SetShaderParameter("share", share); if (speed.Y < -9) l.Look.SetShaderParameter("along", speed.Normalized()); }
    }

    /// <summary>Looks down from the sky at some of the cells round the camera. Every cell comes round twice a second.</summary>
    void Feel(Vector3 eye)
    {
        int cx = Mathf.FloorToInt(eye.X / Cell) - Cells / 2, cz = Mathf.FloorToInt(eye.Z / Cell) - Cells / 2; bool first = _tops[0] < -999; int n = first ? Cells * Cells : PerFrame;
        for (int k = 0; k < n; k++)
        {
            _turn = (_turn + 1) % (Cells * Cells); int x = cx + _turn % Cells, z = cz + _turn / Cells; float from = eye.Y + Sky;
            float top = _land.Raycast(new System.Numerics.Vector3((x + .5f) * Cell, from, (z + .5f) * Cell), new(0, -1, 0), Sky * 2, out var hit) ? hit.Point.Y : eye.Y - Sky;
            _tops[Mathf.PosMod(x, Cells) + Mathf.PosMod(z, Cells) * Cells] = MathF.Max(top, _land.WaterLevel);
        }
        Buffer.BlockCopy(_tops, 0, _bytes, 0, _bytes.Length); _map.SetData(Cells, Cells, false, Image.Format.Rf, _bytes); _ground.Update(_map);
    }
}
