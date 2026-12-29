using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.World;

/// <summary>Draws the land around a point: full cubes close by, then rings of 1, 2 and 4 m cubes out to the horizon.
/// Workers fill and mesh tiles; the main thread only adds finished ones, a few each frame. An old tile stays until everything that replaces it is ready.</summary>
public sealed partial class TerrainView : Node3D
{
    const float TileMetres = SimConst.ChunkCubes * SimConst.CubeSize;
    const int Coarsest = ReachGenerator.CoarsestDetail, AddsPerFrame = 6;
    /// <summary>A tile of each detail is split into finer ones when it is nearer than this.</summary>
    static readonly float[] SplitWithin = [0, 112, 290, 620];

    readonly record struct Key(int Detail, int X, int Z) { public Key Child(int i) => new(Detail - 1, X * 2 + (i & 1), Z * 2 + (i >> 1)); }
    sealed class Tile { public MeshInstance3D? Node; public int Seen; }

    IWorldGenerator _generator = null!; uint _seed; float _far;
    ShaderMaterial _material = null!;
    readonly Dictionary<Key, Tile> _tiles = [];
    readonly HashSet<Key> _split = [], _wanted = [], _busy = [];
    readonly ConcurrentQueue<(Key At, ArrayMesh? Mesh)> _done = new();
    readonly BlockingCollection<Key> _jobs = new(new ConcurrentQueue<Key>());
    readonly CancellationTokenSource _stop = new();
    readonly List<Thread> _workers = [];
    readonly List<Key> _queue = [], _leaving = [];
    Vector2 _at = new(float.MaxValue, 0); int _next, _stamp;

    /// <summary>Tiles still to be drawn before the view is complete.</summary>
    public int Pending => _queue.Count - _next + _busy.Count;

    /// <param name="farMetres">How far the land is drawn.</param>
    public void Start(IWorldGenerator generator, uint seed, float farMetres = 2300)
    {
        (_generator, _seed, _far) = (generator, seed, farMetres);
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/terrain.gdshader") };
        int count = Math.Clamp(System.Environment.ProcessorCount - 2, 1, 4);
        for (int i = 0; i < count; i++) { var t = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "terrain " + i }; _workers.Add(t); t.Start(); }
    }

    public override void _ExitTree() { _stop.Cancel(); foreach (var t in _workers) t.Join(2000); }

    /// <summary>Call every frame with the point to draw around.</summary>
    public void Follow(Vector3 at)
    {
        var here = new Vector2(Mathf.Floor(at.X / TileMetres) + .5f, Mathf.Floor(at.Z / TileMetres) + .5f) * TileMetres; bool changed = false;
        if (here != _at) { _at = here; Plan(); changed = true; }
        while (_busy.Count < 24 && _next < _queue.Count) { var k = _queue[_next++]; if (!_tiles.ContainsKey(k) && _busy.Add(k)) _jobs.Add(k); }
        for (int i = 0; i < AddsPerFrame && _done.TryDequeue(out var d); i++) { _busy.Remove(d.At); if (_wanted.Contains(d.At)) { Add(d.At, d.Mesh); changed = true; } }
        if (changed) Choose();
    }

    /// <summary>Tells the shader how far away the hero is, so leaves in front of them open up.</summary>
    /// <summary>Light plays over the sea bed while the camera is below this height; pass a very low one when it is not.</summary>
    public void UnderWater(float level) => _material.SetShaderParameter("under_water", level);
    public void OpenLeaves(float heroDepth) => _material.SetShaderParameter("hero_depth", heroDepth);

    float Gap(Key k)
    {
        float size = TileMetres * (1 << k.Detail), x = Mathf.Max(0, Mathf.Abs((k.X + .5f) * size - _at.X) - size / 2), z = Mathf.Max(0, Mathf.Abs((k.Z + .5f) * size - _at.Y) - size / 2);
        return Mathf.Sqrt(x * x + z * z);
    }
    /// <summary>The largest tiles around the point that hold land: the Reach is a square, and past the eastern sea it goes on.</summary>
    IEnumerable<Key> Roots()
    {
        const int Size = (int)TileMetres << Coarsest, N = (SimConst.WorldMetres / 2 + Size - 1) / Size, East = FarLand.West / 2 / Size;
        int x0 = Mathf.FloorToInt((_at.X - _far) / Size), x1 = Mathf.FloorToInt((_at.X + _far) / Size), z0 = Mathf.FloorToInt((_at.Y - _far) / Size), z1 = Mathf.FloorToInt((_at.Y + _far) / Size);
        for (int z = z0; z <= z1; z++) for (int x = Math.Max(x0, -N); x <= x1; x++) if (x >= East || x < N && z >= -N && z < N) { var k = new Key(Coarsest, x, z); if (Gap(k) < _far) yield return k; }
    }

    void Plan()
    {
        _split.Clear(); _wanted.Clear(); _queue.Clear(); _next = 0;
        foreach (var k in Roots()) Want(k);
        foreach (var k in _wanted) if (!_tiles.ContainsKey(k) && !_busy.Contains(k)) _queue.Add(k);
        _queue.Sort((a, b) => Gap(a).CompareTo(Gap(b)));
    }
    void Want(Key k)
    {
        if (k.Detail > 0 && Gap(k) < SplitWithin[k.Detail]) { _split.Add(k); for (int i = 0; i < 4; i++) Want(k.Child(i)); }
        else _wanted.Add(k);
    }

    // ---- which tiles to show ----

    void Choose()
    {
        _stamp++;
        foreach (var k in Roots()) Pick(k);
        _leaving.Clear();
        foreach (var (k, t) in _tiles)
        {
            bool show = t.Seen == _stamp; if (t.Node is { } node && node.Visible != show) node.Visible = show;
            if (!show && !_wanted.Contains(k)) _leaving.Add(k);
        }
        foreach (var k in _leaving) { _tiles[k].Node?.QueueFree(); _tiles.Remove(k); }
    }
    bool Complete(Key k)
    {
        if (!_split.Contains(k)) return _tiles.ContainsKey(k);
        for (int i = 0; i < 4; i++) if (!Complete(k.Child(i))) return false;
        return true;
    }
    void Pick(Key k)
    {
        bool have = _tiles.TryGetValue(k, out var t);
        if (_split.Contains(k) ? have && !Complete(k) : have) { t!.Seen = _stamp; return; }
        if (_split.Contains(k)) { for (int i = 0; i < 4; i++) Pick(k.Child(i)); return; }
        if (k.Detail > 0 && _wanted.Contains(k)) Older(k);
    }
    /// <summary>Finer tiles from before keep filling a place whose coarse tile is still being made.</summary>
    void Older(Key k)
    {
        for (int i = 0; i < 4; i++) { var c = k.Child(i); if (_tiles.TryGetValue(c, out var t)) t.Seen = _stamp; else if (c.Detail > 0) Older(c); }
    }

    void Add(Key k, ArrayMesh? mesh)
    {
        var t = new Tile(); _tiles[k] = t; if (mesh is null) return;
        float size = TileMetres * (1 << k.Detail);
        t.Node = new MeshInstance3D { Mesh = mesh, MaterialOverride = _material, Position = new(k.X * size, 0, k.Z * size), Visible = false, CastShadow = k.Detail > 1 ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On };
        AddChild(t.Node);
    }

    // ---- workers ----

    void Work()
    {
        var cubes = new byte[ReachGenerator.Border * ReachGenerator.Border * ReachGenerator.Border]; var mesher = new ChunkMesher(); var tile = new TileMesh();
        try
        {
            foreach (var k in _jobs.GetConsumingEnumerable(_stop.Token))
            {
                tile.Clear(); int layers = _generator.TileLayers(_seed, k.X, k.Z, k.Detail);
                for (int y = 0; y < layers; y++) if (_generator.FillTile(_seed, new(k.X, y, k.Z), k.Detail, cubes)) { mesher.Build(cubes); tile.Add(mesher, y * TileMetres, 1 << k.Detail, k.Detail); }
                _done.Enqueue((k, tile.Make()));
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { GD.PushError($"Terrain worker stopped: {e}"); }
    }

    /// <summary>Gathers the layers of one tile into one mesh.</summary>
    sealed class TileMesh
    {
        Vector3[] _at = new Vector3[16384], _normal = new Vector3[16384]; Color[] _kind = new Color[16384]; int[] _index = new int[24576]; int _v, _i;
        readonly Godot.Collections.Array _arrays = [];
        public TileMesh() => _arrays.Resize((int)Mesh.ArrayType.Max);
        public void Clear() => _v = _i = 0;
        public void Add(ChunkMesher m, float up, float scale, int detail)
        {
            if (_v + m.VertexCount > _at.Length) { int n = Math.Max(_at.Length * 2, _v + m.VertexCount); Array.Resize(ref _at, n); Array.Resize(ref _normal, n); Array.Resize(ref _kind, n); }
            if (_i + m.IndexCount > _index.Length) Array.Resize(ref _index, Math.Max(_index.Length * 2, _i + m.IndexCount));
            for (int i = 0; i < m.VertexCount; i++)
            {
                _at[_v + i] = new Vector3(m.Positions[i * 3], m.Positions[i * 3 + 1] + up, m.Positions[i * 3 + 2]) * scale; _normal[_v + i] = Normals[m.Faces[i]]; _kind[_v + i] = new(m.Kinds[i] / 255f, detail / 255f, 0);
            }
            for (int i = 0; i < m.IndexCount; i++) _index[_i + i] = m.Indices[i] + _v;
            _v += m.VertexCount; _i += m.IndexCount;
        }
        public ArrayMesh? Make()
        {
            if (_i == 0) return null;
            _arrays[(int)Mesh.ArrayType.Vertex] = _at.AsSpan(0, _v); _arrays[(int)Mesh.ArrayType.Normal] = _normal.AsSpan(0, _v); _arrays[(int)Mesh.ArrayType.Color] = _kind.AsSpan(0, _v); _arrays[(int)Mesh.ArrayType.Index] = _index.AsSpan(0, _i);
            var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, _arrays); return mesh;
        }
    }

    static readonly Vector3[] Normals = [Vector3.Left, Vector3.Right, Vector3.Down, Vector3.Up, Vector3.Forward, Vector3.Back];

    public static ArrayMesh ToMesh(ChunkMesher m)
    {
        var at = new Vector3[m.VertexCount]; var normal = new Vector3[m.VertexCount]; var kind = new Color[m.VertexCount];
        for (int i = 0; i < at.Length; i++)
        {
            at[i] = new(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]);
            normal[i] = Normals[m.Faces[i]]; kind[i] = new(m.Kinds[i] / 255f, 0, 0);
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = at; a[(int)Mesh.ArrayType.Normal] = normal; a[(int)Mesh.ArrayType.Color] = kind; a[(int)Mesh.ArrayType.Index] = m.Indices.AsSpan(0, m.IndexCount).ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return mesh;
    }
}
