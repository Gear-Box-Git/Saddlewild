using System;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>Every burst, spark, flame and puff of dust: a fixed pool of small cubes that fly, bounce and shrink.</summary>
public sealed partial class CubeEffects : MultiMeshInstance3D
{
    const int Most = 1400, Stride = 16;
    struct Bit { public Vector3 At, Go; public float Size, Life, Whole, Spin, Turn, Fall, Bounce; public Color Colour; }
    readonly Bit[] _bits = new Bit[Most]; readonly float[] _buffer = new float[Most * Stride]; int _next, _live;
    SimRandom _r = new(9); VoxelWorld _land = null!;
    public float Amount { get; set; } = 1;

    public void Start(VoxelWorld land)
    {
        _land = land; CastShadow = ShadowCastingSetting.On;
        var mat = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            varying vec4 tint;
            void vertex() { tint = COLOR; }
            void fragment() { vec3 c = OUTPUT_IS_SRGB ? tint.rgb * 0.82 : pow(tint.rgb, vec3(2.2)); ALBEDO = c; EMISSION = c * tint.a; ROUGHNESS = 1.0; SPECULAR = 0.0; }
            """ } };
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = Vector3.One, Material = mat }, InstanceCount = Most, VisibleInstanceCount = 0 };
        CustomAabb = new(new(-5000, -100, -5000), new(10000, 400, 10000));
    }

    float R(float a, float b) => a + (b - a) * _r.NextFloat();
    void Add(Vector3 at, Vector3 go, float size, float life, Color c, float glow, float fall = 20, float bounce = .35f)
    {
        c.A = glow; _bits[_next] = new() { At = at, Go = go, Size = size, Life = life, Whole = life, Spin = R(-14, 14), Turn = R(0, 6), Fall = fall, Bounce = bounce, Colour = c }; _next = (_next + 1) % Most;
    }

    public void Burst(Vector3 at, Vector3 push, int count, float speed, float size, ReadOnlySpan<Color> colours, float glow = 0, float life = .8f)
    {
        count = (int)MathF.Ceiling(count * Amount);
        for (int i = 0; i < count; i++)
        {
            var d = new Vector3(R(-1, 1), R(-.2f, 1.2f), R(-1, 1)).Normalized();
            Add(at + d * .15f, d * speed * R(.4f, 1) + push * R(.3f, 1), size * R(.55f, 1.25f), life * R(.6f, 1.2f), colours[_r.Range(0, colours.Length)], glow);
        }
    }

    static readonly Color[] Fire = [new("fff0a0"), new("ffc24a"), new("ff9438"), new("ff6a2c")];
    static readonly Color[] Dust = [new("c9d47a"), new("a9b85a"), new("d8c793")];
    public void Flames(Vector3 at, int count, float size = .24f) { for (int i = 0; i < count; i++) Add(at + new Vector3(R(-.5f, .5f), R(0, .25f), R(-.5f, .5f)), new(R(-1, 1), R(1.2f, 3.6f), R(-1, 1)), size * R(.5f, 1.35f), R(.35f, .85f), Fire[_r.Range(0, 4)], 1.1f, -1.5f, 0); }
    public void Puff(Vector3 at, Vector3 go, int count, float size = .13f) { for (int i = 0; i < count; i++) Add(at + new Vector3(R(-.2f, .2f), .06f, R(-.2f, .2f)), go * R(.2f, .6f) + new Vector3(R(-1, 1), R(.8f, 2.4f), R(-1, 1)), size * R(.6f, 1.3f), R(.25f, .5f), Dust[_r.Range(0, 3)], 0, 7, 0); }
    public void Ring(Vector3 at, float radius, int count, ReadOnlySpan<Color> colours, float glow = 0, float size = .26f)
    {
        for (int i = 0; i < count; i++) { float a = Mathf.Tau * i / count; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Add(at + d * radius * .3f + Vector3.Up * .1f, d * radius * R(1.7f, 2.3f) + Vector3.Up * R(2, 5), size * R(.6f, 1.3f), R(.4f, .75f), colours[_r.Range(0, colours.Length)], glow, 18); }
    }
    public void Sparkle(Vector3 at, int count, ReadOnlySpan<Color> colours) { for (int i = 0; i < count; i++) Add(at + new Vector3(R(-.7f, .7f), R(-.2f, 1.4f), R(-.7f, .7f)), new(R(-.4f, .4f), R(1, 3), R(-.4f, .4f)), R(.07f, .16f), R(.6f, 1.2f), colours[_r.Range(0, colours.Length)], .9f, -.5f, 0); }

    /// <summary>Bubbles: they climb and are gone at the surface.</summary>
    public void Rise(Vector3 at, int count, float spread, float size, float surface, ReadOnlySpan<Color> colours)
    {
        for (int i = 0; i < count; i++) { var p = at + new Vector3(R(-1, 1), R(-.5f, .5f), R(-1, 1)) * spread; float up = R(.8f, 1.9f), life = MathF.Min(2.6f, (surface - p.Y) / up); if (life > .1f) Add(p, new(R(-.2f, .2f), up, R(-.2f, .2f)), size * R(.6f, 1.3f), life, colours[_r.Range(0, colours.Length)], .5f, 0, 0); }
    }

    /// <summary>One small cube left hanging behind something in flight.</summary>
    public void Trail(Vector3 at, ReadOnlySpan<Color> colours, float size) => Add(at + new Vector3(R(-.06f, .06f), R(-.06f, .06f), R(-.06f, .06f)), new(R(-.3f, .3f), R(-.2f, .5f), R(-.3f, .3f)), size, R(.18f, .34f), colours[_r.Range(0, colours.Length)], 1.1f, 0, 0);
    /// <summary>Slow, dull cubes that hang and rise: smoke.</summary>
    public void Drift(Vector3 at, float spread, int count, ReadOnlySpan<Color> colours, float size) { for (int i = 0; i < count; i++) Add(at + new Vector3(R(-.6f, .6f), R(-.5f, .7f), R(-.6f, .6f)) * spread, new(R(-1.6f, 1.6f) * spread, R(.2f, 1.4f), R(-1.6f, 1.6f) * spread), size * R(.5f, 1.3f), R(.6f, 1.3f), colours[_r.Range(0, colours.Length)], 0, -.6f, 0); }
    /// <summary>Drops falling from a cloud to the ground.</summary>
    public void Shower(Vector3 from, float ground, float spread, int count, ReadOnlySpan<Color> colours)
    {
        count = (int)MathF.Ceiling(count * Amount);
        for (int i = 0; i < count; i++) { float a = R(0, Mathf.Tau), d = MathF.Sqrt(R(0, 1)) * spread; Add(new(from.X + MathF.Cos(a) * d, from.Y + R(-.6f, 0), from.Z + MathF.Sin(a) * d), new(0, -13, 0), R(.07f, .13f), (from.Y - ground) / 13, colours[_r.Range(0, colours.Length)], .5f, 0, 0); }
    }
    /// <summary>A jagged line of bright cubes that hangs for an instant.</summary>
    public void Lightning(Vector3 a, Vector3 b, ReadOnlySpan<Color> colours, float size)
    {
        var along = b - a; float far = along.Length(); if (far < .1f) return; var side = along.Cross(MathF.Abs(along.Y) > far * .9f ? Vector3.Right : Vector3.Up).Normalized(); var up = side.Cross(along / far); int n = Math.Clamp((int)(far / (size * .85f)), 4, 90); float x = 0, y = 0, tx = 0, ty = 0;
        for (int i = 0; i <= n; i++)
        {
            if (i % 5 == 0) { float loose = MathF.Min(1, MathF.Min(i, n - i) / 5f) * .55f; tx = R(-loose, loose); ty = R(-loose, loose); }
            x += (tx - x) * .45f; y += (ty - y) * .45f; Add(a + along * ((float)i / n) + side * x + up * y, Vector3.Zero, size * R(.8f, 1.2f), R(.14f, .26f), colours[_r.Range(0, colours.Length)], 2, 0, 0);
        }
    }

    public void Step(float delta)
    {
        int n = 0;
        for (int i = 0; i < Most; i++)
        {
            ref var b = ref _bits[i]; if (b.Life <= 0) continue; b.Life -= delta; if (b.Life <= 0) continue;
            b.Go.Y -= b.Fall * delta; var to = b.At + b.Go * delta;
            if (b.Bounce > 0 && b.Go.Y < 0 && Cubes.IsSolid((byte)_land.At(Mathf.FloorToInt(to.X * 2), Mathf.FloorToInt((to.Y - b.Size * .5f) * 2), Mathf.FloorToInt(to.Z * 2)))) { b.Go = new(b.Go.X * .55f, -b.Go.Y * b.Bounce, b.Go.Z * .55f); b.Spin *= .5f; to.Y = b.At.Y; }
            b.At = to; b.Turn += b.Spin * delta; float s = b.Size * MathF.Min(1, b.Life / b.Whole * 2.2f), c = MathF.Cos(b.Turn) * s, k = MathF.Sin(b.Turn) * s; int o = n++ * Stride;
            // A tumble about a slanted axis, written straight into the instance rows.
            _buffer[o] = c; _buffer[o + 1] = -k * .8f; _buffer[o + 2] = k * .6f; _buffer[o + 3] = b.At.X;
            _buffer[o + 4] = k * .8f; _buffer[o + 5] = c * .64f + s * .36f; _buffer[o + 6] = (s - c) * .48f; _buffer[o + 7] = b.At.Y;
            _buffer[o + 8] = -k * .6f; _buffer[o + 9] = (s - c) * .48f; _buffer[o + 10] = c * .36f + s * .64f; _buffer[o + 11] = b.At.Z;
            _buffer[o + 12] = b.Colour.R; _buffer[o + 13] = b.Colour.G; _buffer[o + 14] = b.Colour.B; _buffer[o + 15] = b.Colour.A;
        }
        if (n > 0 || _live > 0) { Multimesh.VisibleInstanceCount = n; if (n > 0) RenderingServer.MultimeshSetBuffer(Multimesh.GetRid(), _buffer); }
        _live = n;
    }
}
