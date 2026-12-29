using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Ui;

/// <summary>Draws the Reach as a small model on a table of sky. It redraws only while something moves.</summary>
public sealed partial class MiniatureView : SubViewportContainer
{
    static Task<Miniature>? _made; static uint _madeFor; static (uint Seed, ArrayMesh Land, List<(Mesh, Transform3D[])> Woods)? _built;
    /// <summary>Starts making the land model on another thread, so that the map opens at once later.</summary>
    public static Task<Miniature> Prepare(ReachGenerator reach, uint seed) { if (_made is null || _madeFor != seed || _made.IsFaulted) (_made, _madeFor) = (Task.Run(() => new Miniature(reach, seed)), seed); return _made; }

    readonly SubViewport _view = new() { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, PositionalShadowAtlasSize = 0 };
    readonly Camera3D _eye = new() { Fov = 24, Near = 5, Far = 900 }; public Miniature Land { get; }
    Vector3 _at, _toAt; float _far, _toFar; bool _moving;

    public MiniatureView(Miniature land, IEnumerable<LocationDef> places)
    {
        Land = land; Stretch = true; MouseFilter = MouseFilterEnum.Ignore; AddChild(_view); _view.AddChild(_eye);
        _view.AddChild(new DirectionalLight3D { RotationDegrees = new(-48, -52, 0), LightEnergy = 1.25f, LightColor = new(1f, .95f, .84f), ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowMaxDistance = 520, ShadowBlur = .7f, ShadowBias = .06f });
        _view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("c4c8ee"), AmbientLightEnergy = .55f, TonemapMode = Godot.Environment.ToneMapper.Linear } });
        if (_built is not { } b || b.Seed != land.Seed) _built = b = (land.Seed, Ground(land), Woods(land));
        _view.AddChild(new MeshInstance3D { Mesh = b.Land });
        foreach (var (mesh, at) in b.Woods) { var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = at.Length }; for (int i = 0; i < at.Length; i++) m.SetInstanceTransform(i, at[i]); _view.AddChild(new MultiMeshInstance3D { Multimesh = m }); }
        foreach (var p in places) if (land.At(p.Centre.X, p.Centre.Y) is { } at) _view.AddChild(new MeshInstance3D { Mesh = Sight(p.Kind, p.Region == Saddlewild.Sim.Content.Region.CopperholdKeep), Position = G(at), RotationDegrees = new(0, p.Kind == LocationKind.Wreck ? 35 : 0, 0) });
    }
    static Vector3 G(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>The spot in the world to look at, in metres, and how much of it to show, in metres from side to side.</summary>
    public void Look(System.Numerics.Vector2 at, float across, bool now)
    {
        _toAt = Land.At(at.X, at.Y) is { } p ? G(p) with { Y = 3 } : new(at.X / Miniature.Cell, 3, at.Y / Miniature.Cell); _toFar = across / Miniature.Cell / (2 * Mathf.Tan(Mathf.DegToRad(_eye.Fov / 2)) * Size.X / MathF.Max(1, Size.Y)); _moving = true; if (now || UiKit.Calm) (_at, _far) = (_toAt, _toFar); Place();
    }
    void Place() { var from = new Vector3(0, MathF.Sin(Pitch), MathF.Cos(Pitch)).Rotated(Vector3.Up, Mathf.DegToRad(-7)); _eye.LookAtFromPosition(_at + from * _far, _at); _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; }
    const float Pitch = .93f;
    /// <summary>Moves on. True while the picture changes, so that what lies over it can follow.</summary>
    public bool Step(float delta)
    {
        if (!_moving) return false; float t = 1 - MathF.Exp(-7 * delta); _at = _at.Lerp(_toAt, t); _far = Mathf.Lerp(_far, _toFar, t); if (_at.DistanceTo(_toAt) < .05f && MathF.Abs(_far - _toFar) < .1f) { (_at, _far) = (_toAt, _toFar); _moving = false; } Place(); return true;
    }
    /// <summary>Where a spot in the world, in metres, is on the picture.</summary>
    public Vector2 On(System.Numerics.Vector2 at, float lift = 1) => _eye.UnprojectPosition((Land.At(at.X, at.Y) is { } p ? G(p) : new(at.X / Miniature.Cell, 0, at.Y / Miniature.Cell)) + Vector3.Up * lift);

    // ---- The land ----

    sealed class Quads
    {
        readonly List<Vector3> _at = [], _way = []; readonly List<Color> _ink = []; readonly List<int> _order = [];
        public void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 way, Color ink) { int n = _at.Count; _at.AddRange([a, b, c, d]); for (int i = 0; i < 4; i++) { _way.Add(way); _ink.Add(ink); } _order.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]); }
        /// <summary>A block standing on y, without its underside.</summary>
        public Quads Box(float x, float y, float z, float w, float h, float d, string colour, float shade = 1)
        {
            var c = new Color(colour) * shade; c.A = 1; float l = x - w / 2, r = x + w / 2, b = z - d / 2, f = z + d / 2, t = y + h;
            Add(new(l, t, b), new(r, t, b), new(r, t, f), new(l, t, f), Vector3.Up, c); Add(new(l, t, f), new(r, t, f), new(r, y, f), new(l, y, f), Vector3.Back, c); Add(new(r, t, b), new(l, t, b), new(l, y, b), new(r, y, b), Vector3.Forward, c);
            Add(new(l, t, b), new(l, t, f), new(l, y, f), new(l, y, b), Vector3.Left, c); Add(new(r, t, f), new(r, t, b), new(r, y, b), new(r, y, f), Vector3.Right, c); return this;
        }
        public ArrayMesh Mesh()
        {
            var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = _at.ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = _way.ToArray(); a[(int)Godot.Mesh.ArrayType.Color] = _ink.ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = _order.ToArray();
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); m.SurfaceSetMaterial(0, new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled }); return m;
        }
    }

    static float Dice(int x, int z, uint salt) { uint h = (uint)x * 374761393u + (uint)z * 668265263u + salt * 2246822519u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 1023) / 1023f; }
    static (Color A, Color B) Inks(Cube c)
    {
        var (a, b) = c switch
        {
            Cube.Meadow => ("b9cf4e", "a0c148"), Cube.Soil => ("9c6f3f", "8f6437"), Cube.Sand => ("ecd6a2", "e4c98e"), Cube.Stone => ("9ba48a", "828e80"), Cube.Autumn => ("e0a544", "cf8d38"), Cube.Rust => ("dd8a48", "cf7638"), Cube.Snow => ("f8f7f0", "eceef0"), Cube.Path => ("dcc48e", "d2b67c"),
            Cube.Moss => ("8fa945", "7f9b3c"), Cube.Ice => ("bfe6f0", "a8dcea"), Cube.Water => ("3fc0c2", "2fb3b8"), Cube.Plank => ("b98246", "b98246"), _ => ("cdbf9c", "c2b28c"),
        };
        return (new(a), new(b));
    }

    static ArrayMesh Ground(Miniature m)
    {
        var q = new Quads(); const int half = Miniature.Across / 2; float H(int x, int z) => m.Top(x, z) / 2f;
        for (int z = 0; z < Miniature.Across; z++) for (int x = 0; x < Miniature.Across; x++)
        {
            if (m.Top(x, z) == Miniature.Nothing) continue; var kind = m.Kind(x, z); bool wet = kind == Cube.Water; float h = H(x, z) - (wet ? .25f : 0), px = x - half, pz = z - half;
            var (a, b) = Inks(kind); Color Tint(Color c, float by) { c *= by; c.A = 1; return c; } var top = Tint(Dice(x / 3, z / 3, 1) + Dice(x, z, 2) * .7f > .85f ? a : b, .965f + .07f * Dice(x, z, 3));
            q.Add(new(px, h, pz), new(px + 1, h, pz), new(px + 1, h, pz + 1), new(px, h, pz + 1), Vector3.Up, top);
            foreach (var (dx, dz) in ((int, int)[])[(0, 1), (0, -1), (1, 0), (-1, 0)])
            {
                bool edge = m.Top(x + dx, z + dz) == Miniature.Nothing; float low = edge ? 0 : H(x + dx, z + dz) - (m.Kind(x + dx, z + dz) == Cube.Water ? .25f : 0); if (!edge && low >= h) continue;
                Vector3 l, r, way = new(dx, 0, dz); (l, r) = (dx, dz) switch { (0, 1) => (new Vector3(px, 0, pz + 1), new Vector3(px + 1, 0, pz + 1)), (0, -1) => (new(px + 1, 0, pz), new(px, 0, pz)), (1, 0) => (new(px + 1, 0, pz + 1), new(px + 1, 0, pz)), _ => (new(px, 0, pz), new(px, 0, pz + 1)) };
                void Side(float from, float to, Color c) { if (from > to) q.Add(l + Vector3.Up * from, r + Vector3.Up * from, r + Vector3.Up * to, l + Vector3.Up * to, way, c); }
                if (!edge) { bool steep = h - low > 1.6f; for (float y = h; y > low; y -= 1.5f) Side(y, MathF.Max(low, y - 1.5f), Tint(steep && kind is Cube.Meadow or Cube.Moss ? Inks(Cube.Stone).B : kind == Cube.Rust && ((int)y & 3) < 2 ? new("c0632f") : b, .9f + .08f * Dice(x + (int)y, z, 4))); continue; }
                // The cut edge: water or turf, a little earth, then rock in bands that hangs down unevenly.
                float turf = wet ? 2 : 1, deep = 5 + 5 * Dice((x + 40) / 5, (z + 40) / 5, 5) + 2.5f * Dice(x / 2, z / 2, 6); Side(h, h - turf, wet ? new("23929a") : b); Side(h - turf, -2, Tint(new("9c6f3f"), .92f + .1f * Dice(x, z, 7)));
                for (float y = MathF.Min(-2, h - turf); y > -deep; y -= 1.5f) Side(y, MathF.Max(-deep, y - 1.5f), Tint(((int)(-y / 1.5f) + (Dice(x / 4, z / 4, 8) > .6f ? 1 : 0)) % 3 == 0 ? new("8d8fa6") : new("a4a5b8"), (.9f + .1f * Dice(x, z + (int)y, 9)) * (1 + y * .018f)));
            }
        }
        return q.Mesh();
    }

    static List<(Mesh, Transform3D[])> Woods(Miniature m) => [.. m.Trees.GroupBy(t => t.Kind).Select(g => ((Mesh)Tree(g.Key), g.Select(t => new Transform3D(new Basis(Vector3.Up, t.Turn).Scaled(Vector3.One * t.Size), G(t.At))).ToArray()))];
    static ArrayMesh Tree(Cube kind)
    {
        var q = new Quads(); if (kind != Cube.Pine) q.Box(0, -.5f, 0, .5f, kind == Cube.PalmLeaf ? 3.1f : 1.9f, .5f, "6e4527");
        switch (kind)
        {
            case Cube.Pine: q.Box(0, 0, 0, .4f, .8f, .4f, "62391f").Box(0, .6f, 0, 2.2f, .9f, 2.2f, "1b6244").Box(0, 1.5f, 0, 1.6f, .9f, 1.6f, "217050").Box(0, 2.4f, 0, .9f, 1, .9f, "2a7d59"); break;
            case Cube.Snow: q.Box(0, .6f, 0, 2.2f, .7f, 2.2f, "2d6f5c").Box(0, 1.3f, 0, 1.9f, .3f, 1.9f, "f2f4f4").Box(0, 1.6f, 0, 1.4f, .7f, 1.4f, "367a66").Box(0, 2.3f, 0, 1.1f, .3f, 1.1f, "f8f7f0").Box(0, 2.6f, 0, .6f, .7f, .6f, "f8f7f0"); break;
            case Cube.PalmLeaf: q.Box(0, 2.4f, 0, 2.6f, .35f, .7f, "3f9f4a").Box(0, 2.45f, 0, .7f, .35f, 2.6f, "2f8a42").Box(0, 2.8f, 0, .9f, .25f, .9f, "57b257"); break;
            case Cube.LeafAutumn: q.Box(0, 1.2f, 0, 2.5f, 1.6f, 2.5f, "df7a24").Box(.1f, 2.8f, -.1f, 1.6f, .8f, 1.6f, "f09a2c").Box(-1, 1.6f, .9f, 1, .9f, 1, "c94f20"); break;
            default: q.Box(0, 1.2f, 0, 2.2f, 1.4f, 2.2f, "3f9433").Box(0, 2.6f, 0, 1.4f, .7f, 1.4f, "5bb043").Box(.9f, 1.4f, .8f, .9f, .8f, .9f, "358429"); break;
        }
        return q.Mesh();
    }

    /// <summary>A small landmark for a place.</summary>
    static ArrayMesh Sight(LocationKind kind, bool keep)
    {
        var q = new Quads(); void House(float x, float z, float w, string roof) => q.Box(x, -.6f, z, w, 1.9f, w * .8f, "f2dfb8").Box(x, 1.3f, z, w + .5f, .6f, w * .8f + .5f, roof).Box(x, 1.9f, z, w * .7f, .55f, w * .8f + .5f, roof, 1.08f).Box(x, 0, z + w * .41f, .45f, .8f, .06f, "7a4a24");
        switch (kind)
        {
            case LocationKind.Town: House(-3, -1.6f, 2, "d9632b"); House(.2f, -2.6f, 2.2f, "2f9c98"); House(3, -.8f, 1.9f, "d9632b"); House(-2.4f, 2, 1.8f, "2f9c98"); House(1.6f, 2.3f, 2, "d9632b"); q.Box(.2f, 0, .2f, 1.1f, 4.2f, 1.1f, "e6d5ae").Box(.2f, 4.2f, .2f, 1.6f, .5f, 1.6f, "2f9c98").Box(.2f, 4.7f, .2f, .8f, .7f, .8f, "38aaa5").Box(.2f, 3.2f, .78f, .5f, .6f, .1f, "ffce4a"); break;
            case LocationKind.Dungeon when keep:
                q.Box(0, -1, 0, 8, 4.6f, 8, "cdbf9c").Box(0, 3.6f, 0, 6.4f, .5f, 6.4f, "a89a7a"); for (int i = 0; i < 4; i++) { float x = i % 2 * 8 - 4, z = i / 2 * 8 - 4; q.Box(x, -1, z, 2.4f, 7, 2.4f, "d6c9a7").Box(x, 6, z, 2.9f, .6f, 2.9f, "b9612f").Box(x, 6.6f, z, 1.9f, .9f, 1.9f, "d97b3f").Box(x, 7.5f, z, .8f, .9f, .8f, "e8955a"); }
                q.Box(0, 4.1f, 0, 3, 3.4f, 3, "d6c9a7").Box(0, 7.5f, 0, 3.6f, .7f, 3.6f, "b9612f").Box(0, 8.2f, 0, 2.2f, 1, 2.2f, "d97b3f").Box(0, 9.2f, 0, 1, 1.2f, 1, "e8955a").Box(0, 0, 4.05f, 1.8f, 2.4f, .12f, "2a2350"); break;
            case LocationKind.Dungeon: q.Box(-1.1f, -.6f, 0, .8f, 3, 1.1f, "8d8fa6").Box(1.1f, -.6f, 0, .8f, 3, 1.1f, "8d8fa6").Box(0, 2.4f, 0, 3.4f, .8f, 1.3f, "a4a5b8").Box(0, -.6f, -.1f, 1.5f, 3, .7f, "1a1535").Box(0, 2.6f, .68f, .5f, .5f, .1f, "80e5da"); break;
            case LocationKind.Camp: q.Box(0, 0, 0, 2.2f, .5f, 1.8f, "f3e4b8").Box(0, .5f, 0, 1.4f, .5f, 1.8f, "ff9a56").Box(0, 1, 0, .6f, .4f, 1.8f, "f3e4b8").Box(1.7f, 0, 1, .4f, .5f, .4f, "ffce4a"); break;
            case LocationKind.Shrine: q.Box(-.9f, -.4f, 0, .4f, 2.8f, .4f, "7a4a24").Box(.9f, -.4f, 0, .4f, 2.8f, .4f, "7a4a24").Box(0, 2.4f, 0, 2.6f, .4f, .6f, "8f5a2e").Box(0, 1, 0, 1, 1.2f, 1, "ffce4a").Box(0, .8f, 0, 1.3f, .3f, 1.3f, "f0b832"); break;
            case LocationKind.Wreck: q.Box(0, -.4f, 0, 3.6f, 1.1f, 1.4f, "7a4a24").Box(-1.6f, .6f, 0, 1, .7f, 1.4f, "8f5a2e").Box(.3f, .6f, 0, .25f, 2.4f, .25f, "62391f").Box(.9f, 1.4f, 0, 1.1f, 1.1f, .1f, "f3e4b8"); break;
            case LocationKind.Ruin: q.Box(-1, -.4f, 0, .7f, 2.3f, .7f, "cdbf9c").Box(0, -.4f, -.6f, .7f, 1.5f, .7f, "bfb08a").Box(1, -.4f, .2f, .7f, 1, .7f, "cdbf9c"); break;
            case LocationKind.RaceStart: q.Box(-1, 0, 0, .25f, 2.6f, .25f, "f3e4b8").Box(1, 0, 0, .25f, 2.6f, .25f, "f3e4b8"); for (int i = 0; i < 4; i++) q.Box(-.75f + i * .5f, 2, 0, .5f, .6f, .15f, i % 2 == 0 ? "2a2350" : "ffffff"); break;
            case LocationKind.Den: q.Box(0, -.4f, 0, 2.2f, 1.2f, 1.8f, "7e8b7c").Box(-.1f, .8f, -.2f, 1.4f, .5f, 1.2f, "9ba48a").Box(0, -.2f, .92f, .9f, .8f, .08f, "1a1535"); break;
            default: q.Box(0, -.4f, 0, 1, 1.4f, 1, "cdbf9c").Box(0, 1, 0, .6f, 1.2f, .6f, "d6c9a7").Box(0, 2.2f, 0, .8f, .3f, .8f, "ffce4a"); break;
        }
        return q.Mesh();
    }
}
