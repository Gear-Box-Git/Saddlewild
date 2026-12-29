using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.World;

/// <summary>Draws the land around a point. Workers fill and mesh chunks; the main thread only adds finished ones, a few each frame.</summary>
public sealed partial class TerrainView : Node3D
{
    const float ChunkMetres = SimConst.ChunkCubes * SimConst.CubeSize;
    const int Layers = 3, AddsPerFrame = 6;

    readonly record struct Column(int X, int Z);
    sealed class Shown { public readonly List<MeshInstance3D> Meshes = []; }

    IWorldGenerator _generator = null!; uint _seed; int _radius;
    ShaderMaterial _material = null!;
    readonly Dictionary<Column, Shown?> _columns = [];         // null while a worker has it
    readonly ConcurrentQueue<(Column At, ArrayMesh?[] Meshes)> _done = new();
    readonly BlockingCollection<Column> _jobs = new(new ConcurrentQueue<Column>());
    readonly CancellationTokenSource _stop = new();
    readonly List<Thread> _workers = [];
    readonly List<Column> _ring = [], _leaving = [];
    Column _centre = new(int.MaxValue, 0); int _waiting, _next;

    /// <summary>Columns still to be drawn before the view is complete.</summary>
    public int Pending => _ring.Count - _next + _waiting + _done.Count;

    public void Start(IWorldGenerator generator, uint seed, int radiusChunks = 14)
    {
        (_generator, _seed, _radius) = (generator, seed, radiusChunks);
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/terrain.gdshader") };
        int count = Math.Clamp(System.Environment.ProcessorCount - 2, 1, 4);
        for (int i = 0; i < count; i++) { var t = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "terrain " + i }; _workers.Add(t); t.Start(); }
    }

    public override void _ExitTree() { _stop.Cancel(); foreach (var t in _workers) t.Join(2000); }

    /// <summary>Call every frame with the point to draw around.</summary>
    public void Follow(Vector3 at)
    {
        var c = new Column(Mathf.FloorToInt(at.X / ChunkMetres), Mathf.FloorToInt(at.Z / ChunkMetres));
        if (c != _centre) { _centre = c; Plan(); }
        while (_waiting < 24 && _next < _ring.Count) { var j = _ring[_next++]; if (_columns.TryAdd(j, null)) { _waiting++; _jobs.Add(j); } }
        for (int i = 0; i < AddsPerFrame && _done.TryDequeue(out var d); i++) Add(d.At, d.Meshes);
    }

    /// <summary>Tells the shader how far away the hero is, so leaves in front of them open up.</summary>
    public void OpenLeaves(float heroDepth) => _material.SetShaderParameter("hero_depth", heroDepth);

    void Plan()
    {
        _ring.Clear(); _next = 0; int r = _radius;
        for (int z = -r; z <= r; z++) for (int x = -r; x <= r; x++)
            if (x * x + z * z <= r * r) { var k = new Column(_centre.X + x, _centre.Z + z); if (!_columns.ContainsKey(k)) _ring.Add(k); }
        _ring.Sort((a, b) => Far(a).CompareTo(Far(b)));
        _leaving.Clear();
        foreach (var (k, s) in _columns) if (s is not null && Far(k) > (r + 1.5f) * (r + 1.5f)) _leaving.Add(k);
        foreach (var k in _leaving) { foreach (var m in _columns[k]!.Meshes) m.QueueFree(); _columns.Remove(k); }
    }
    float Far(Column c) { float x = c.X - _centre.X, z = c.Z - _centre.Z; return x * x + z * z; }

    void Add(Column at, ArrayMesh?[] meshes)
    {
        _waiting--;
        if (Far(at) > (_radius + 1.5f) * (_radius + 1.5f)) { _columns.Remove(at); return; }
        var shown = new Shown();
        for (int y = 0; y < Layers; y++)
        {
            if (meshes[y] is not { } mesh) continue;
            var m = new MeshInstance3D { Mesh = mesh, MaterialOverride = _material, Position = new(at.X * ChunkMetres, y * ChunkMetres, at.Z * ChunkMetres) };
            AddChild(m); shown.Meshes.Add(m);
        }
        _columns[at] = shown;
    }

    void Work()
    {
        var cubes = new byte[FieldGenerator.Border * FieldGenerator.Border * FieldGenerator.Border]; var mesher = new ChunkMesher();
        try
        {
            foreach (var job in _jobs.GetConsumingEnumerable(_stop.Token))
            {
                var made = new ArrayMesh?[Layers];
                for (int y = 0; y < Layers; y++) { _generator.FillChunk(_seed, new(job.X, y, job.Z), cubes); mesher.Build(cubes); made[y] = mesher.IndexCount == 0 ? null : ToMesh(mesher); }
                _done.Enqueue((job, made));
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { GD.PushError($"Terrain worker stopped: {e}"); }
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
